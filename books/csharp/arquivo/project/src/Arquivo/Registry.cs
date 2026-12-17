using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public sealed class Member : IdentityUser;

public sealed class Paper
{
    public int Id { get; set; }
    public required string Org { get; set; }
    public required string Owner { get; set; }
    public required string Title { get; set; }
    public string? Guest { get; set; }
    public int Revision { get; set; }
}

public sealed class Registry(DbContextOptions<Registry> options) : IdentityDbContext<Member>(options)
{
    public DbSet<Paper> Papers => Set<Paper>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Paper>().Property(p => p.Revision).IsConcurrencyToken();
    }
}
