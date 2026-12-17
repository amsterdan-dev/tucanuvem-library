using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

public sealed class Prontidao(NpgsqlDataSource fonte, IHostApplicationLifetime vida, Edicao edicao) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext contexto,
        CancellationToken ct = default)
    {
        if (vida.ApplicationStopping.IsCancellationRequested) return HealthCheckResult.Unhealthy();
        await using var cmd = fonte.CreateCommand(
            $"SELECT {edicao.Colunas} FROM produto WHERE loja=1 AND codigo=1");
        return await cmd.ExecuteScalarAsync(ct) is int
            ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }
}
