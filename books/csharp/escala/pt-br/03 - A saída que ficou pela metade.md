# 3. A saída que ficou pela metade

Rui abre a tela da oficina de encadernação. O nome de Lia sumiu da lista de plantão, mas o livro de saídas não tem o recibo dela. A equipe diz que não pode ter acontecido. O programa usa a mesma conexão e espera cada comando terminar.

A frase descreve a ordem de execução. Falta saber **quando o banco assumiu o compromisso de manter cada mudança**. Marque esse instante com um traço vertical no papel. Se o traço ficar entre a baixa e o recibo, uma resposta de erro ainda pode deixar uma baixa confirmada.

## Especifique o que precisa ser indivisível

O turno `oficina` começa com duas pessoas e nenhum recibo. Sem pedidos simultâneos por enquanto, temos dois resultados aceitáveis.

| Decisão | Ativas | Recibos |
| --- | --- | --- |
| Autorizar a saída de Lia | 1 | 1 |
| Rejeitar o pedido | 2 | 0 |

O estado 1 e 0 é o incidente. A chave estrangeira não o impede, porque não há recibo inválido para verificar. Para provocar a falha no ponto certo, passe um espaço como justificativa. O `UPDATE` é válido e o banco rejeita o `INSERT`. Assim, o teste precisa lidar com uma escrita que já aconteceu.

## Onde ficam os limites

O PostgreSQL executa uma instrução isolada em uma transação implícita quando não há bloco explícito. Na forma solta, cada comando de `Registrar` vai ao servidor separadamente. Primeiro o servidor confirma o `UPDATE`. A transação que tenta inserir o recibo só pode desfazer o próprio trabalho.

Na segunda forma, `BeginTransactionAsync` abre um bloco na conexão. Com Npgsql, os comandos enviados por essa conexão participam do bloco em andamento. Abrir outra conexão para o recibo quebraria a unidade mesmo se ela viesse da mesma fonte de dados. `CommitAsync` confirma o conjunto. `RollbackAsync` descarta o trabalho do bloco. Veja a [sequência BEGIN, COMMIT e ROLLBACK](https://www.postgresql.org/docs/18/tutorial-transactions.html) e o [contrato do driver](https://www.npgsql.org/doc/basic-usage.html#transactions).

**Arquivo `Escala/Saida.cs`**

```csharp
using Npgsql;

static class Saida
{
    public static async Task Registrar(NpgsqlConnection c, string turno, string pessoa,
        string motivo = "fim")
    {
        int linhas = await Dados.Gravar(c, """
            UPDATE presenca SET ativa = false
            WHERE turno = $1 AND pessoa = $2 AND ativa
            """, turno, pessoa);
        if (linhas != 1) throw new InvalidOperationException("Presença indisponível");
        await Dados.Gravar(c, """
            INSERT INTO recibo (turno, pessoa, motivo) VALUES ($1, $2, $3)
            """, turno, pessoa, motivo);
    }

    public static async Task<int> Provar(NpgsqlDataSource fonte, string modo)
    {
        const string turno = "oficina";
        await using var c = await fonte.OpenConnectionAsync();
        await Dados.Preparar(c, turno);
        await using var tx = modo == "solta" ? null : await c.BeginTransactionAsync();
        bool falhou = false;
        try
        {
            await Registrar(c, turno, "Lia", modo == "valida" ? "fim" : " ");
            if (tx != null) await tx.CommitAsync();
        }
        catch (PostgresException erro) when (erro.SqlState == "23514")
        {
            falhou = true;
            Console.WriteLine($"motivo rejeitado={erro.SqlState}");
            if (tx != null) await tx.RollbackAsync();
        }

        await using var auditor = await fonte.OpenConnectionAsync();
        int ativas = await Dados.Contar(auditor, turno);
        int recibos = await Dados.Contar(auditor, turno, true);
        Console.WriteLine($"ativas={ativas} recibos={recibos}");
        return (falhou, ativas, recibos) switch
        {
            (true, 1, 0) => 14,
            (true, 2, 0) when modo == "atomica" => 0,
            (false, 1, 1) when modo == "valida" => 0,
            _ => 15
        };
    }
}
```

Leia o `WHERE` inteiro. Se a pessoa já saiu, o comando afeta zero linhas. Uma segunda execução não deve gerar um recibo novo. O número de linhas afetadas faz parte da decisão. O método assume que quem chama avaliou a cobertura. Ele próprio ainda não pergunta se alguém ficará.

O `catch` reconhece especificamente `23514`, violação de `CHECK`. O roteiro escolheria mal se tratasse queda de rede como justificativa inválida. Dentro de uma transação, depois de um erro como esse, seguir com outro comando ordinário antes de desfazer o bloco levaria ao estado `25P02`. Aqui desfazemos explicitamente. A saída do escopo também descarta a transação se surgir uma exceção não prevista.

O auditor abre outra conexão enquanto a primeira continua em uso. Isso evita aprovar uma mudança só porque a própria conexão da escrita já consegue enxergá-la.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova");
```

**Por**

```csharp
if (args is ["saida", "solta" or "atomica" or "valida"])
    return await Saida.Provar(fonte, args[1]);

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida");
```

## Três ensaios, uma alteração por vez

Nos dois primeiros ensaios o motivo é inválido. Muda apenas o limite da transação. Nos dois últimos existe transação. Muda apenas o motivo.

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- saida solta
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- saida atomica
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- saida valida
echo "$?"
```

```text
motivo rejeitado=23514
ativas=1 recibos=0
14
motivo rejeitado=23514
ativas=2 recibos=0
0
ativas=1 recibos=1
0
```

O zero no segundo caso quer dizer que a bancada demonstrou a rejeição sem efeito parcial. Não significa que Lia saiu. O terceiro caso é essencial. Uma implementação que sempre desistisse antes de escrever poderia preservar a contagem inicial e nunca conseguir atender ninguém.

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | dotnet | shell | down" ;;
  saida) escala saida "$@" ;;
```

```bash
# Máquina A
./m saida solta
echo "$?"
./m saida atomica
echo "$?"
./m saida valida
echo "$?"
```

Siga a identidade da baixa. Esse detalhe detecta uma troca de pessoa que contagens agregadas deixariam passar.

```bash
# Máquina A
./m sql -c "SELECT p.pessoa, p.ativa, r.motivo FROM presenca p LEFT JOIN recibo r USING (turno,pessoa) WHERE turno='oficina' ORDER BY pessoa;"
```

Lia deve aparecer inativa, com `fim`. Rui continua ativo, sem recibo. O `LEFT JOIN` mantém justamente a linha de Rui, que desapareceria em uma junção interna.

## O que já vimos de ACID?

**Atomicidade** dá ao grupo a propriedade de acontecer por inteiro ou ser desfeito. **Consistência** exige que a transição preserve as regras definidas. Algumas estão nas restrições, outras ainda dependem das decisões do programa. **Isolamento** trata das interferências possíveis entre transações. **Durabilidade** trata do que uma confirmação bem-sucedida garante diante de falhas, sob as configurações e o armazenamento adotados. O experimento de hoje mediu diretamente a primeira propriedade. Não desligamos a máquina nem disputamos a última vaga.

## Sua vez

Uma mensagem de celular confirma a saída. Se for enviada entre `UPDATE` e `INSERT`, o que acontece no modo `atomica`? Se for enviada logo depois de confirmar, que falha ainda cabe nessa janela? Desenhe uma solução que admita queda do processo em qualquer uma das linhas.

### Depois da tentativa

Desfazer a transação não recolhe uma mensagem já entregue. Esperar o commit evita o aviso da saída rejeitada, mas uma queda depois do commit pode perder o envio. Uma opção é gravar a intenção na mesma transação e dar a outro processo a responsabilidade de entregá-la com identificação de duplicatas. O projeto Avisos trata dessa entrega. Antes de acrescentar um novo processo, descubra o que ele conseguiria ler enquanto o balcão ainda decide.

[Voltar ao sumário](Sum%C3%A1rio.md)
