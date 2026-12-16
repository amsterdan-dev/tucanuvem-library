namespace Shop.Api.Notifications;

internal sealed class OrderNotice
{
    public Guid OrderId { get; init; }
    public required string Recipient { get; init; }
    public DateTimeOffset AvailableAt { get; set; }
    public Guid? Lease { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public int Failures { get; set; }
}
