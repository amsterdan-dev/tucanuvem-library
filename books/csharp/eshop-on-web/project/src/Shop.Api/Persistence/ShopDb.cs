using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Notifications;
using Shop.Domain.Catalog;
using Shop.Domain.Ordering;

namespace Shop.Api.Persistence;

public sealed class ShopDb(DbContextOptions<ShopDb> options)
    : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<Order> Orders => Set<Order>();

    internal DbSet<OrderNotice> OrderNotices => Set<OrderNotice>();

    protected override void OnModelCreating(ModelBuilder models)
    {
        base.OnModelCreating(models);
        var product = models.Entity<Product>().ToTable("products", table =>
        {
            table.HasCheckConstraint("product_available", "\"Available\" >= 0");
            table.HasCheckConstraint("product_price", "\"Price\" >= 0");
        });
        product.Property(x => x.Price).HasPrecision(12, 2);
        product.Property(x => x.Revision).IsConcurrencyToken();
        product.Property(x => x.Name).HasMaxLength(120);
        product.Property(x => x.Description).HasMaxLength(1500);
        product.Property(x => x.Category).HasMaxLength(80);
        product.Property(x => x.Brand).HasMaxLength(80);
        product.Property(x => x.Image).HasMaxLength(250);

        var cart = models.Entity<Cart>().ToTable("carts");
        cart.HasIndex(x => x.OwnerKey).IsUnique();
        cart.Property(x => x.OwnerKey).HasMaxLength(70);
        cart.OwnsMany(x => x.Items, items =>
        {
            items.ToTable("cart_lines", table =>
                table.HasCheckConstraint("cart_quantity", "\"Quantity\" BETWEEN 1 AND 20"));
            items.WithOwner().HasForeignKey("CartId");
            items.HasKey("CartId", nameof(CartLine.ProductId));
            items.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        var notice = models.Entity<OrderNotice>().ToTable("order_notices");
        notice.HasKey(x => x.OrderId);
        notice.HasOne<Order>().WithOne().HasForeignKey<OrderNotice>(x => x.OrderId);
        notice.HasIndex(x => new { x.AvailableAt, x.OrderId }).HasFilter("\"SentAt\" IS NULL");
        notice.Property(x => x.Recipient).HasMaxLength(254);

        var order = models.Entity<Order>().ToTable("orders");
        order.HasIndex(x => new { x.BuyerId, x.RequestId }).IsUnique();
        order.HasIndex(x => new { x.BuyerId, x.PlacedAt });
        order.Property(x => x.Status).HasConversion<string>().IsConcurrencyToken();
        order.Property(x => x.Currency).HasMaxLength(3);
        order.Property(x => x.Recipient).HasMaxLength(120);
        order.Property(x => x.Street).HasMaxLength(220);
        order.Property(x => x.City).HasMaxLength(100);
        order.Property(x => x.PostalCode).HasMaxLength(24);
        order.Ignore(x => x.Total);
        order.OwnsMany(x => x.Items, items =>
        {
            items.ToTable("order_lines");
            items.WithOwner().HasForeignKey("OrderId");
            items.HasKey("OrderId", nameof(OrderLine.ProductId));
            items.Property(x => x.UnitPrice).HasPrecision(12, 2);
            items.Property(x => x.Name).HasMaxLength(120);
        });
    }
}
