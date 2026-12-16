using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Shop.Api.Persistence;

internal sealed class DatabaseHealth(ShopDb db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        if (!await db.Database.CanConnectAsync(ct)) return HealthCheckResult.Unhealthy("PostgreSQL unavailable.");
        return (await db.Database.GetPendingMigrationsAsync(ct)).Any()
            ? HealthCheckResult.Unhealthy("Apply database migrations.") : HealthCheckResult.Healthy();
    }
}
