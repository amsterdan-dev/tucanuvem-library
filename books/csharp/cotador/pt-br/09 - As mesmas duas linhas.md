# 9. As mesmas duas linhas

O depósito revisa a fila da loja inteira e quer ver os dois menores fretes ainda pendentes, até um limite informado. Esta consulta compara registros do balcão. A escolha da transportadora de cada pacote já aconteceu no capítulo 6.

Joana deixa seis fichas em cima da mesa. Os preços são 2.500, 1.321, 100, 200, 1.400 e 1.350 centavos. A ficha de 100 foi recusada e a de 200 já foi aceita. Ambas saíram da lista de pendências. Com o limite de 1.400, há três candidatas e espaço para duas. Antes de pensar em banco, separe as duas que gostaria de receber.

## Specification · O que torna uma ficha elegível

O critério é “pendente e dentro do orçamento”. A ordenação e a quantidade pertencem à lista que o depósito quer montar. Mantê-las separadas permite fazer uma contagem amanhã com a mesma definição de elegibilidade. A ideia aparece no texto [Specifications, de Eric Evans e Martin Fowler](https://martinfowler.com/apsupp/spec.pdf).

A propriedade `Criteria` devolve uma árvore de expressão. O provedor pode inspecioná-la e traduzi-la. A operação `Compile()` produz uma função que roda sobre objetos já materializados. Vamos observar a diferença.

## Repository · Uma fronteira precisa oferecer alguma coisa

No mesmo arquivo, escreva duas propostas. `Repository<T>` sabe adicionar uma entidade e trazer todas as linhas. `IQuotes` nomeia uma pergunta deste balcão. O retorno de leitura é uma lista de ofertas, suficiente para esse relatório de preços. Uma tela que também precise decidir a cotação teria de receber a identidade.

**Arquivo `src/Freight/Queries.cs`**

```csharp
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace Freight;

public sealed record PendingWithin(int MaxCents)
{
    public Expression<Func<Quote, bool>> Criteria =>
        q => q.Status == Status.Pending && q.Cents <= MaxCents;
}

public sealed class Repository<T>(Ledger db) where T : class
{
    public void Add(T item) => db.Set<T>().Add(item);
    public List<T> All() => db.Set<T>().AsNoTracking().ToList();
}

public interface IQuotes
{
    void Add(Quote quote);
    Offer[] Shortlist(PendingWithin filter);
}

public sealed class Quotes(Ledger db) : IQuotes
{
    public void Add(Quote quote) => db.Quotes.Add(quote);

    public Offer[] Shortlist(PendingWithin filter) =>
        db.Quotes.AsNoTracking().Where(filter.Criteria)
            .OrderBy(q => q.Cents).ThenBy(q => q.Id).Take(2)
            .Select(q => new Offer(q.Carrier, q.Cents)).ToArray();
}
```

Na descrição de [Repository, de Martin Fowler](https://martinfowler.com/eaaCatalog/repository.html), a coleção oferecida ao consumidor medeia o acesso ao mapeamento. Observe quais detalhes cada assinatura deixa escapar. Expor `IQueryable` daria liberdade de composição, ao custo de deixar tradução e tempo de vida da consulta nas mãos de quem chama.

## A mesma prova para três caminhos

Cada linha do teste cria um banco novo, adiciona os mesmos registros por uma das alternativas e confirma uma única vez. O segundo contexto executa a consulta. Empates usam a chave como segundo critério. O teste adicional deixa uma linha de 1.400 visível, pois na primeira experiência ela seria eliminada pelo limite de duas fichas mesmo com uma comparação inclusiva.

**Arquivo `tests/Checks/QueryTests.cs`**

```csharp
using Freight;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class QueryTests
{
    [Theory]
    [InlineData("direto")]
    [InlineData("generico")]
    [InlineData("especifico")]
    public void MesmoPedidoTresImplementacoes(string style)
    {
        using var lab = new Lab();
        using (var write = lab.Open())
        {
            foreach (var price in new[] { 2500, 1321, 100, 200, 1400, 1350 })
            {
                var item = new Quote(new Offer("loja", price));
                if (price == 100) item.Decline();
                if (price == 200) item.Accept();
                switch (style)
                {
                    case "direto": write.Quotes.Add(item); break;
                    case "generico": new Repository<Quote>(write).Add(item); break;
                    default: new Quotes(write).Add(item); break;
                }
            }
            Assert.Equal(6, write.SaveChanges());
        }

        using var read = lab.Open();
        lab.Sql.Commands.Clear();
        var spec = new PendingWithin(1400);
        IQuotes specific = new Quotes(read);
        Offer[] result = style switch
        {
            "direto" => read.Quotes.AsNoTracking().Where(spec.Criteria)
                .OrderBy(q => q.Cents).ThenBy(q => q.Id).Take(2)
                .Select(q => new Offer(q.Carrier, q.Cents)).ToArray(),
            "generico" => new Repository<Quote>(read).All().Where(spec.Criteria.Compile())
                .OrderBy(q => q.Cents).ThenBy(q => q.Id).Take(2)
                .Select(q => new Offer(q.Carrier, q.Cents)).ToArray(),
            _ => specific.Shortlist(spec)
        };

        Assert.Equal(new[] { new Offer("loja", 1321), new Offer("loja", 1350) }, result);
        var sql = Assert.Single(lab.Sql.Commands);
        TestContext.Current.TestOutputHelper?.WriteLine(sql);
        foreach (var part in new[] { "WHERE", "ORDER BY", "LIMIT" })
            Assert.Equal(style != "generico", sql.Contains(part, StringComparison.Ordinal));
    }

    [Fact]
    public void MesmoPrecoSegueAChave()
    {
        using var lab = new Lab();
        using var db = lab.Open();
        var offers = new[] { "norte", "sul", "clube" }
            .Select(name => new Quote(new Offer(name, 1321)))
            .OrderBy(q => q.Id).ToArray();
        foreach (var quote in offers.Reverse())
        {
            db.Quotes.Add(quote);
            db.SaveChanges();
        }
        var shortlist = new Quotes(db).Shortlist(new(1400));
        Assert.Equal(offers.Take(2).Select(q => new Offer(q.Carrier, 1321)).ToArray(), shortlist);
    }

    [Fact]
    public void IncluiALinhaDoLimite()
    {
        using var lab = new Lab();
        using var db = lab.Open();
        var store = new Quotes(db);
        store.Add(new Quote(new Offer("clube", 1400)));
        store.Add(new Quote(new Offer("loja", 1401)));
        db.SaveChanges();
        Assert.Equal(new Offer("clube", 1400), Assert.Single(store.Shortlist(new(1400))));
    }
}
```

```bash
# Máquina
docker compose exec dev dotnet test --project tests/Checks --filter-class QueryTests --output Detailed --minimum-expected-tests 5
```

`--output Detailed` mostra a saída capturada pelo xUnit. Agora acrescente uma entrada ao script. A classe de comparação continuará útil quando a estrutura mudar.

**Em `m`, substitua**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Por**

```bash
        [ "$#" -eq 1 ] || { echo 'Informe uma classe de teste' >&2; exit 2; }
        dev dotnet test --project tests/Checks --filter-class "$1" --minimum-expected-tests 1 ;;
    sql) fixed "$@"; dev dotnet test --project tests/Checks --filter-class QueryTests --output Detailed --minimum-expected-tests 5 ;;
    help|-h|--help)
        cat <<'HELP'
```

**Em `m`, substitua**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
HELP
        ;;
```

**Por**

```bash
  test [opções]       Executar a suíte em dev
  only Classe         Executar uma classe e exigir pelo menos um teste
  sql                 Inspecionar o SQL das consultas comparadas
HELP
        ;;
```

```bash
# Máquina
./m help
./m sql
./m test
```

Veja as formas que observamos com o provedor desta edição. Os nomes de parâmetros podem variar. A primeira corresponde tanto ao caminho direto quanto ao específico.

```sql
SELECT "q"."Carrier", "q"."Cents"
FROM "Quotes" AS "q"
WHERE "q"."Status" = 0 AND "q"."Cents" <= @MaxCents
ORDER BY "q"."Cents", "q"."Id"
LIMIT @p
```

Na implementação genérica, `All` chama `ToList` cedo demais para deixar o provedor ver as condições seguintes.

```sql
SELECT "q"."Id", "q"."Carrier", "q"."Cents", "q"."Status"
FROM "Quotes" AS "q"
```

Há um detalhe que preços diferentes nunca revelam. Imagine três ofertas a 1.321 e só duas vagas. Em `MesmoPrecoSegueAChave` ordenamos as três chaves antes de gravar. Guardamos primeiro a maior e, por último, a menor. Assim, obedecer à ordem de chegada favoreceria o fornecedor errado. Troque `ThenBy` por `ThenByDescending` em `Quotes.Shortlist` para descobrir quem perde a vaga. Restaure a ordem crescente antes de continuar.

O que aconteceria com o filtro `q.Status != Status.Declined`? A oferta aceita de 200 passaria na frente de uma pendente. As três consultas usam a mesma condição e poderiam errar juntas. Por isso conferimos os valores calculados antes de escrever o filtro.

Na comparação original, todos os caminhos devolvem 1.321 e 1.350. Todos fazem uma consulta de leitura. A primeira forma transfere duas linhas com duas colunas. A segunda traz seis linhas com quatro colunas e continua no processo da aplicação. Não medimos tempo nem memória. Podemos sustentar a diferença no volume de dados deste cenário. Os 45 casos passam, inclusive o que registra a limitação da alternativa genérica.

| Pergunta | Contexto direto | Genérico com All | Específico |
| --- | --- | --- | --- |
| Quem conhece o EF na consulta | Chamador | Repositório | Implementação |
| Onde compor o filtro | Consulta do chamador | Memória após a leitura | Consulta interna |
| Quem confirma a escrita | Chamador | Chamador | Chamador |
| Quanto preparar para testar o SQL | Contexto e banco | Os mesmos e a classe genérica | Os mesmos e a implementação concreta |

## Exercício · A armadilha da contagem

Alguém propõe aceitar qualquer implementação que faça só uma consulta. Qual versão passaria? Como verificar se um genérico diferente melhorou a situação?

**Resposta comentada.** As três passariam. Registre o SQL de `./m sql`. Em uma cópia de trabalho do capítulo, abra `Queries.cs` e substitua o método `All` de `Repository<T>` por `public List<T> Find(Expression<Func<T, bool>> rule) => db.Set<T>().AsNoTracking().Where(rule).ToList();`. Na cópia de `QueryTests.cs`, troque só `.All().Where(spec.Criteria.Compile())` por `.Find(spec.Criteria)`. Mantenha as expectativas e rode `./m sql` novamente.

A expressão agora chega ao banco. A comparação de preços passa, mas a de SQL falha para `generico` porque o teste descreve a versão antiga, sem `WHERE`. Examine o comando SQL no relatório da falha. A consulta ainda traz as quatro colunas e não inclui `ORDER BY` nem `LIMIT`. A ordenação, o corte e a escolha das colunas continuam em memória. Devolva os dois arquivos à versão inicial e confira os cinco casos com `./m sql`. A escolha exige decidir se a nova interface ainda simplifica o trabalho de quem a usa. Na próxima etapa vamos retirar o genérico desta aplicação e conservar o experimento.

**A seguir** · [A decisão que ficou pela metade](10%20-%20A%20decis%C3%A3o%20que%20ficou%20pela%20metade.md)
