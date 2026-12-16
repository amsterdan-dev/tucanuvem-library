using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.BuildingBlocks.Application.Observability;
using CompanyName.MyMeetings.Modules.Administration.Application.Configuration.Commands;
using Dapper;
using MediatR;
using Newtonsoft.Json;

namespace CompanyName.MyMeetings.Modules.Administration.Infrastructure.Configuration.Processing.Inbox
{
    internal class ProcessInboxCommandHandler : ICommandHandler<ProcessInboxCommand>
    {
        private readonly IMediator _mediator;
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public ProcessInboxCommandHandler(IMediator mediator, ISqlConnectionFactory sqlConnectionFactory)
        {
            _mediator = mediator;
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task Handle(ProcessInboxCommand command, CancellationToken cancellationToken)
        {
            var connection = this._sqlConnectionFactory.GetOpenConnection();
            const string sql = $"""
                               SELECT 
                                   inboxmessage.id AS {nameof(InboxMessageDto.Id)},
                                   inboxmessage.type AS {nameof(InboxMessageDto.Type)},
                                   inboxmessage.data AS {nameof(InboxMessageDto.Data)},
                                   inboxmessage.traceparent AS {nameof(InboxMessageDto.TraceParent)},
                                   inboxmessage.tracestate AS {nameof(InboxMessageDto.TraceState)}
                               FROM administration.inboxmessages AS inboxmessage
                               WHERE inboxmessage.processeddate IS NULL
                               ORDER BY inboxmessage.occurredon
                               """;

            var messages = await connection.QueryAsync<InboxMessageDto>(sql);

            const string sqlUpdateProcessedDate = """
                                                  UPDATE administration.inboxmessages
                                                  SET processeddate = @Date
                                                  WHERE id = @Id
                                                  """;

            foreach (var message in messages)
            {
                using var activity = MeetingsTelemetry.StartMessage(
                    "Administration", "inbox", message.Type, message.TraceParent, message.TraceState);

                var messageAssembly = AppDomain.CurrentDomain.GetAssemblies()
                    .SingleOrDefault(assembly => message.Type.Contains(assembly.GetName().Name));

                Type type = messageAssembly.GetType(message.Type);
                var request = JsonConvert.DeserializeObject(message.Data, type);

                try
                {
                    await _mediator.Publish((INotification)request, cancellationToken);
                }
                catch (Exception e)
                {
                    Console.WriteLine(e);
                    throw;
                }

                await connection.ExecuteScalarAsync(sqlUpdateProcessedDate, new
                {
                    Date = DateTime.UtcNow,
                    message.Id
                });
            }
        }
    }
}