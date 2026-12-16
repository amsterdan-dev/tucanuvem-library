using System.Data;
using CompanyName.MyMeetings.BuildingBlocks.Application.Outbox;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Infrastructure.AggregateStore;

internal sealed class PostgresOutboxAccessor : IOutbox
{
    private readonly List<OutboxMessage> _messages = [];

    public void Add(OutboxMessage message) => _messages.Add(message);

    internal async Task Save(IDbTransaction transaction, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO payments.outboxmessages (id, occurredon, type, data)
            VALUES (@Id, @OccurredOn, @Type, @Data)
            """;
        foreach (var message in _messages)
        {
            await transaction.Connection.ExecuteAsync(new CommandDefinition(
                sql,
                new { message.Id, message.OccurredOn, message.Type, message.Data },
                transaction,
                cancellationToken: cancellationToken));
        }

        _messages.Clear();
    }
}
