using Microsoft.EntityFrameworkCore;
using Shop.Api.Persistence;
using Shop.Api.Telemetry;

namespace Shop.Api.Notifications;

internal sealed class OrderNoticeDispatcher(ShopDb db, IShopMailer mail, TimeProvider clock, ILogger<OrderNoticeDispatcher> log)
{
    public async Task<bool> DispatchOne(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var lease = Guid.NewGuid();
        var notice = await Claim(now, lease, ct);
        if (notice is null) return false;

        var leased = db.OrderNotices.Where(x => x.OrderId == notice.OrderId && x.Lease == lease);
        try
        {
            await mail.Send(notice.Recipient, "Pagamento confirmado — eShop",
                $"/pedidos/{notice.OrderId}", $"order-paid-{notice.OrderId:N}", ct);
        }
        catch (Exception error) when (error is System.Net.Mail.SmtpException or OperationCanceledException
            && !ct.IsCancellationRequested)
        {
            var delay = TimeSpan.FromSeconds(5 * Math.Pow(2, Math.Min(notice.Failures, 7)));
            var rescheduled = await leased.ExecuteUpdateAsync(set => set
                .SetProperty(x => x.Failures, x => x.Failures + 1)
                .SetProperty(x => x.AvailableAt, clock.GetUtcNow() + delay)
                .SetProperty(x => x.Lease, (Guid?)null)
                .SetProperty(x => x.LeaseUntil, (DateTimeOffset?)null), ct);
            if (rescheduled == 0)
            {
                ShopTelemetry.Notices.Add(1, new KeyValuePair<string, object?>("outcome", "lease_lost"));
                log.LogWarning(new EventId(4101, "lease_lost"),
                    "Lease lost after SMTP failure for order receipt {OrderId}.", notice.OrderId);
                return true;
            }
            ShopTelemetry.Notices.Add(1, new KeyValuePair<string, object?>("outcome", "retry"));
            log.LogWarning("Order receipt {OrderId} will retry after {Delay}; SMTP failure {ErrorType}.",
                notice.OrderId, delay, error.GetType().Name);
            return true;
        }

        var saved = await leased.ExecuteUpdateAsync(set => set
            .SetProperty(x => x.SentAt, clock.GetUtcNow())
            .SetProperty(x => x.Lease, (Guid?)null)
            .SetProperty(x => x.LeaseUntil, (DateTimeOffset?)null), ct);
        ShopTelemetry.Notices.Add(1, new KeyValuePair<string, object?>("outcome", saved == 1 ? "sent" : "lease_lost"));
        if (saved != 1) log.LogWarning("Lease expired after SMTP accepted order receipt {OrderId}.", notice.OrderId);
        return true;
    }

    // Lock only while claiming. SMTP runs outside this database transaction.
    private async Task<OrderNotice?> Claim(DateTimeOffset now, Guid lease, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var rows = await db.OrderNotices.FromSqlInterpolated($"""
            SELECT * FROM order_notices
            WHERE "SentAt" IS NULL AND "AvailableAt" <= {now}
              AND ("LeaseUntil" IS NULL OR "LeaseUntil" <= {now})
            ORDER BY "AvailableAt", "OrderId"
            LIMIT 1 FOR UPDATE SKIP LOCKED
            """).ToListAsync(ct);
        var notice = rows.SingleOrDefault();
        if (notice is null) return null;

        notice.Lease = lease;
        notice.LeaseUntil = now.AddMinutes(2);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        db.Entry(notice).State = EntityState.Detached;
        return notice;
    }
}
