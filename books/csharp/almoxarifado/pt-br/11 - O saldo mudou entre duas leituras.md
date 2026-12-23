# 11. O saldo mudou entre duas leituras

Lia lê o saldo no início da conferência. Há duas unidades. Mauro entrega uma, confirma a operação e volta ao balcão. Lia lê o saldo outra vez **dentro da mesma transação**.

Escreva dois números antes de continuar. Quanto Lia verá na segunda leitura? E se ela tentar entregar a unidade que lhe cabe, ainda conseguirá gravar?

## Separe o que a aplicação sabe do que o banco deixa ver

No capítulo anterior uma entidade já conhecida mudou nossa percepção da consulta. Agora vamos projetar somente o inteiro `Balance`. As duas consultas vão ao banco. Entre elas uma segunda conexão confirmará a retirada de Mauro.

A ordem importa. Se disparássemos duas tarefas e esperássemos que o relógio resolvesse a disputa, poderíamos passar dezenas de execuções sem reproduzir o caso. Aqui Lia espera pela confirmação de Mauro antes de fazer a segunda leitura. A primeira leitura não pede bloqueio de escrita.

**Arquivo `src/Estoque/Isolation.cs`**

```csharp
using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

static class Isolation
{
    public static async Task Run(string connection)
    {
        var options = new DbContextOptionsBuilder<Inventory>().UseNpgsql(connection).Options;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        foreach (var level in new[] { IsolationLevel.ReadCommitted, IsolationLevel.RepeatableRead })
            await Compare(options, level, timeout.Token);
    }

    private static async Task Compare(DbContextOptions<Inventory> options,
        IsolationLevel level, CancellationToken ct)
    {
        await using var other = new Inventory(options);
        var item = new Part { Code = $"ISO-{Guid.NewGuid():N}", Balance = 2 };
        other.Add(item);
        await other.SaveChangesAsync(ct);
        var key = Guid.NewGuid();
        var retries = 0;
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                await using var db = new Inventory(options);
                await using var tx = await db.Database.BeginTransactionAsync(level, ct);
                var row = db.Parts.Where(p => p.Id == item.Id);
                var before = await row.Select(p => p.Balance).SingleAsync(ct);
                if (attempt == 1)
                {
                    var ok = await new StockLedger(other)
                        .Withdraw(item.Id, new Order(Guid.NewGuid(), 1), ct);
                    if (!ok) throw new Exception("Falhou a retirada concorrente.");
                }
                var after = await row.Select(p => p.Balance).SingleAsync(ct);
                Console.WriteLine($"{level} tentativa={attempt} leu {before} e {after}");
                var sameSnapshot = level == IsolationLevel.RepeatableRead && attempt == 1;
                if (before != (attempt == 1 ? 2 : 1) || after != (sameSnapshot ? 2 : 1))
                    throw new Exception("Visibilidade inesperada.");
                var affected = await row.Where(p => p.Balance > 0)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Balance, p => p.Balance - 1), ct);
                if (affected != 1) throw new Exception("Saldo insuficiente.");
                db.Add(new Withdrawal { Operation = key, PartId = item.Id, Quantity = 1 });
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                break;
            }
            catch (Exception e) when (attempt < 3 &&
                e.GetBaseException() is PostgresException { SqlState: "40001" })
            {
                retries++;
                Console.WriteLine("40001 — recomeçando a transação");
                await Task.Delay(Random.Shared.Next(20, 80) * attempt, ct);
            }
        }
        var result = await other.Parts.Where(p => p.Id == item.Id)
            .Select(p => new { p.Balance, Count = p.Withdrawals.Count,
                HasKey = p.Withdrawals.Any(w => w.Operation == key),
                Total = p.Withdrawals.Sum(w => w.Quantity) }).SingleAsync(ct);
        if (result.Balance != 0 || result.Count != 2 || result.Total != 2 || !result.HasKey ||
            retries != (level == IsolationLevel.ReadCommitted ? 0 : 1))
            throw new Exception("Saldo, histórico ou repetições incorretos.");
        Console.WriteLine($"{level} repetições={retries} saldo=0 saídas=2");
    }
}
```

Leia primeiro apenas o caminho feliz. O contexto `other` cadastra a peça e simula o outro balcão. `db` abre a transação de Lia. A condição `attempt == 1` garante que Mauro faça uma única retirada. A tentativa seguinte pertence somente a Lia. Suas decisões, o débito e o registro do comprovante pertencem à mesma transação. A chave do pedido de Lia é escolhida uma vez, fora do laço.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
}
app.Run();
```

**Por**

```csharp
}
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "isolamento")
{
    await Isolation.Run(connection);
    return;
}
app.Run();
```

```bash
# Máquina
docker compose exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=isolamento
```

Acompanhe primeiro as leituras, depois a escrita. A nossa saída foi esta.

```text
ReadCommitted tentativa=1 leu 2 e 1
ReadCommitted repetições=0 saldo=0 saídas=2
RepeatableRead tentativa=1 leu 2 e 2
40001 — recomeçando a transação
RepeatableRead tentativa=2 leu 1 e 1
RepeatableRead repetições=1 saldo=0 saídas=2
```

Em `ReadCommitted`, cada um desses comandos de leitura vê o que estava confirmado no início do comando. A segunda consulta já vê a entrega de Mauro. A atualização condicional encontra uma unidade e a consome.

Em `RepeatableRead`, as consultas compartilham a visão estabelecida na primeira instrução de acesso aos dados da transação. A segunda leitura ainda mostra duas unidades. Tentar atualizar a linha alterada por outra transação depois daquela visão leva a uma falha de serialização. A visão estável foi útil para ler. Ela não reservou a peça. O comportamento detalhado depende do banco. Aqui estamos estudando o [isolamento do PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html).

## Qual parte merece uma segunda tentativa?

Durante a construção da experiência, um `catch` que esperava diretamente `PostgresException` deixou a falha escapar. O provedor a apresentou dentro de outra exceção. O filtro verifica a causa de base e o código SQLSTATE `40001`. Não depende de uma mensagem de erro traduzida.

O descarte assíncrono fecha a transação que falhou e o contexto daquela tentativa. A próxima iteração cria ambos de novo, relê o saldo e refaz a decisão. O número máximo é três tentativas no total. Uma espera curta com variação aleatória reduz a chance de dois competidores voltarem juntos. O cancelamento também interrompe a espera. O limite de 45 segundos vale para a experiência toda.

A orientação do PostgreSQL para [falhas de serialização](https://www.postgresql.org/docs/18/mvcc-serialization-failure-handling.html) inclui repetir a lógica que decidiu quais comandos emitir. Não reutilize um saldo calculado antes do conflito. Se habilitar uma [estratégia de execução do EF](https://learn.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency), coordene com ela a unidade inteira de repetição. Duas políticas independentes podem multiplicar o número de tentativas.

## Leve a prova para a bancada

**Em `m`, substitua**

```sh
    load) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=relacoes ;;
    help|-h|--help)
```

**Por**

```sh
    load) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=relacoes ;;
    isolate) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=isolamento ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  load                Comparar o carregamento de relações
HELP
```

**Por**

```sh
  load                Comparar o carregamento de relações
  isolate             Observar leituras e repetir a transação
HELP
```

**Em `scripts/preparar.sh`, substitua**

```bash
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=relacoes
```

**Por**

```bash
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=relacoes
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=isolamento
```

```bash
# Máquina
./m isolate
./m sql -c "SELECT p.code,p.balance,count(w.id),sum(w.quantity)
FROM parts p LEFT JOIN withdrawals w ON w.part_id=p.id
WHERE p.code LIKE 'ISO-%' GROUP BY p.id ORDER BY p.id DESC LIMIT 2;"
```

A verificação `HasKey` procura a chave criada antes do laço. Gerar outro identificador ao tentar de novo poderia preservar saldo e quantidade de saídas e ainda assim perder o vínculo com o pedido de Lia.

Cada execução cria duas peças de estudo. As duas últimas devem mostrar saldo zero, dois comprovantes e duas unidades entregues. Só uma precisou recomeçar. A prova exige também a contagem de repetições para detectar uma experiência que acabou por evitar o conflito.

## Exercício · E se a conexão cair durante o commit?

O banco recebeu `COMMIT`. A conexão caiu antes de Lia receber a confirmação. Devemos passar esse caso pelo mesmo filtro e executar tudo outra vez?

**Resposta comentada.** Com `40001` sabemos que a transação em questão falhou. Na queda de conexão junto à confirmação, o resultado pode ser desconhecido. Se a operação já valeu, uma nova chave para o mesmo pedido permite outro débito. Precisamos identificar a intenção original e procurar uma prova persistente do resultado. Nosso histórico já guarda parte dessa resposta.

**A seguir** · [O pedido que perdeu a resposta](12%20-%20O%20pedido%20que%20perdeu%20a%20resposta.md)
