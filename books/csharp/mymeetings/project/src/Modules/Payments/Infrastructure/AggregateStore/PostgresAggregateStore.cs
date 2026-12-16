using System.Data;
using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.BuildingBlocks.Domain;
using CompanyName.MyMeetings.BuildingBlocks.Infrastructure.Serialization;
using CompanyName.MyMeetings.Modules.Payments.Domain.SeedWork;
using Dapper;
using Newtonsoft.Json;

namespace CompanyName.MyMeetings.Modules.Payments.Infrastructure.AggregateStore;

internal sealed class PostgresAggregateStore(ISqlConnectionFactory connections) : IAggregateStore
{
    private readonly List<IDomainEvent> _changes = [];
    private readonly List<PendingStream> _streams = [];

    public async Task<T> Load<T>(AggregateId<T> aggregateId)
        where T : AggregateRoot
    {
        const string sql = "SELECT type, data::text AS data FROM payments.messages WHERE streamid = @StreamId ORDER BY streamversion";
        using var connection = connections.CreateNewConnection();
        var history = (await connection.QueryAsync<StoredEvent>(sql, new { StreamId = StreamId<T>(aggregateId.Value) }))
            .Select(item => item.Deserialize())
            .ToList();
        if (history.Count == 0)
        {
            return null;
        }

        var aggregate = (T)Activator.CreateInstance(typeof(T), true);
        aggregate.Load(history);
        return aggregate;
    }

    public List<IDomainEvent> GetChanges() => _changes;

    public void AppendChanges<T>(T aggregate)
        where T : AggregateRoot
    {
        var events = aggregate.GetDomainEvents().ToArray();
        if (events.Length > 0)
        {
            _streams.Add(new PendingStream(StreamId<T>(aggregate.Id), aggregate.Version, events));
            _changes.AddRange(events);
        }
    }

    public void ClearChanges() => _changes.Clear();

    internal async Task Save(IDbTransaction transaction, CancellationToken cancellationToken)
    {
        if (_streams.Count == 0)
        {
            return;
        }

        const string append = """
            INSERT INTO payments.messages (streamid, streamversion, id, type, data)
            VALUES (@StreamId, @Version, @Id, @Type, CAST(@Data AS jsonb))
            """;
        var connection = transaction.Connection;

        // Readers advance by global position. Allocate positions in transaction commit order.
        await connection.ExecuteAsync(new CommandDefinition(
            "SELECT pg_advisory_xact_lock(802501)", transaction: transaction, cancellationToken: cancellationToken));
        foreach (var stream in _streams)
        {
            var version = stream.Version;
            foreach (var @event in stream.Events)
            {
                var type = DomainEventTypeMappings.Dictionary.Single(pair => pair.Value == @event.GetType()).Key;
                var data = JsonConvert.SerializeObject(@event, new JsonSerializerSettings
                {
                    ContractResolver = new AllPropertiesContractResolver()
                });
                await connection.ExecuteAsync(new CommandDefinition(
                    append,
                    new { StreamId = stream.Id, Version = ++version, @event.Id, Type = type, Data = data },
                    transaction,
                    cancellationToken: cancellationToken));
            }
        }

        _streams.Clear();
    }

    private static string StreamId<T>(Guid id) => $"{typeof(T).Name}-{id:N}";

    private sealed record PendingStream(string Id, int Version, IDomainEvent[] Events);
}
