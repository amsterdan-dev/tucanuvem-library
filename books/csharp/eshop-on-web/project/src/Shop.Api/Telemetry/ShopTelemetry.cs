using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Shop.Api.Telemetry;

internal static class ShopTelemetry
{
    internal const string SourceName = "Shop.Ordering";
    internal const string MeterName = "Shop";
    internal static readonly ActivitySource Activities = new(SourceName);
    private static readonly Meter Meter = new(MeterName);
    internal static readonly Counter<long> Checkouts = Meter.CreateCounter<long>("shop.checkout.requests");
    internal static readonly Histogram<double> CheckoutDuration = Meter.CreateHistogram<double>("shop.checkout.duration", "s");
    internal static readonly Counter<long> Notices = Meter.CreateCounter<long>("shop.notice.deliveries");
}
