namespace Tarifa;

public readonly record struct Amount(int Cents)
{
    private const int DoubleVoucherAt = 1600;

    public Amount WithVoucher()
    {
        var discount = Cents >= DoubleVoucherAt ? 400 : 200;
        return new(Math.Max(0, Cents - discount));
    }

    public decimal InReais => Cents / 100m;
}

public static class Meter
{
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan FirstBand = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(20);
    private const int FirstRate = 600;
    private const int ExtraRate = 250;
    private const int DailyCap = 1600;

    public static Amount Between(DateTimeOffset entry, DateTimeOffset exit)
    {
        var elapsed = exit - entry;
        ArgumentOutOfRangeException.ThrowIfLessThan(elapsed, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(elapsed, TimeSpan.FromDays(31));
        if (elapsed <= Grace) return new(0);
        var segments = SplitDays(entry.ToUniversalTime() + Grace, exit);
        return new(segments.Sum(DayPrice));
    }

    private static IEnumerable<TimeSpan> SplitDays(DateTimeOffset cursor, DateTimeOffset exit)
    {
        var offset = TimeSpan.FromHours(-3);
        while (cursor < exit)
        {
            var clock = (cursor.UtcDateTime.TimeOfDay + offset + TimeSpan.FromDays(1))
                .Ticks % TimeSpan.TicksPerDay;
            var untilMidnight = TimeSpan.FromTicks(TimeSpan.TicksPerDay - clock);
            var left = exit - cursor;
            var part = left < untilMidnight ? left : untilMidnight;
            yield return part;
            cursor += part;
        }
    }

    public static Amount Quote(TimeSpan stay) => new(Price(stay));

    public static int Price(TimeSpan stay)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stay, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stay, TimeSpan.FromDays(1));
        return DayPrice(stay - Grace);
    }

    private static int DayPrice(TimeSpan paid)
    {
        if (paid <= TimeSpan.Zero) return 0;
        if (paid <= FirstBand) return FirstRate;
        var price = checked(FirstRate + StartedBlocks(paid - FirstBand) * ExtraRate);
        return Math.Min(DailyCap, price);
    }

    private static int StartedBlocks(TimeSpan excess) =>
        checked((int)(1 + (excess.Ticks - 1) / Step.Ticks));
}
