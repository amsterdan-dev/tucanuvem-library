using System.Data;
using CompanyName.MyMeetings.BuildingBlocks.Application.Observability;
using CompanyName.MyMeetings.BuildingBlocks.Infrastructure.Serialization;
using Dapper;
using Newtonsoft.Json;

namespace CompanyName.MyMeetings.BuildingBlocks.Infrastructure.EventBus;

public static class InboxWriter
{
    public static async Task ReceiveAsync(IDbConnection connection, string schema, IntegrationEvent message)
    {
        // Only these two tables have trace columns. Never take an identifier from a message.
        var traced = schema switch
        {
            "meetings" or "administration" => true,
            "payments" or "registrations" or "users" => false,
            _ => throw new ArgumentOutOfRangeException(nameof(schema))
        };
        var columns = traced ? ", traceparent, tracestate" : string.Empty;
        var values = traced ? ", @TraceParent, @TraceState" : string.Empty;
        var receipt = new
        {
            message.Id,
            message.OccurredOn,
            Type = message.GetType().FullName,
            Data = JsonConvert.SerializeObject(message, new JsonSerializerSettings
            {
                ContractResolver = new AllPropertiesContractResolver()
            }),
            TraceParent = MeetingsTelemetry.CurrentTraceParent,
            TraceState = MeetingsTelemetry.CurrentTraceState
        };

        var inserted = await connection.ExecuteAsync(
            $"INSERT INTO {schema}.inboxmessages (id, occurredon, type, data{columns}) " +
            $"VALUES (@Id, @OccurredOn, @Type, @Data{values}) ON CONFLICT (id) DO NOTHING",
            receipt);
        if (inserted == 1)
        {
            return;
        }

        // A separate read sees a concurrent winner after the insert waited for its commit.
        // The original processed date and trace belong to the first delivery.
        var same = await connection.ExecuteScalarAsync<bool>(
            $"SELECT EXISTS (SELECT 1 FROM {schema}.inboxmessages " +
            "WHERE id = @Id AND type = @Type AND data::jsonb = CAST(@Data AS jsonb))",
            receipt);
        if (!same)
        {
            throw new InvalidOperationException($"Conflicting receipt {message.Id} in {schema}.");
        }
    }
}
