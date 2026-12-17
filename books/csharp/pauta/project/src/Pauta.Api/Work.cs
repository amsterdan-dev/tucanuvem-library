using Microsoft.AspNetCore.RateLimiting;

static class Work
{
    public static void AddWork(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = 429;
            options.AddConcurrencyLimiter("relatorio", limit =>
            {
                limit.PermitLimit = 1;
                limit.QueueLimit = 0;
            });
        });
    }

    public static void MapWork(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment()) return;
        int active = 0;
        app.MapGet("/laboratorio/ocupado", () => Volatile.Read(ref active) != 0);
        app.MapGet("/laboratorio/relatorio", async Task<IResult> (int ms, CancellationToken ct) =>
        {
            if (ms is < 0 or > 10000) return Results.BadRequest();
            try
            {
                Interlocked.Increment(ref active);
                await Task.Delay(ms, ct);
                return TypedResults.Ok(new { pronto = true });
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                app.Logger.LogInformation("Cliente cancelou o relatório");
                throw;
            }
            finally
            {
                Interlocked.Decrement(ref active);
            }
        }).RequireRateLimiting("relatorio");
    }
}
