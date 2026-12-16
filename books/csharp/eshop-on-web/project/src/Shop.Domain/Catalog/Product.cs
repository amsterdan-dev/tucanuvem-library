namespace Shop.Domain.Catalog;

public sealed class Product
{
    public int Id { get; init; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required string Category { get; set; }
    public required string Brand { get; set; }
    public required string Image { get; set; }
    public decimal Price { get; set; }
    public int Available { get; set; }
    public bool Active { get; set; } = true;
    public Guid Revision { get; set; } = Guid.NewGuid();
}
