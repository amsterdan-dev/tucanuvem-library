using System.Transactions;
using Autofac;
using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Payments.Application.Configuration.Projections;
using CompanyName.MyMeetings.Modules.Payments.Infrastructure.Configuration;
using Dapper;
using Serilog;

namespace CompanyName.MyMeetings.Modules.Payments.Infrastructure.AggregateStore;

internal sealed class SubscriptionsManager(ILogger logger)
{
    private readonly CancellationTokenSource _stopping = new();
    private Task _worker;

    public void Start() => _worker = Task.Run(() => Run(_stopping.Token));

    public void Stop()
    {
        _stopping.Cancel();
        _worker.GetAwaiter().GetResult();
        _stopping.Dispose();
    }

    private async Task Run(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
        try
        {
            do
            {
                try
                {
                    await ProjectBatch(cancellationToken);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    logger.Error(ex, "Payments event projection failed and will retry");
                }
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private static async Task ProjectBatch(CancellationToken cancellationToken)
    {
        using var scope = PaymentsCompositionRoot.BeginLifetimeScope();
        using var transaction = new TransactionScope(
            TransactionScopeOption.RequiresNew,
            new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
            TransactionScopeAsyncFlowOption.Enabled);

        var connection = scope.Resolve<ISqlConnectionFactory>().GetOpenConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "SELECT pg_advisory_xact_lock(802502)", cancellationToken: cancellationToken));

        const string query = """
            SELECT position, type, data::text AS data
            FROM payments.messages
            WHERE position > COALESCE((SELECT position FROM payments.subscriptioncheckpoints WHERE code = '0'), 0)
            ORDER BY position
            LIMIT 100
            """;
        var events = (await connection.QueryAsync<StoredEvent>(
            new CommandDefinition(query, cancellationToken: cancellationToken))).AsList();
        if (events.Count > 0)
        {
            var projectors = scope.Resolve<IList<IProjector>>();
            foreach (var stored in events)
            {
                var domainEvent = stored.Deserialize();
                foreach (var projector in projectors)
                {
                    await projector.Project(domainEvent);
                }
            }

            const string checkpoint = """
                INSERT INTO payments.subscriptioncheckpoints (code, position) VALUES ('0', @Position)
                ON CONFLICT (code) DO UPDATE SET position = EXCLUDED.position
                """;
            await connection.ExecuteAsync(new CommandDefinition(
                checkpoint, new { events[^1].Position }, cancellationToken: cancellationToken));
        }

        transaction.Complete();
    }
}
