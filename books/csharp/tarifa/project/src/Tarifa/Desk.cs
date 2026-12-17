namespace Tarifa;

public sealed class Desk(TimeProvider clock)
{
    public Amount Now(DateTimeOffset entry) =>
        Meter.Between(entry, clock.GetUtcNow());
}
