# 10. A decisão que ficou pela metade

Uma cotação aparece aceita, mas a mesa de expedição não recebeu o pedido. O atendente fez duas gravações. A primeira salvou o aceite. A segunda tentou registrar o envio e encontrou uma restrição. O que deveria ver o próximo atendente?

Queremos que aceite e registro de envio cheguem juntos ao banco. Uma recusa não cria envio. Duas tentativas de aceitar a mesma cotação devem deixar uma única solicitação. Chamaremos essa linha de `Dispatch`. Ela representa trabalho local pendente. Transportadora nenhuma foi contatada.

## Retire uma camada antes de criar outra

Mova a versão de `Repository<T>` para o projeto de testes. Retire primeiro do arquivo da biblioteca e acrescente logo em seguida ao arquivo da comparação.

**Em `src/Freight/Queries.cs`, substitua**

```csharp
    public Expression<Func<Quote, bool>> Criteria =>
        q => q.Status == Status.Pending && q.Cents <= MaxCents;
}

public sealed class Repository<T>(Ledger db) where T : class
{
    public void Add(T item) => db.Set<T>().Add(item);
    public List<T> All() => db.Set<T>().AsNoTracking().ToList();
}

```

**Por**

```csharp
    public Expression<Func<Quote, bool>> Criteria =>
        q => q.Status == Status.Pending && q.Cents <= MaxCents;
}

```

**Em `tests/Checks/QueryTests.cs`, substitua**

```csharp
using Microsoft.EntityFrameworkCore;
using Xunit;

public class QueryTests
```

**Por**

```csharp
using Microsoft.EntityFrameworkCore;
using Xunit;

// Alternativa preservada apenas para comparar o SQL.
public sealed class Repository<T>(Ledger db) where T : class
{
    public void Add(T item) => db.Set<T>().Add(item);
    public List<T> All() => db.Set<T>().AsNoTracking().ToList();
}

public class QueryTests
```

```bash
# Máquina
./m sql
```

A consulta `Shortlist` continua nomeando a seleção do depósito. Já `All` tirava do banco o trabalho que queríamos delegar a ele. Repare que os testes ainda permitem defender ou refutar essa escolha com dados. No código da aplicação a interface específica fica disponível para o relatório e a entrada de cotações. A decisão sobre uma cotação existente usará o contexto diretamente. Envolver uma consulta por chave e uma gravação em novas interfaces não ajudaria a demonstrar a transação.

## Unit of Work · Onde termina a operação

O [padrão Unit of Work](https://martinfowler.com/eaaCatalog/unitOfWork.html) agrupa as mudanças de uma operação para coordenar a escrita. O acompanhamento do contexto e `SaveChanges` já assumem esse papel no nosso caso. Compare com a [discussão da Microsoft sobre repositórios e EF Core](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/infrastructure-persistence-layer-implementation-entity-framework-core).

**Em `src/Freight/Ledger.cs`, substitua**

```csharp
{
    public DbSet<Quote> Quotes => Set<Quote>();
}
```

**Por**

```csharp
{
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Dispatch> Dispatches => Set<Dispatch>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Quote>().Property(q => q.Status).IsConcurrencyToken();
        model.Entity<Dispatch>().HasIndex(d => d.QuoteId).IsUnique();
        model.Entity<Dispatch>().HasOne<Quote>().WithMany().HasForeignKey(d => d.QuoteId);
    }
}
```

**Arquivo `src/Freight/Booking.cs`**

```csharp
using Microsoft.EntityFrameworkCore;

namespace Freight;

public sealed class Dispatch
{
    public int Id { get; private set; }
    public Guid QuoteId { get; init; }
}

public sealed class Booking(Ledger db)
{
    public Status Decide(Guid id, bool accept)
    {
        var quote = db.Quotes.SingleOrDefault(q => q.Id == id)
            ?? throw new KeyNotFoundException();
        var changed = accept ? quote.Accept() : quote.Decline();
        if (!changed) return quote.Status;

        using var transaction = db.Database.BeginTransaction();
        db.SaveChanges();
        if (accept)
        {
            db.Dispatches.Add(new Dispatch { QuoteId = id });
            db.SaveChanges();
        }
        transaction.Commit();
        return quote.Status;
    }
}
```

Leia `Decide` de cima para baixo. Se a cotação já foi aceita e pedimos outro aceite, a resposta vem do estado atual. Nada precisa ser gravado. Na primeira vez, o programa tem de confirmar dois fatos juntos. A cotação foi aceita e há um único pedido de envio para ela.

Por que há dois `SaveChanges` se queremos uma decisão só? Pense em dois atendentes que leram a mesma cotação pendente. Cada um quer aceitar e cadastrar um envio. Na primeira versão preparamos as duas mudanças no contexto e chamamos `SaveChanges` uma única vez. A gravação era atômica. Restava uma surpresa na ordem das instruções.

Nesta bancada, o SQLite recebeu primeiro o `INSERT` do envio. O segundo atendente esbarrou no índice único de `Dispatches.QuoteId` antes que o sistema verificasse se a cotação ainda estava pendente. O banco preservou o envio do vencedor, mas a exceção dizia que a chave estava repetida. Como distinguir uma decisão antiga de outro problema ao salvar?

Agora a primeira chamada tenta mudar a cotação enquanto ela ainda está pendente. Só depois de conseguir isso preparamos o envio. A transação permanece aberta até `Commit`. Se o envio falhar, saímos sem confirmar e o descarte da transação reverte a mudança anterior. Descartamos também esse contexto. Vamos consultar o resultado em um novo contexto sobre a mesma conexão SQLite.

A propriedade `Status` participa da condição da atualização. Quando dois contextos leram `Pending` e um já confirmou a mudança, a atualização da cópia antiga não encontra aquela linha pendente. O EF pode sinalizar [conflito de concorrência otimista](https://learn.microsoft.com/en-us/ef/core/saving/concurrency). A proteção cobre essa transição. Outras propriedades ou transições que voltassem ao mesmo valor exigiriam rever o marcador.

## Dois atendentes clicaram em aceitar

Em `DoisAceitesComALeituraAntiga`, guarde uma cópia no primeiro contexto. Outro contexto conclui o aceite. A consulta seguinte no primeiro ainda encontra a entidade que ele já acompanhava. A referência guardada em `old` permite ver que o estado dela continua pendente. Ao tentar gravar, o segundo aceite recebe a exceção de concorrência. A nova tentativa começa com um contexto limpo, encontra `Accepted` e conserva o envio original.

## Pare a operação no meio

O teste de repetição mostra quantos envios restam quando tudo dá certo. Agora imagine que a coleta seja recusada porque o banco não conseguiu registrar o envio. Joana deve encontrar uma cotação aceita sem coleta ou uma cotação que ainda pode aceitar? Desenhe o estado da cotação e a lista de envios antes da falha, logo depois e após tentar de novo.

Vamos instalar uma regra temporária no SQLite da prova. Toda tentativa de inserir um envio produzirá o erro “sem coleta”. O teste chama o mesmo `Booking.Decide` usado pelo balcão. Em seguida abre outro contexto para consultar o banco. O objeto que tentou aceitar ainda pode conter a mudança em memória. Consultá-lo esconderia justamente o que queremos medir. Depois de uma falha de gravação, descarte esse contexto. Abra outro também para repetir a operação. A reversão no banco não desfaz a mudança no objeto que ficou em memória.

**Arquivo `tests/Checks/TransactionTests.cs`**

```csharp
using Freight;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class TransactionTests
{
    private static Guid Seed(Lab lab)
    {
        using var db = lab.Open();
        var quote = new Quote(new Offer("norte", 1321));
        new Quotes(db).Add(quote);
        db.SaveChanges();
        return quote.Id;
    }

    [Fact]
    public void DoisAceitesComALeituraAntiga()
    {
        using var lab = new Lab();
        var id = Seed(lab);
        using (var stale = lab.Open())
        {
            var old = stale.Quotes.Single();
            Assert.Equal(Status.Pending, old.Status);
            using (var first = lab.Open())
                Assert.Equal(Status.Accepted, new Booking(first).Decide(id, true));
            Assert.Equal(Status.Pending, old.Status);
            lab.Sql.Commands.Clear();
            try
            {
                Assert.Throws<DbUpdateConcurrencyException>(() =>
                    new Booking(stale).Decide(id, true));
            }
            finally
            {
                foreach (var sql in lab.Sql.Commands)
                    TestContext.Current.TestOutputHelper?.WriteLine(sql);
            }
        }

        using (var retry = lab.Open())
            Assert.Equal(Status.Accepted, new Booking(retry).Decide(id, true));
        using var check = lab.Open();
        Assert.Equal(Status.Accepted, check.Quotes.Single().Status);
        Assert.Equal(id, Assert.Single(check.Dispatches.ToList()).QuoteId);
    }

    [Theory]
    [InlineData(true, Status.Accepted, 1)]
    [InlineData(false, Status.Declined, 0)]
    public void RepetirNaoDuplicaEnvio(bool accept, Status expected, int count)
    {
        using var lab = new Lab();
        var id = Seed(lab);
        for (int i = 0; i < 2; i++)
        {
            using var db = lab.Open();
            Assert.Equal(expected, new Booking(db).Decide(id, accept));
        }
        using var read = lab.Open();
        Assert.Equal(count, read.Dispatches.Count(d => d.QuoteId == id));
        Assert.Equal(expected, read.Quotes.Single().Status);
    }

    [Fact]
    public void DuasLeiturasNaoPermitemSobrescreverADecisao()
    {
        using var lab = new Lab();
        var id = Seed(lab);
        using var stale = lab.Open();
        var old = stale.Quotes.Single();
        using (var fresh = lab.Open()) new Booking(fresh).Decide(id, true);
        old.Decline();
        Assert.Throws<DbUpdateConcurrencyException>(() => stale.SaveChanges());
        using var read = lab.Open();
        Assert.Equal(Status.Accepted, read.Quotes.Single().Status);
    }

    [Fact]
    public void FalhaNoEnvioMantemCotacaoPendente()
    {
        using var lab = new Lab();
        var id = Seed(lab);
        using (var write = lab.Open())
        {
            write.Database.ExecuteSqlRaw("""
                CREATE TRIGGER interromper BEFORE INSERT ON Dispatches
                BEGIN SELECT RAISE(ABORT, 'sem coleta'); END;
                """);
            var error = Assert.Throws<DbUpdateException>(() =>
                new Booking(write).Decide(id, true));
            Assert.Contains("sem coleta", error.InnerException!.Message);
        }

        using (var check = lab.Open())
        {
            Assert.Equal(Status.Pending, check.Quotes.Single(q => q.Id == id).Status);
            Assert.Empty(check.Dispatches.ToList());
            check.Database.ExecuteSqlRaw("DROP TRIGGER interromper");
        }

        using (var retry = lab.Open())
            Assert.Equal(Status.Accepted, new Booking(retry).Decide(id, true));

        using var read = lab.Open();
        Assert.Equal(id, Assert.Single(read.Dispatches.ToList()).QuoteId);
        Assert.Equal(Status.Accepted, read.Quotes.Single(q => q.Id == id).Status);
    }

    [Theory]
    [InlineData(false, Status.Accepted)]
    [InlineData(true, Status.Pending)]
    public void DuasGravacoesComFalhaNoMeio(bool protect, Status expected)
    {
        using var lab = new Lab();
        var id = Seed(lab);
        using (var db = lab.Open())
        {
            using var tx = protect ? db.Database.BeginTransaction() : null;
            db.Quotes.Single().Accept();
            db.SaveChanges();
            db.Dispatches.Add(new Dispatch { QuoteId = id });
            db.Dispatches.Add(new Dispatch { QuoteId = id });
            var failure = Assert.Throws<DbUpdateException>(() => db.SaveChanges());
            Assert.Contains("UNIQUE", failure.InnerException!.Message);
            tx?.Rollback();
        }
        using var read = lab.Open();
        Assert.Equal(expected, read.Quotes.Single().Status);
        Assert.Empty(read.Dispatches.ToList());
    }
}
```

```bash
# Máquina
./m only TransactionTests
./m test
```

Os 52 exemplos passam. Reconstrua o último caso em câmera lenta. O primeiro `SaveChanges` aceita. Depois tentamos inserir dois envios da mesma cotação. O índice único rejeita a segunda gravação. Conferimos a causa do erro e lemos de outro contexto.

| Limite da transação | Situação lida | Envios |
| --- | --- | ---: |
| Cada gravação por conta própria | Aceita | 0 |
| Transação externa com reversão | Pendente | 0 |

A primeira linha é o defeito reproduzido. Na segunda, revertemos explicitamente a transação que envolve as duas chamadas. A [documentação sobre transações do EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions) explica a garantia de uma gravação e o controle manual quando há mais de uma. No serviço, escolhemos uma única transação com duas gravações no aceite para controlar também a ordem.

## Dois aceites com o desenho anterior

Repita o teste com o primeiro desenho, se quiser observar a diferença. Em uma cópia, retire o início e o `Commit` da transação e deixe apenas o `SaveChanges` que vem depois de adicionar o envio. Mova essa chamada para fora do `if`, logo antes do retorno, para que recusas também sejam gravadas. Procure o `INSERT` na saída do teste e a restrição de unicidade na exceção interna. Restaure o código antes de seguir. Essa ordem foi observada com o provedor deste projeto e pode mudar com o mapeamento.

## A demonstração também protege o programa?

O último exemplo monta a situação diretamente no banco. Ele continuaria passando mesmo que alguém retirasse a transação de `Booking.Decide`. Para saber se a prova protege o serviço, faça essa mudança em uma cópia. Retire somente `using var transaction = db.Database.BeginTransaction();` e `transaction.Commit();`. Conserve os dois `SaveChanges`. Rode `./m only TransactionTests` e restaure o arquivo.

**Conferência.** `FalhaNoEnvioMantemCotacaoPendente` encontra `Accepted` no lugar de `Pending`. A primeira gravação já confirmou o aceite. Com a versão original, a cotação continua pendente e a lista continua vazia. Depois de retirar o gatilho, uma nova tentativa confirma a mesma cotação e deixa exatamente um envio com o identificador dela. Essa última tentativa distingue recuperação de uma operação que simplesmente nunca consegue aceitar.

## Exercício · Uma leitura antiga

Retire temporariamente a configuração de concorrência e rode `./m only TransactionTests`. O índice único salvaria a decisão de Joana?

**Resposta comentada.** Observe duas falhas. Em `DoisAceitesComALeituraAntiga`, o segundo aceite tenta criar outra remessa. O índice único sobre `Dispatches.QuoteId` barra a duplicata e aparece `DbUpdateException` em vez da exceção de concorrência esperada. Já em `DuasLeiturasNaoPermitemSobrescreverADecisao`, a cópia antiga tenta recusar e não insere outra remessa. O índice não percebe essa alteração. Sem a condição sobre o estado original, a atualização pode sobrescrever o aceite. Restaure a configuração e confira os sete casos de `TransactionTests` com o mesmo comando. O experimento intercala duas leituras em ordem controlada. Uma prova de carga com escritores simultâneos seria outra investigação.

**A seguir** · [A transportadora que pesa em onças](11%20-%20A%20transportadora%20que%20pesa%20em%20on%C3%A7as.md)
