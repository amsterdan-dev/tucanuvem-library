using Microsoft.EntityFrameworkCore;

namespace Freight;

public sealed class Ledger(DbContextOptions<Ledger> options) : DbContext(options)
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
