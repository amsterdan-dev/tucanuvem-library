using Freight;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class StorageTests
{
    [Fact]
    public void OutraSessaoEncontraOMesmoPreco()
    {
        using var lab = new Lab();
        var quote = new Quote(new Offer("norte", 1321));
        using (var write = lab.Open())
        {
            write.Quotes.Add(quote);
            Assert.Equal(1, write.SaveChanges());
        }

        lab.Sql.Commands.Clear();
        using var read = lab.Open();
        var stored = read.Quotes.AsNoTracking().Single(q => q.Id == quote.Id);
        Assert.NotSame(quote, stored);
        Assert.Equal(("norte", 1321, Status.Pending), (stored.Carrier, stored.Cents, stored.Status));
        Assert.Contains("WHERE", Assert.Single(lab.Sql.Commands));
    }

    [Fact]
    public void AdicionarNaoBasta()
    {
        using var lab = new Lab();
        using (var write = lab.Open())
            write.Quotes.Add(new Quote(new Offer("sul", 1350)));
        using var read = lab.Open();
        Assert.Empty(read.Quotes.ToList());
    }
}
