# 10. A fila começa na linha certa

A equipe adotou a conferência de versão e, uma semana depois, voltou a deixar um portão vazio. A versão de Lia mudou. A de Rui continuou intacta. Os dois pedidos eram válidos se olhássemos para as fichas separadamente.

Temos uma regra sobre o conjunto de pessoas de um turno. O capítulo 6 permitiu que o banco interrompesse uma execução incompatível. Hoje vamos experimentar outra política. Antes de decidir, cada atendente precisa obter a vez naquele turno. Onde registrar essa vez se há duas cópias da aplicação e nenhuma memória compartilhada entre elas?

## Escolha uma linha que ambos conheçam

Trave a ficha de Lia para a primeira saída e a de Rui para a segunda. Desenhe as filas. Se cada pessoa tem sua própria fila, quem precisou esperar? Agora repita usando a linha `norte` de `turno` nas duas operações.

Desde o capítulo 7 existe um registro estável por turno. Vamos usar `SELECT ... FOR UPDATE` nessa linha. Outra transação que pedir uma trava incompatível no mesmo registro terá de aguardar o fim da primeira, salvo se uma falha ou limite interromper a espera. O servidor continua permitindo consultas comuns às versões visíveis. Travar o turno tampouco converte automaticamente a contagem das presenças em uma seção exclusiva para todo cliente.

O acordo é o seguinte.

1. Comece uma transação no nível `Read Committed`.
2. Obtenha a trava do turno. Se a linha não existir, pare. Uma busca vazia não reservou o turno.
3. **Depois** de conseguir a trava, faça a contagem em outro comando.
4. Decida, grave se houver cobertura, confirme e libere a vez.

A separação entre 2 e 3 importa. Imagine um comando que começa antes de uma espera e calcula a contagem com o retrato que já possuía. Por que confiar nele para ver uma baixa confirmada durante a espera? Uma instrução nova em `Read Committed` recebe outra visão. Em `Repeatable Read`, um retrato anterior pode persistir. Mudar o nível sem reexaminar o protocolo seria perigoso.

## Uma testemunha além do cronômetro

Use a bancada com os turnos cadastrados. `norte` e `sul` já existem. Vamos manter a primeira transação ocupada enquanto a segunda tenta tomar a vez. Em um caso, a primeira trava `sul` por engano, embora esteja registrando uma saída no norte. No outro, trava `norte` corretamente.

| Conexão | Responsabilidade |
| --- | --- |
| A | Segura a trava e a baixa ainda não confirmada |
| B | Solicita a vez no norte com um limite de espera |
| Fiscal | Pergunta ao PostgreSQL se A está bloqueando B |

**Arquivo `Escala/Fila.cs`**

```csharp
using System.Diagnostics;
using Npgsql;

static class Fila
{
    public static async Task Travar(NpgsqlConnection c, string turno)
    {
        await using var cmd = new NpgsqlCommand(
            "SELECT nome FROM turno WHERE nome=$1 FOR UPDATE", c);
        cmd.Parameters.AddWithValue(turno);
        if (await cmd.ExecuteScalarAsync() is null)
            throw new InvalidOperationException("Turno ausente");
    }

    static async Task<bool> Espera(NpgsqlConnection fiscal, int a, int b)
    {
        await using var cmd = new NpgsqlCommand("SELECT $1 = ANY(pg_blocking_pids($2))", fiscal);
        cmd.Parameters.AddWithValue(a);
        cmd.Parameters.AddWithValue(b);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    static async Task<bool> CriarFechado(NpgsqlConnection a, NpgsqlConnection b)
    {
        // A ainda não publicou o novo turno. B deve recusar o lote inteiro.
        await using var ta = await a.BeginTransactionAsync();
        await Dados.Gravar(a, "INSERT INTO turno VALUES ('ensaio-novo',false)");
        await Travar(a, "manha");
        await using var tb = await b.BeginTransactionAsync();
        await Dados.Gravar(b, "SET LOCAL lock_timeout='2s'");
        try
        {
            await Dados.Gravar(b, """
                INSERT INTO presenca(turno,pessoa)
                VALUES ('ensaio-novo','Eva'),('manha','Eva')
                """);
            return false;
        }
        catch (PostgresException e) when (e.SqlState is "23503" or "55P03")
        {
            Console.WriteLine($"criação={e.SqlState} regra={e.ConstraintName}");
            return e.SqlState == "23503" && e.ConstraintName == "turno_ausente";
        }
        finally
        {
            await tb.RollbackAsync();
            await ta.RollbackAsync();
        }
    }

    static async Task<bool> Fechar(NpgsqlConnection a, NpgsqlConnection b,
        NpgsqlConnection fiscal, bool confirmar)
    {
        const string nome = "ensaio-fechamento";
        await Dados.Gravar(a, """
            INSERT INTO turno(nome) VALUES ($1)
            ON CONFLICT (nome) DO UPDATE SET aberto=true
            """, nome);
        await Dados.Gravar(a, "DELETE FROM presenca WHERE turno=$1 AND pessoa='Eva'", nome);
        await using var tx = await a.BeginTransactionAsync();
        await Dados.Gravar(a, "UPDATE turno SET aberto=false WHERE nome=$1", nome);
        var entrada = Dados.Gravar(b, "INSERT INTO presenca(turno,pessoa) VALUES ($1,'Eva')", nome);
        bool esperando = false;
        var prazo = Stopwatch.StartNew();
        while (!entrada.IsCompleted && prazo.Elapsed < TimeSpan.FromSeconds(3))
        {
            if (await Espera(fiscal, a.ProcessID, b.ProcessID))
            {
                esperando = true;
                break;
            }
            await Task.Delay(20);
        }
        if (confirmar) await tx.CommitAsync();
        else await tx.RollbackAsync();
        bool recusada = false;
        try { await entrada; }
        catch (PostgresException e) when (e.SqlState == "23514" && e.ConstraintName == "turno_aberto")
        {
            recusada = true;
        }
        int inscritas = await Dados.Contar(fiscal, nome);
        Console.WriteLine($"esperou={esperando} fechou={confirmar} inscritas={inscritas}");
        await Dados.Gravar(a, "DELETE FROM presenca WHERE turno=$1 AND pessoa='Eva'", nome);
        await Dados.Gravar(a, "DELETE FROM turno WHERE nome=$1", nome);
        return esperando && recusada == confirmar && inscritas == (confirmar ? 0 : 1);
    }

    public static async Task<int> Observar(NpgsqlDataSource fonte, bool correta)
    {
        await using var a = await fonte.OpenConnectionAsync();
        await using var b = await fonte.OpenConnectionAsync();
        await using var fiscal = await fonte.OpenConnectionAsync();
        await Dados.Preparar(a, "norte");
        await using var ta = await a.BeginTransactionAsync();
        await Travar(a, correta ? "norte" : "sul");
        await Saida.Registrar(a, "norte", "Lia");
        bool vista = false;
        string resultado = "passou";
        await using (var tb = await b.BeginTransactionAsync())
        {
            await Dados.Gravar(b, "SET LOCAL lock_timeout='2s'");
            var pedido = Travar(b, "norte");
            var relogio = Stopwatch.StartNew();
            while (!pedido.IsCompleted && relogio.ElapsedMilliseconds < 1500)
            {
                if (await Espera(fiscal, a.ProcessID, b.ProcessID))
                {
                    vista = true;
                    break;
                }
                await Task.Delay(20);
            }
            try
            {
                await pedido;
                resultado = $"viu-{await Dados.Contar(b, "norte")}";
            }
            catch (PostgresException e) when (e.SqlState == "55P03")
            {
                resultado = e.SqlState;
            }
            await tb.RollbackAsync();
        }
        await ta.CommitAsync();
        await using var nova = await b.BeginTransactionAsync();
        await Travar(b, "norte");
        int real = await Dados.Contar(b, "norte");
        await nova.CommitAsync();
        Console.WriteLine($"bloqueada={vista} B={resultado} releitura={real}");
        if (correta && (!await CriarFechado(a, b) ||
                        !await Fechar(a, b, fiscal, true) ||
                        !await Fechar(a, b, fiscal, false))) return 29;
        return (vista, resultado, real) switch
        {
            (false, "viu-2", 1) => 28,
            (true, "55P03", 1) => 0,
            _ => 29
        };
    }
}
```

Veja a diferença entre iniciar uma tarefa e aguardar sua conclusão. `var pedido = Travar(...)` dá a B a oportunidade de enviar o comando. Aguardá-lo imediatamente impediria o fiscal de trabalhar durante a espera. Por isso ele usa uma conexão própria e recebe os identificadores das duas sessões. A função [pg_blocking_pids](https://www.postgresql.org/docs/18/functions-info.html) devolve os bloqueadores da sessão consultada. `ANY` testa se A está entre eles.

A pequena pausa de 20 ms limita a frequência de observação. Ela não cria a disputa. Quem a sustenta é a transação de A, que espera o desfecho de B para confirmar. O fiscal tem uma janela de 1,5 segundo. Mesmo quando ele encontra a dependência, ainda precisamos aguardar `pedido` e tratar o resultado. Um teste que só medisse dois segundos decorridos também aceitaria uma máquina sobrecarregada como prova de bloqueio.

## Ainda dá tempo de inscrever Eva?

Em `CriarFechado`, A cria um turno já fechado sem confirmar e trava também `manha`. B tenta inscrever Eva em ambos de uma vez. Qual linha deveria impedi-la? A primeira. Como o novo turno ainda está invisível, o gatilho precisa responder `23503` com `turno_ausente` antes de B chegar à segunda linha.

Se o gatilho só verificasse `aceita IS FALSE`, a leitura sem resultado deixaria a primeira linha passar. B ficaria presa em `manha`. Numa operação real, se A confirmasse nesse momento, a chave estrangeira poderia encontrar o novo turno e a inscrição acabaria aceita mesmo com ele fechado. Aqui A fica aberta de propósito. Chegar à segunda linha provocaria `55P03` e a prova devolveria 29. O `finally` desfaz as duas transações.

No capítulo 7 Bia chegou depois do fechamento. Eva chega **durante** a decisão. A primeira conexão acabou de escrever que as inscrições fecharam, mas ainda pode desistir. Na segunda, o gatilho da inscrição tenta ler a mesma linha com `FOR SHARE`. Essa leitura precisa esperar o desfecho.

Em `Fechar`, uma terceira conexão consulta quem bloqueia a inscrição. Só depois dessa observação é que encerramos a primeira transação. Se ela confirmar o fechamento, o gatilho deve recusar a entrada pela regra `turno_aberto`. Se a primeira conexão desistir, a inscrição deve terminar. Uma resposta rápida, sozinha, não diz qual versão foi lida.

A bancada reserva o turno `ensaio-fechamento` para essas duas experiências e o remove ao fim. O prazo de três segundos limita a observação. Se o fiscal não flagrar a espera, o resultado é inconclusivo mesmo quando o total parece certo.

## Limite a espera sem esconder a causa

`SET LOCAL` restringe a alteração à transação de B. O [lock_timeout](https://www.postgresql.org/docs/18/runtime-config-client.html#GUC-LOCK-TIMEOUT) limita cada tentativa de aquisição de trava. Uma instrução com várias aquisições pode levar mais tempo no total. O limite do comando configurado no cliente no capítulo 1 é de oito segundos e tem outra função. Não confunda esses valores com o prazo total que uma pessoa aceita esperar pela resposta da API.

Nesta bancada B desfaz a transação até no caso em que conseguiu passar, pois é uma sonda. Confirmamos A e deixamos B começar outra vez. Repare no `await` da contagem final depois da trava.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao");
```

**Por**

```csharp
if (args is ["fila", "errada" or "turno"])
    return await Fila.Observar(fonte, args[1] == "turno");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno");
```

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- fila errada
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- fila turno
echo "$?"
```

```text
bloqueada=False B=viu-2 releitura=1
28
bloqueada=True B=55P03 releitura=1
criação=23503 regra=turno_ausente
esperou=True fechou=True inscritas=0
esperou=True fechou=False inscritas=1
0
```

A trava errada permitiu que B visse duas pessoas enquanto A já providenciava a baixa. O 28 indica que a decisão teria usado uma base antiga. Com a trava correta, o limite interrompeu a espera e o servidor devolveu `55P03`. Esse código significa indisponibilidade de trava e também pode aparecer quando se pede uma aquisição sem espera. Aqui conhecemos o caminho porque fixamos o limite e observamos a dependência.

O 29 indica evidência incompleta ou inesperada. Se houver `55P03` sem observação, confira a carga da máquina, os identificadores e o tempo disponível para a sessão fiscal. Faça outra tentativa em ambiente ocioso. Aumentar o intervalo de observação exige preservar espaço até o limite do servidor e o do cliente.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | dotnet | shell | down" ;;
  fila) escala fila "$@" ;;
```

```bash
# Máquina A
./m fila errada
echo "$?"
./m fila turno
echo "$?"
```

Depois, confira o estado com uma nova sessão.

```bash
# Máquina A
./m sql -c "SHOW lock_timeout;"
./m sql -c "SELECT pessoa,ativa FROM presenca WHERE turno='norte' ORDER BY pessoa;"
```

O padrão do servidor da bancada é zero, sem limite de espera por trava nessa sessão. Lia está inativa e Rui continua. Um `SHOW` em uma conexão nova mede o padrão dela. Para demonstrar que o limite local acabou na própria B, seria preciso medir B depois do rollback.

## Sua vez

A coordenadora quer consultar por HTTP o saldo de transporte de Lia antes de confirmar a saída. Um colega sugere fazer a chamada enquanto segura o turno. Outro prefere proteger todas as saídas da feira com uma única trava. Compare o efeito de uma resposta externa que demore dez segundos.

### Depois da tentativa

Com a trava por turno, a lentidão afeta os outros pedidos daquele turno. Uma trava global acrescentaria todos os portões à fila. Se a consulta puder ocorrer antes, faça-a fora da transação e revalide no banco as condições que podem mudar. Se for uma reserva externa, é preciso definir o contrato de expiração e compensação. Uma trava de banco sozinha não torna dois serviços atômicos.

A fila explícita é atraente quando a disputa é concentrada e há uma linha comum que todos os caminhos respeitam. O custo aparece quando uma operação precisa de mais de uma fila. Na próxima troca, uma funcionária vai do norte para o sul enquanto outra pessoa vem no sentido contrário.

[Voltar ao sumário](Sum%C3%A1rio.md)
