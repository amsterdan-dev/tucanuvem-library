# 10. Quando o filtro traz uma linha a mais

Lia pede que o conferente veja apenas saídas de mais de duas unidades. A peça tem três comprovantes, de 2, 3 e 4. A consulta inclui `Where(w => w.Quantity > 2)`. Na máquina de Mauro aparecem dois. Ao abrir o detalhe completo e pedir o filtro dentro da mesma unidade de trabalho, aparecem três.

**Qual é a sua primeira suspeita?** Um filtro traduzido errado, uma linha nova no banco ou um objeto que já estava em memória? Vamos manter os dados fixos e mudar uma coisa de cada vez.

## Distinga coleção vazia de relação carregada

`Part.Withdrawals` nasce como uma lista vazia. Isso evita testar a lista contra `null`. Nada nesse inicializador diz ao banco que queremos as retiradas. O EF pode conhecer uma peça sem conhecer seus comprovantes.

Prepare uma experiência com três leituras da mesma relação. A primeira busca a peça, verifica `IsLoaded` e depois pede explicitamente a coleção. A segunda pede a peça junto com a coleção em uma consulta. A terceira separa as duas leituras. Só depois de medir as três voltaremos ao filtro.

**Arquivo `src/Estoque/Loading.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

static class Loading
{
    public static async Task Run(string connection)
    {
        var counter = new Counter();
        var options = new DbContextOptionsBuilder<Inventory>()
            .UseNpgsql(connection).AddInterceptors(counter).Options;
        await using var db = new Inventory(options);
        await using var tx = await db.Database.BeginTransactionAsync();
        var part = new Part { Code = $"REL-{Guid.NewGuid():N}", Balance = 0 };
        foreach (var n in new[] { 2, 3, 4 })
            part.Withdrawals.Add(new Withdrawal { Quantity = n, Operation = Guid.NewGuid() });
        db.Add(part);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var root = db.Parts.Where(p => p.Id == part.Id);
        var start = counter.Reads;
        var tracked = await root.SingleAsync();
        var collection = db.Entry(tracked).Collection(p => p.Withdrawals);
        if (collection.IsLoaded || tracked.Withdrawals.Count != 0) throw new Exception("Já carregada");
        await collection.LoadAsync();
        Check("explícita", tracked, counter.Reads - start, 2);
        if (!ReferenceEquals(tracked, await db.Parts.FindAsync(part.Id)))
            throw new Exception("Identidade divergente");

        var graph = root.AsNoTracking().Include(p => p.Withdrawals);
        start = counter.Reads;
        Check("única", await graph.AsSingleQuery().SingleAsync(), counter.Reads - start, 1);
        start = counter.Reads;
        Check("dividida", await graph.AsSplitQuery().SingleAsync(), counter.Reads - start, 2);

        var filtered = root.Include(p => p.Withdrawals.Where(w => w.Quantity > 2));
        var reused = await filtered.SingleAsync();
        var fresh = await filtered.AsNoTracking().SingleAsync();
        Console.WriteLine($"Filtro com rastreamento={reused.Withdrawals.Count} sem={fresh.Withdrawals.Count}");
        if (!reused.Withdrawals.Select(w => w.Quantity).Order().SequenceEqual([2, 3, 4]) ||
            !fresh.Withdrawals.Select(w => w.Quantity).Order().SequenceEqual([3, 4]))
            throw new Exception("Confira o estado do contexto");
        await tx.RollbackAsync();
    }

    private static void Check(string mode, Part part, int reads, int expected)
    {
        var total = part.Withdrawals.Sum(w => w.Quantity);
        if (reads != expected || total != 9 || part.Withdrawals.Count != 3)
            throw new Exception($"Falha na leitura {mode}");
        Console.WriteLine($"{mode} comandos={reads} total={total}");
    }
}
```

Por que ordenar e comparar as quantidades? Um filtro por valores menores que quatro também traz duas linhas, mas traz 2 e 3. Queremos 3 e 4 na consulta sem rastreamento. Ordenar as quantidades antes de comparar evita depender da ordem em que o banco entrega as linhas.

A transação permite montar o caso inteiro e desfazer os dados no fim. Depois de `SaveChangesAsync`, o contexto já conhece a peça **e** todas as saídas que acabamos de criar. `Clear` remove essa informação do rastreador antes da primeira medição. Use esse recurso com cuidado. Ele também deixa de acompanhar edições ainda não salvas.

Repare na diferença entre `root` e `tracked`. O primeiro é uma consulta que ainda pode ser composta. O segundo é o objeto materializado. O acesso a `Collection` fornece a entrada da navegação e `LoadAsync` pede os dados. É o [carregamento explícito](https://learn.microsoft.com/en-us/ef/core/querying/related-data/explicit). A busca pela chave com `FindAsync` encontra o objeto acompanhado. A prova de identidade compara as referências com `ReferenceEquals`.

**Em `src/Estoque/Program.cs`, substitua**

```csharp
app.MapGet("/pecas/{id:int}/historico", History.Read);
app.Run();
```

**Por**

```csharp
app.MapGet("/pecas/{id:int}/historico", History.Read);
if (app.Environment.IsDevelopment() && app.Configuration["Experimento"] == "relacoes")
{
    await Loading.Run(connection);
    return;
}
app.Run();
```

## Confira a conta antes de olhar o filtro

```bash
# Máquina
docker compose exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=relacoes
```

O argumento depois de `--` chega à aplicação. A chave seleciona o experimento em Development e o processo termina sem abrir o servidor. O contador do capítulo 6 é lido imediatamente antes e depois de cada estratégia. Assim, criar a amostra não entra no custo da consulta.

| Estratégia | Leituras | Unidades na coleção |
| --- | --- | --- |
| Explícita | 2 | 9 |
| Uma consulta com `Include` | 1 | 9 |
| `AsSplitQuery` | 2 | 9 |

Uma consulta pode repetir os campos da peça para cada saída. Nesta relação única há repetição de dados do pai. Imagine agora uma segunda coleção no mesmo nível, por exemplo quatro fotos da peça. Se as duas coleções forem combinadas por junções independentes, três retiradas e quatro fotos podem resultar em doze linhas. Separar consultas evita esse produto, mas custa novas idas ao banco. Entre elas outra transação pode mudar os dados. Compare os [custos das consultas únicas e divididas](https://learn.microsoft.com/en-us/ef/core/querying/single-split-queries).

## Explique o terceiro comprovante

```text
Filtro com rastreamento=3 sem=2
```

Volte à primeira estratégia. Quando `LoadAsync` terminou, a peça rastreada já tinha as três saídas. Nas consultas seguintes usamos `AsNoTracking` para medir outros objetos. Elas deixaram intacto o primeiro conjunto.

Ao materializar novamente a peça com rastreamento, o EF reutiliza a instância conhecida e mantém relacionados os objetos que conhece pelas chaves. Esse [ajuste das navegações](https://learn.microsoft.com/en-us/ef/core/querying/related-data/eager#filtered-include) é chamado de *relationship fixup*. O filtro da consulta não manda apagar da lista um objeto que já estava ligado à peça. Com `AsNoTracking` o resultado é montado sem incorporar aquela coleção anterior.

Para uma tela com um contrato estreito como o do extrato, prefiro projetar os valores que vou entregar. Para editar a peça com todas as saídas em uma operação curta, a identidade dos objetos pode ajudar. Um `DbContext` compartilhado por várias requisições traria estado antigo e ainda exporia o contexto a uso simultâneo.

## Torne a diferença observável nas próximas mudanças

**Em `m`, substitua**

```sh
    plan) fixed "$@"; compose_exec db psql -X -v ON_ERROR_STOP=1 -U estoque -d estoque < scripts/plano.sql ;;
    help|-h|--help)
```

**Por**

```sh
    plan) fixed "$@"; compose_exec db psql -X -v ON_ERROR_STOP=1 -U estoque -d estoque < scripts/plano.sql ;;
    load) fixed "$@"; compose_exec dev dotnet run --project src/Estoque --no-launch-profile -- --Experimento=relacoes ;;
    help|-h|--help)
```

**Em `m`, substitua**

```sh
  plan                Comparar dois planos na mesma amostra
HELP
```

**Por**

```sh
  plan                Comparar dois planos na mesma amostra
  load                Comparar o carregamento de relações
HELP
```

**Em `scripts/preparar.sh`, substitua**

```bash
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=consultas
```

**Por**

```bash
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=consultas
dotnet run --project src/Estoque --no-build --no-launch-profile -- --Experimento=relacoes
```

```bash
# Máquina
./m load
./m sql -c "SELECT count(*) FROM parts WHERE code LIKE 'REL-%';"
```

Na bancada reservada para o livro, espere zero cadastros dessa amostra após a reversão. O contador de identificadores pode ter avançado.

## Exercício · Um filtro em um contexto vazio

Insira temporariamente `db.ChangeTracker.Clear();` logo antes de `var filtered`, rode `./m load` e preveja qual verificação vai falhar. Desfaça a experiência e repita.

**Resposta comentada.** As duas coleções passam a ter dois itens. A exceção final mostra que o teste dependia de um contexto já preenchido. Se a consulta filtrada fosse a primeira operação, o defeito relatado por Lia ficaria invisível no teste. Na próxima investigação vamos remover até as entidades da leitura e observar o que muda no próprio PostgreSQL.

## Qual observação separa as hipóteses?

Se o banco tivesse realmente gravado uma saída extra, uma consulta sem rastreamento na mesma transação deveria voltar a mostrar as mesmas três linhas depois do filtro?

**Resposta comentada.** Compare as chaves devolvidas pelo SQL com as que estão na coleção. Se o SQL traz apenas as duas saídas acima de duas unidades, mas o objeto inclui a de duas, investigue a associação automática com entidades já rastreadas. Nesta amostra, continue na mesma transação. Uma conexão independente não enxerga os dados que acabamos de inserir e ainda não confirmamos. Use `AsNoTracking()` para comparar ou limpe o rastreamento antes da consulta, como no exercício anterior.

**A seguir** · [O saldo mudou entre duas leituras](11%20-%20O%20saldo%20mudou%20entre%20duas%20leituras.md)
