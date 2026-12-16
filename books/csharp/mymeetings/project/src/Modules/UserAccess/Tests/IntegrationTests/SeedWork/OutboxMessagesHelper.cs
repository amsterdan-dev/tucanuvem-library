using System.Data;
using System.Reflection;
using CompanyName.MyMeetings.Modules.UserAccess.Application.Users.AddAdminUser;
using CompanyName.MyMeetings.Modules.UserAccess.Infrastructure.Configuration.Processing.Outbox;
using Dapper;
using MediatR;
using Newtonsoft.Json;

namespace CompanyNames.MyMeetings.Modules.UserAccess.IntegrationTests.SeedWork
{
    public class OutboxMessagesHelper
    {
        public static async Task<List<OutboxMessageDto>> GetOutboxMessages(IDbConnection connection)
        {
            const string sql = $"""
                               SELECT 
                                   outboxmessage.id as {nameof(OutboxMessageDto.Id)},
                                   outboxmessage.type as {nameof(OutboxMessageDto.Type)},
                                   outboxmessage.data as {nameof(OutboxMessageDto.Data)}
                               FROM users.outboxmessages AS outboxmessage
                               ORDER BY outboxmessage.occurredon
                               """;

            var messages = await connection.QueryAsync<OutboxMessageDto>(sql);
            return messages.AsList();
        }

        public static T Deserialize<T>(OutboxMessageDto message)
            where T : class, INotification
        {
            Type type = Assembly.GetAssembly(typeof(AddAdminUserCommand)).GetType(typeof(T).FullName);
            return JsonConvert.DeserializeObject(message.Data, type) as T;
        }
    }
}