using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.BuildingBlocks.Infrastructure;
using CompanyName.MyMeetings.BuildingBlocks.Infrastructure.DomainEventsDispatching;
using CompanyName.MyMeetings.Modules.Payments.Infrastructure.AggregateStore;
using Dapper;
using Npgsql;

namespace CompanyName.MyMeetings.Modules.Payments.Infrastructure.Configuration.Processing;

internal sealed class PaymentsUnitOfWork(
    PostgresOutboxAccessor outbox,
    PostgresAggregateStore aggregateStore,
    IDomainEventsDispatcher domainEventsDispatcher,
    ISqlConnectionFactory connections) : IUnitOfWork
{
    public async Task<int> CommitAsync(
        CancellationToken cancellationToken = default,
        Guid? internalCommandId = null)
    {
        await domainEventsDispatcher.DispatchEventsAsync();

        await using var connection = new NpgsqlConnection(connections.GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await aggregateStore.Save(transaction, cancellationToken);
        await outbox.Save(transaction, cancellationToken);

        if (internalCommandId.HasValue)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "UPDATE payments.internalcommands SET processeddate = @Date WHERE id = @Id",
                new { Date = DateTime.UtcNow, Id = internalCommandId.Value },
                transaction,
                cancellationToken: cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);
        return 0;
    }
}
