namespace Shop.Api.Notifications;

internal sealed class OrderNoticeWorker(IServiceScopeFactory scopes, TimeProvider clock, IConfiguration configuration, ILogger<OrderNoticeWorker> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Notifications:RunWorker", true)) return;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2), clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var dispatcher = scope.ServiceProvider.GetRequiredService<OrderNoticeDispatcher>();
                for (var i = 0; i < 16 && await dispatcher.DispatchOne(stoppingToken); i++) { }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogError(error, "Order receipt sweep failed; the worker will try again.");
            }
        }
    }
}
