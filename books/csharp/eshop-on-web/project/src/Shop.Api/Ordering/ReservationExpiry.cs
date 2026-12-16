using Shop.Application.Ordering;

namespace Shop.Api.Ordering;

internal sealed class ReservationExpiry(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ReservationExpiry> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await ReleaseExpired(stoppingToken); }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning(error, "Failed to release expired reservations. The next sweep will retry.");
            }
        }
    }

    internal async Task ReleaseExpired(CancellationToken ct)
    {
        IReadOnlyList<OrderKey> expired;
        await using (var scope = scopes.CreateAsyncScope())
            expired = await scope.ServiceProvider.GetRequiredService<OrderLifecycle>().FindExpired(ct);

        foreach (var order in expired)
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<OrderLifecycle>().Expire(order, ct);
        }
    }
}
