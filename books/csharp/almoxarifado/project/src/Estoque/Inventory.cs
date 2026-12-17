using Microsoft.EntityFrameworkCore;

sealed class Part
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public int Balance { get; set; }
    public Shelf Shelf { get; set; } = new("PENDENTE");
    public uint Version { get; set; }
    public List<Withdrawal> Withdrawals { get; } = [];
}

sealed class Withdrawal
{
    public int Id { get; set; }
    public int PartId { get; set; }
    public int Quantity { get; set; }
    public Guid Operation { get; set; }
}

sealed class Inventory(DbContextOptions<Inventory> options) : DbContext(options)
{
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Withdrawal> Withdrawals => Set<Withdrawal>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var part = model.Entity<Part>();
        part.ToTable("parts", t => t.HasCheckConstraint("ck_balance", "balance >= 0"));
        part.HasKey(p => p.Id);
        part.Property(p => p.Id).HasColumnName("id");
        part.Property(p => p.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
        part.HasIndex(p => p.Code).IsUnique().HasDatabaseName("ux_parts_code");
        part.Property(p => p.Balance).HasColumnName("balance");

        part.Property(p => p.Shelf).HasColumnName("shelf").HasMaxLength(24)
            .HasConversion(s => s.Label, v => new Shelf(v))
            .IsRequired().HasDefaultValue(new Shelf("PENDENTE"));
        part.Property(p => p.Version).IsRowVersion();

        var movement = model.Entity<Withdrawal>();
        movement.ToTable("withdrawals", t => t.HasCheckConstraint("ck_quantity", "quantity > 0"));
        movement.Property(w => w.Id).HasColumnName("id");
        movement.Property(w => w.PartId).HasColumnName("part_id");
        movement.Property(w => w.Quantity).HasColumnName("quantity");
        movement.Property(w => w.Operation).HasColumnName("operation");
        movement.HasIndex(w => w.Operation).IsUnique().HasDatabaseName("ux_operation");
        movement.HasIndex(w => new { w.PartId, w.Id }).HasDatabaseName("ix_part_history");
        movement.HasOne<Part>().WithMany(p => p.Withdrawals)
            .HasForeignKey(w => w.PartId).OnDelete(DeleteBehavior.Restrict);
    }
}
