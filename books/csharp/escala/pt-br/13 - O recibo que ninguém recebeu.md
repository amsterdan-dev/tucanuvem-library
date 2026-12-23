# 13. O recibo que ninguém recebeu

Lia pede dispensa no caixa. O recibo sai da impressora da coordenação. Na tela do atendente, a animação de espera dá lugar a “sem resposta”. Ele aperta de novo. A segunda mensagem diz “pessoa já inativa”.

Que frase ele deve dizer a Lia? Que a saída foi recusada? Que uma colega a liberou antes? Que o próprio primeiro clique deu certo? Só a ficha inativa não responde qual pedido causou a saída.

## Separe o fato da informação disponível

| Falha observada | O que se sabe sobre a primeira tentativa | Próxima ação |
| --- | --- | --- |
| `40001` devolvido pelo servidor | Aquela transação não confirmou | Refazer a decisão em outra transação dentro da política |
| Conexão interrompida enquanto o cliente esperava a confirmação | O resultado pode ter se perdido | Consultar ou repetir com a mesma identidade |
| Resposta de saída recusada recebida | A regra foi aplicada e a pessoa ficou | Explicar o motivo e distinguir um novo pedido |

Desenhe a viagem de ida e volta entre terminal, aplicação e banco. Uma falha pode ocorrer antes de enviar o `COMMIT`, enquanto o servidor processa o comando ou depois da confirmação. As três podem parecer um silêncio no terminal. O banco não precisa estar errado para que o cliente fique em dúvida.

## Dê identidade à intenção

Vamos guardar um comprovante de cada decisão. `recibo` responde quem saiu. `pedido` responde o que aconteceu com uma tentativa lógica, inclusive quando a resposta foi uma recusa. A mesma intenção retransmitida deve recuperar a decisão guardada. Essa é a propriedade de idempotência que queremos oferecer. O processamento interno pode rodar mais de uma vez.

**Arquivo `db/pedidos.sql`**

```sql
CREATE TABLE IF NOT EXISTS pedido (
    turno text REFERENCES turno(nome),
    chave text CHECK (btrim(chave) <> ''),
    pessoa text NOT NULL,
    resultado text NOT NULL CHECK (resultado IN
        ('liberada','ausente','inativa','sem-cobertura')),
    PRIMARY KEY (turno,chave)
);
```

Neste laboratório a chave é única **dentro do turno**. A pessoa é o conteúdo da solicitação. Duas tentativas com a mesma chave e pessoas diferentes são incompatíveis. Uma negativa por pessoa ausente precisa poder existir sem uma linha de presença correspondente. É por isso que só o turno recebe a referência.

Definimos quatro resultados persistidos. A incompatibilidade de chave não substitui a primeira decisão. Em uma API de vários clientes, inclua a identidade autorizada no escopo, compare o conteúdo relevante inteiro e defina quanto tempo guardar a decisão. Se o servidor esquecer a chave antes do último reenvio possível, a garantia encolhe junto com a retenção.

## Feche a janela entre consulta e gravação

Continue na bancada com os turnos cadastrados. `Preparar` existe para reiniciar o experimento. Procure na implementação de `Sair` qualquer chamada a `Preparar`. Por que uma única chamada ali destruiria a prova?

**Arquivo `Escala/Pedidos.cs`**

```csharp
using System.Data;
using Npgsql;

record Resposta(string Resultado, bool Repetida);

static class Pedidos
{
    public static async Task Preparar(NpgsqlDataSource fonte, string turno)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await Turnos.Migrar(c, "pedidos.sql");
        await Dados.Gravar(c, "DELETE FROM pedido WHERE turno=$1", turno);
        await Dados.Preparar(c, turno);
    }

    public static async Task<Resposta> Sair(NpgsqlDataSource fonte, string turno,
        string pessoa, string chave)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await Dados.Gravar(c, "SET LOCAL lock_timeout='2s'");
        await Fila.Travar(c, turno);
        var anterior = await Consultar(c, turno, chave);
        if (anterior is not null)
        {
            await tx.CommitAsync();
            return anterior.Value.Pessoa == pessoa
                ? new Resposta(anterior.Value.Resultado, true)
                : new Resposta("chave-incompativel", false);
        }

        await using var cmd = new NpgsqlCommand(
            "SELECT ativa FROM presenca WHERE turno=$1 AND pessoa=$2", c);
        cmd.Parameters.AddWithValue(turno);
        cmd.Parameters.AddWithValue(pessoa);
        string resultado = await cmd.ExecuteScalarAsync() switch
        {
            null => "ausente",
            false => "inativa",
            _ => await Dados.Contar(c, turno) > 1 ? "liberada" : "sem-cobertura"
        };
        if (resultado == "liberada")
            await Saida.Registrar(c, turno, pessoa);

        await Dados.Gravar(c, """
            INSERT INTO pedido(turno,chave,pessoa,resultado) VALUES ($1,$2,$3,$4)
            """, turno, chave, pessoa, resultado);
        await tx.CommitAsync();
        return new Resposta(resultado, false);
    }

    static async Task<(string Pessoa, string Resultado)?> Consultar(
        NpgsqlConnection c, string turno, string chave)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT pessoa,resultado FROM pedido WHERE turno=$1 AND chave=$2", c);
        cmd.Parameters.AddWithValue(turno);
        cmd.Parameters.AddWithValue(chave);
        await using var r = await cmd.ExecuteReaderAsync();
        return await r.ReadAsync() ? (r.GetString(0), r.GetString(1)) : null;
    }
}
```

Dois balcões que obedecem ao protocolo precisam obter a mesma trava de turno antes de consultar a chave. Se A ainda estiver processando, B aguarda. Quando a vez de B chega, sua próxima instrução em `Read Committed` pode encontrar o pedido de A. A chave primária acrescenta uma segunda defesa contra duplicatas. Um escritor que ignore o protocolo pode receber uma violação de unicidade e precisa tratar a transação que falhou.

No caminho novo, leia os três efeitos na ordem em que aparecem. A presença é baixada, o recibo é escrito e o resultado do pedido é registrado. Todos usam a mesma conexão e a mesma transação. Se o registro final falhar, a baixa tampouco pode ficar confirmada. No caminho de repetição, consultamos a decisão **antes** de olhar se Lia ainda está ativa. Se invertêssemos a ordem, uma repetição válida poderia receber “inativa”.

A trava ampla facilita o raciocínio, mas também põe pedidos diferentes do mesmo turno na mesma fila. A conta de leitura não precisa passar por ela para consultar um relatório. O limite de espera evita deixar uma solicitação bloqueada indefinidamente. Uma falha técnica não vira uma decisão de negócio permanente.

## E se o banco recusar a última linha?

Lia pediu para sair. A presença já mudou e o banco já aceitou o recibo dentro da transação. Falta gravar o pedido. No método `UltimaGravacao` vamos passar uma chave vazia diretamente ao serviço para atingir a restrição da tabela. Na aula 15 o balcão vai rejeitar essa entrada mais cedo.

Primeiro confira a origem da falha. A tabela `pedido` tem dois `CHECK`. Uma chave vazia e um resultado fora da lista produzem o mesmo código `23514`. A tentativa precisa falhar em `pedido_chave_check`. Se aparecer `pedido_resultado_check`, a transação também terá sido desfeita, mas testamos outra regra. Nesse caso, o programa indica o desvio com 36. Agora pare antes de ler o restante do teste. Se o programa tivesse confirmado a transação logo depois do recibo, qual pessoa continuaria na lista?

Queremos encontrar **Lia e Rui**, sem recibos nem pedidos. Uma conexão aberta depois do erro confere os três efeitos. A preparação da rodada seguinte só ocorre na próxima execução do comando. Dentro desta execução, Lia ainda poderá sair justamente porque a transação foi desfeita.

## Perca só a resposta

No experimento conhecemos a verdade para poder verificar a recuperação. Depois que `Sair` conclui, vamos impedir a entrega do resultado ao chamador. Uma exceção específica sinaliza esse defeito. Uma queda do servidor ou perda de pacotes no meio do protocolo pode gerar outros resultados. Aqui controlamos o caso em que a operação foi confirmada e a mensagem de sucesso se perdeu.

**Arquivo `Escala/Retorno.cs`**

```csharp
using Npgsql;

static class Retorno
{
    sealed class RespostaPerdida : Exception { }

    static async Task<bool> UltimaGravacao(NpgsqlDataSource fonte)
    {
        try
        {
            await Pedidos.Sair(fonte, "caixa", "Lia", "");
            return false;
        }
        catch (PostgresException e) when (e.SqlState == "23514" && e.TableName == "pedido")
        {
            if (e.ConstraintName != "pedido_chave_check")
            {
                Console.WriteLine($"Restrição inesperada={e.TableName}.{e.ConstraintName}");
                return false;
            }
            await using var c = await fonte.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand("SELECT count(*) FROM pedido WHERE turno='caixa'", c);
            int pedidos = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            int recibos = await Dados.Contar(c, "caixa", true);
            string ativas = await Relatorio.Lista(c, "caixa");
            Console.WriteLine($"última=23514 ativas=[{ativas}] recibos={recibos} pedidos={pedidos}");
            return ativas == "Lia, Rui" && recibos == 0 && pedidos == 0;
        }
    }

    static async Task Enviar(NpgsqlDataSource fonte)
    {
        var primeira = await Pedidos.Sair(fonte, "caixa", "Lia", "p1");
        if (primeira != new Resposta("liberada", false))
            throw new InvalidOperationException("Primeira baixa inesperada");
        throw new RespostaPerdida();
    }

    public static async Task<int> Simular(NpgsqlDataSource fonte, string modo)
    {
        await Pedidos.Preparar(fonte, "caixa");
        if (!await UltimaGravacao(fonte)) return 36;
        try
        {
            await Enviar(fonte);
        }
        catch (RespostaPerdida)
        {
            Console.WriteLine("cliente=sem-resposta");
        }
        string chave = modo == "nova" ? "p2" : "p1";
        string pessoa = modo == "troca" ? "Rui" : "Lia";
        var r = await Pedidos.Sair(fonte, "caixa", pessoa, chave);
        await using var c = await fonte.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand("SELECT count(*) FROM pedido WHERE turno='caixa'", c);
        int total = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        Console.WriteLine($"resposta={r.Resultado} repetida={r.Repetida} pedidos={total}");
        if (await Cobertura.Auditar(fonte, "caixa") != 0) return 36;
        return (r.Resultado, r.Repetida, total) switch
        {
            ("inativa", false, 2) => 34,
            ("chave-incompativel", false, 1) => 35,
            ("liberada", true, 1) => 0,
            _ => 36
        };
    }
}
```

O modo `nova` inventa outra identidade. `troca` reutiliza a identidade para Rui. `mesma` preserva pessoa e chave. Antes de rodar, anote separadamente quantos pedidos e quantos recibos você espera encontrar no fim de cada cenário.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada | lote ignorar|ponto");
```

**Por**

```csharp
if (args is ["retorno", "nova" or "troca" or "mesma"])
    return await Retorno.Simular(fonte, args[1]);

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada | lote ignorar|ponto | retorno nova|troca|mesma");
```

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- retorno nova
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- retorno troca
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- retorno mesma
echo "$?"
```

```text
última=23514 ativas=[Lia, Rui] recibos=0 pedidos=0
cliente=sem-resposta
resposta=inativa repetida=False pedidos=2
cobertura=1 recibos=1
34
última=23514 ativas=[Lia, Rui] recibos=0 pedidos=0
cliente=sem-resposta
resposta=chave-incompativel repetida=False pedidos=1
cobertura=1 recibos=1
35
última=23514 ativas=[Lia, Rui] recibos=0 pedidos=0
cliente=sem-resposta
resposta=liberada repetida=True pedidos=1
cobertura=1 recibos=1
0
```

O 34 é especialmente traiçoeiro. Há um único recibo porque a condição de presença ativa já impede uma segunda baixa. Ainda assim, o atendente perdeu a ligação entre o clique original e a confirmação. O 35 protege a identidade do pedido contra conteúdo diferente. O zero mostra o mesmo resultado de negócio com uma informação extra sobre a repetição. O 36 aponta divergência nas contagens ou na resposta.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | troca | lote | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | troca | lote | retorno | dotnet | shell | down" ;;
  retorno) escala retorno "$@" ;;
```

```bash
# Máquina A
./m retorno nova
echo "$?"
./m retorno troca
echo "$?"
./m retorno mesma
echo "$?"
```

Confira o caso `mesma` antes de preparar outra execução.

```bash
# Máquina A
./m sql -c "SELECT chave,pessoa,resultado FROM pedido WHERE turno='caixa' ORDER BY chave;"
./m sql -c "SELECT pessoa,motivo FROM recibo WHERE turno='caixa';"
```

Procure uma linha `p1` com Lia e `liberada` na primeira consulta, e uma linha de Lia com `fim` na segunda. Para investigar o 34, rode `./m retorno nova` e examine as tabelas novamente. Guarde as observações antes de reiniciar. Cada demonstração apaga apenas os pedidos de `caixa` e recompõe suas presenças.

## Sua vez

Rui pede para sair e recebe uma recusa por falta de cobertura. Cinco minutos depois chega uma substituta. Ele usa a opção “tentar de novo”. Como a interface deve distinguir recuperar a resposta da rede e fazer um novo pedido? E se o recibo também disparar um e-mail?

### Depois da tentativa

Se o objetivo for conhecer o desfecho anterior, conserve a chave. O resultado recusado permanece correto para aquele pedido. Se Rui quer uma decisão com a nova cobertura, gere outra chave e passe pelas verificações atuais. O cliente precisa criar a identidade **antes** do primeiro envio e conservá-la mesmo ao reconectar.

Para e-mail, grave uma intenção de entrega com identidade estável e trate a entrega separadamente. Um registro único no banco não controla sozinho o que um provedor externo entregou. Compare a definição de [métodos idempotentes no HTTP](https://www.rfc-editor.org/rfc/rfc9110.html#section-9.2.2) com o contrato que vamos acrescentar a um `POST` no último capítulo. Agora falta uma verificação mais básica. O que acontecerá com a decisão salva quando o servidor reiniciar?

[Voltar ao sumário](Sum%C3%A1rio.md)
