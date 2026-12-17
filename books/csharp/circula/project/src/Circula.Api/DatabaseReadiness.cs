using Circula.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Circula.Api;

public sealed class DatabaseReadiness(CirculaDb db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken)
    {
        await db.Books.AnyAsync(cancellationToken);
        await db.Loans.AnyAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
