# 6. O preço de cem linhas

O relatório do turno mostra código, saldo disponível e unidades entregues. Na demonstração havia uma peça. Na segunda-feira o operador abre uma página de cem e o carregamento começa a incomodar. O desenvolvedor olha para o código, vê duas consultas LINQ e procura um índice.

**Quanto custa o laço?** Uma consulta busca as peças. Dentro de um `foreach`, outra soma as retiradas da peça atual. Para cem peças, quantos comandos de leitura cruzam a conexão? Anote o número antes de pedir o SQL.

## Faça a pergunta inteira

A tela precisa de quatro valores por peça. Carregar todos os comprovantes permitiria somá-los em C#, mas transportar cada comprovante custa memória e tráfego. A mesma pergunta pode ser feita ao banco como uma [projeção](https://learn.microsoft.com/en-us/ef/core/performance/efficient-querying#project-only-properties-you-need).

**Arquivo `src/Estoque/Report.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

record Line(int Id, string Code, int Balance, long Issued);

static class Report
{
    public static IQueryable<Line> Query(Inventory db, int after, int limit) =>
        db.Parts.Where(p => p.Id > after).OrderBy(p => p.Id).Take(limit)
            .Select(p => new Line(p.Id, p.Code, p.Balance,
                p.Withdrawals.Sum(w => (long)w.Quantity)));

    public static async Task<IResult> List(Inventory db, int? after, int? limit, CancellationToken ct)
    {
        if (after < 0 || limit is < 1 or > 100) return Results.BadRequest();
        return Results.Ok(await Query(db, after ?? 0, limit ?? 20).ToListAsync(ct));
    }
}
```

Siga a expressão `Query` até a última linha. `Where` restringe os IDs. `OrderBy` torna a ordem determinística. `Take` define o tamanho máximo. `Select` descreve o resultado necessário. `Sum` está dentro da árvore de expressão que o provedor recebe. Em vez de pedir os movimentos de cada entidade já carregada, deixamos o banco somar as quantidades.

A conversão para `long` aumenta o intervalo da soma. Uma peça sem saídas deve exibir zero. A consulta não devolve instâncias de `Part` nem de `Withdrawal` para rastrear. `IQueryable` permite compor a consulta enquanto o contexto está vivo. `ToListAsync` executa e materializa o resultado no escopo da requisição.

O primeiro pedido omite `after`. Para avançar, passe o último ID recebido. A condição é estritamente maior para não repetir a fronteira. O limite padrão é vinte e o máximo é cem. Esta lista pode mudar durante a navegação. Se a equipe quiser o fechamento exato de um turno, ainda teremos de definir o instante de referência.

## Construa um contador que possa discordar de você

Vamos medir os comandos de leitura assíncronos do EF emitidos durante a listagem. Um [interceptor de comandos](https://learn.microsoft.com/en-us/ef/core/logging-events-diagnostics/interceptors#database-interception) recebe uma notificação no ponto em que o EF vai executar o comando. É mais confiável que contar linhas de log, pois um comando pode ocupar várias linhas.

O contador pertence a um contexto exclusivo da experiência. A primeira metade do arquivo mostra a consulta custosa. A segunda constrói dados descartáveis, mede as duas versões e compara os resultados. Tente localizar o exato ponto em que a consulta do laço é executada.

**Arquivo `src/Estoque/Measure.cs`**

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;

sealed class Counter : DbCommandInterceptor
{
    public int Reads { get; private set; }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData data, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Reads++;
        return base.ReaderExecutingAsync(command, data, result, cancellationToken);
    }
}

static class Measure
{
    private static async Task<List<Line>> Slow(Inventory db, int after, int limit)
    {
        var parts = await db.Parts.AsNoTracking().Where(p => p.Id > after)
            .OrderBy(p => p.Id).Take(limit).ToListAsync();
        var lines = new List<Line>();
        foreach (var part in parts)
        {
            var qty = await db.Withdrawals.Where(w => w.PartId == part.Id)
                .SumAsync(w => (long)w.Quantity);
            lines.Add(new Line(part.Id, part.Code, part.Balance, qty));
        }
        return lines;
    }

    public static async Task Run(string connection)
    {
        var count = new Counter();
        var options = new DbContextOptionsBuilder<Inventory>()
            .UseNpgsql(connection).AddInterceptors(count).Options;
        await using var db = new Inventory(options);
        await using var tx = await db.Database.BeginTransactionAsync();
        var batch = Guid.NewGuid().ToString("N");
        var parts = Enumerable.Range(1, 100).Select(i => new Part
        {
            Code = $"MED-{batch}{i:D3}", Balance = 1
        }).ToArray();
        db.Parts.AddRange(parts);
        await db.SaveChangesAsync();
        foreach (var p in parts)
            db.Withdrawals.Add(new Withdrawal
            {
                PartId = p.Id, Operation = Guid.NewGuid(), Quantity = 2
            });
        await db.SaveChangesAsync();
        var after = parts.Min(p => p.Id) - 1;
        db.ChangeTracker.Clear();

        Console.WriteLine(Report.Query(db, after, 1).ToQueryString());
        foreach (var n in new[] { 1, 100 })
        {
            var before = count.Reads;
            var slow = await Slow(db, after, n);
            var cost = count.Reads - before;
            before = count.Reads;
            var fast = await Report.Query(db, after, n).ToListAsync();
            var actual = count.Reads - before;
            Console.WriteLine($"Linhas={n} laço={cost} projeção={actual}");
            if (fast.Count != n || !slow.SequenceEqual(fast) ||
                fast.Any(x => x.Issued != 2 || !x.Code.StartsWith($"MED-{batch}")))
                throw new Exception("Confira a amostra e o conteúdo das linhas.");
            if (cost != n + 1 || actual != 1)
                throw new Exception("A quantidade de comandos mudou.");
        }
        await tx.RollbackAsync();
    }
}
```

A amostra foi desenhada para descobrir mais de um erro.

- Cada peça tem uma retirada de duas unidades. Trocar soma por contagem de comprovantes devolve um e falha na conferência dos valores.
- Os códigos têm um prefixo por rodada. A consulta exige as linhas esperadas. Execute sem outros escritores para evitar que um cadastro concorrente apareça no meio da amostra.
- O contador pode ter observado comandos durante a preparação. Subtraímos o valor do início de cada medição, isolando as consultas que queremos comparar.
- A transação é revertida depois da prova. As linhas de teste desaparecem. As sequências de IDs podem avançar. Não rode essa medição em uma base real.

A limpeza do rastreador vem depois de salvar a amostra dentro da transação. As consultas continuam enxergando as escritas dessa mesma transação. `SequenceEqual` compara os registros `Line` por seus valores e pela ordem. Dois algoritmos que devolvem resultados diferentes não são substitutos.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
}
app.Run();
```

**Por**

```csharp
}
app.MapGet("/pecas", Report.List);
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "consultas")
{
    await Measure.Run(connection);
    return;
}
app.Run();
```

## Compare a previsão com a execução

Com A parado, use primeiro o comando completo.

```bash
# Máquina
docker compose exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=consultas
./m sql -c "SELECT count(*) FROM parts WHERE code LIKE 'MED-%';"
```

`ToQueryString` mostra uma tradução útil para investigação. É o contador que mede as execuções. Na bancada, a parte principal do SQL continha uma subconsulta correlacionada a `p.id` com `sum` e `COALESCE`, que fornece zero quando não há retiradas.

| Peças | Consulta inicial e uma soma por peça | Projeção |
| --- | --- | --- |
| 1 | 2 comandos | 1 comando |
| 100 | 101 comandos | 1 comando |

O padrão ficou conhecido como **N+1**. Uma busca inicial e outra para cada elemento. Aqui não habilitamos carregamento preguiçoso. O laço explícito já é suficiente para criar o problema. Na base deste exercício, a última consulta no `psql` deve devolver zero para os dados de medição.

**Qual evidência ainda falta?** Um comando pode executar cem buscas internas ou examinar uma tabela inteira. Este interceptor não conta linhas inspecionadas pelo PostgreSQL, bytes enviados, comandos síncronos ou tempo gasto na rede. O resultado justifica retirar as idas e voltas adicionais. Não permite anunciar que a aplicação ficou 101 vezes mais rápida.

**Em `m`, substitua**

```sh
    race) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=disputa ;;
    help|-h|--help)
```

**Por**

```sh
    race) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=disputa ;;
    count) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=consultas ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  race                Disputar uma peça com duas conexões
HELP
```

**Por**

```sh
  race                Disputar uma peça com duas conexões
  count               Contar comandos da listagem
HELP
```

```bash
# Máquina A
./m help
./m count
./m run
```

Mantenha a API em A. Na máquina, em B, use `./m shell` para voltar a `dev`. Lá dentro use a porta 5096 mesmo se tiver escolhido outra porta na máquina.

```bash
# dev B
base=http://127.0.0.1:5096
pagina=$(curl -fsS "$base/pecas?limit=2")
echo "$pagina" | jq .
ultimo=$(echo "$pagina" | jq -er '.[-1].id')
curl -fsS "$base/pecas?after=$ultimo&limit=2" | jq .
curl -i "$base/pecas?limit=101"
```

Após as consultas, volte à máquina com `exit` em B. O exemplo pressupõe que a base já contém as peças do laboratório. Em uma base vazia, `[]` é uma resposta válida e não há último ID. As aspas na URL impedem que o Bash interprete `&` como uma instrução para executar em segundo plano. O limite fora do contrato recebe `400`.

## Exercício · Faça a implementação pior passar na conferência dos dados

Em `Measure.cs`, altere temporariamente a linha que atribui `fast` para `var fast = await Slow(db, after, n);`. Pare a API e rode `./m count`. Qual asserção falha primeiro?

**Resposta comentada.** As duas listas continuam idênticas. Na primeira amostra a saída mostra `Linhas=1 laço=2 projeção=2`. A verificação do número de comandos falha. Restaure `Report.Query` e execute de novo. Se o teste comparasse apenas valores, a regressão continuaria invisível.

Uma contagem fixa de um comando não é uma lei universal. Quando a tela precisa das coleções completas, consultas divididas podem evitar multiplicação de linhas. Compare a [discussão de consultas únicas e divididas](https://learn.microsoft.com/en-us/ef/core/querying/single-split-queries) com a nossa tela de quatro campos. A regra de uma leitura pertence a esta projeção e a este provedor.

## Uma consulta para cada linha

Se uma página com dez peças faz onze consultas, quantas você prevê com cinquenta peças? Que resultado derrubaria a hipótese?

**Resposta comentada.** Se houver uma busca inicial e uma por peça, serão 51. Se continuarem onze, procure outro limite ou algum reaproveitamento de dados. Compare o conteúdo das mesmas cinquenta linhas antes de considerar uma versão mais barata. Deixar de trazer parte do relatório também reduz o trabalho.

**A seguir** · [Uma prova em banco vazio](07%20-%20Uma%20prova%20em%20banco%20vazio.md)
