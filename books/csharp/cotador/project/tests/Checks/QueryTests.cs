using Freight;
using Microsoft.EntityFrameworkCore;
using Xunit;

// Alternativa preservada apenas para comparar o SQL.
public sealed class Repository<T>(Ledger db) where T : class
{
    public void Add(T item) => db.Set<T>().Add(item);
    public List<T> All() => db.Set<T>().AsNoTracking().ToList();
}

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
