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
            ct.ThrowIfCancellationRequested();
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<OrderLifecycle>().Expire(order, ct);
            }
            catch (Exception error) when (!ct.IsCancellationRequested &&
                error.GetBaseException() is Npgsql.PostgresException { SqlState: var state } &&
                state.StartsWith("23", StringComparison.Ordinal))
            {
                log.LogWarning("Reservation {OrderId} failed a constraint ({SqlState}). Retry on the next sweep.",
                    order.OrderId, state);
            }
            catch (Shop.Api.Catalog.MissingReservedProduct) when (!ct.IsCancellationRequested)
            {
                log.LogWarning("Reservation {OrderId} could not return stock. Check the catalog.", order.OrderId);
            }
        }
    }
}
