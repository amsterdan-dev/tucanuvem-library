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
