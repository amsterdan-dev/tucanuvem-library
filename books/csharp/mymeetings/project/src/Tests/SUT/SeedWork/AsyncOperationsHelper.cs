using System.Diagnostics;
using Dapper;
using Npgsql;

namespace CompanyName.MyMeetings.SUT.SeedWork
{
    internal static class AsyncOperationsHelper
    {
        public static async Task WaitForProcessing(string connectionString, int timeoutInSeconds = 20)
        {
            await using var sqlConnection = new NpgsqlConnection(connectionString);

            var start = Stopwatch.StartNew();
            while (start.Elapsed.Seconds < timeoutInSeconds)
            {
                var internalCommandsCountUsers = await sqlConnection.ExecuteScalarAsync<int>(
                    """
                    SELECT COUNT(*) 
                    FROM users.internalcommands AS internalcommand
                    WHERE internalcommand.processeddate IS NULL
                    """);

                var inboxCountUsers = await sqlConnection.ExecuteScalarAsync<int>(
                    """
                    SELECT COUNT(*) 
                    FROM users.inboxmessages AS inboxmessage
                    WHERE inboxmessage.processeddate IS NULL
                    """);

                var outboxCountUsers = await sqlConnection.ExecuteScalarAsync<int>(
                    """
                    SELECT COUNT(*) 
                    FROM users.outboxmessages AS outboxmessage
                    WHERE outboxmessage.processeddate IS NULL
                    """);

                var internalCommandsCountMeetings = await sqlConnection.ExecuteScalarAsync<int>(
                    """
                    SELECT COUNT(*) 
                    FROM meetings.internalcommands AS internalcommand
                    WHERE internalcommand.processeddate IS NULL
                    """);

                var inboxCountMeetings = await sqlConnection.ExecuteScalarAsync<int>(
                    """
                    SELECT COUNT(*) 
                    FROM meetings.inboxmessages AS inboxmessage
                    WHERE inboxmessage.processeddate IS NULL
                    """);

                var outboxCountMeetings = await sqlConnection.ExecuteScalarAsync<int>(
                    """
                    SELECT COUNT(*) 
                    FROM meetings.outboxmessages AS outboxmessage
                    WHERE outboxmessage.processeddate IS NULL
                    """);

                var internalCommandsCountAdministration = await sqlConnection.ExecuteScalarAsync<int>(
                    """
                    SELECT COUNT(*) 
                    FROM administration.internalcommands AS internalcommand
                    WHERE internalcommand.processeddate IS NULL
                    """);

                var inboxCountMeetingsAdministration = await sqlConnection.ExecuteScalarAsync<int>(
                    """
                    SELECT COUNT(*) 
                    FROM administration.inboxmessages AS inboxmessage
                    WHERE inboxmessage.processeddate IS NULL
                    """);

                var outboxCountMeetingsAdministration = await sqlConnection.ExecuteScalarAsync<int>(
                    """
                    SELECT COUNT(*) 
                    FROM administration.outboxmessages AS outboxmessage
                    WHERE outboxmessage.processeddate IS NULL
                    """);

                if (internalCommandsCountUsers == 0 &&
                    inboxCountUsers == 0 &&
                    outboxCountUsers == 0 &&
                    internalCommandsCountMeetings == 0 &&
                    inboxCountMeetings == 0 &&
                    outboxCountMeetings == 0 &&
                    internalCommandsCountAdministration == 0 &&
                    inboxCountMeetingsAdministration == 0 &&
                    outboxCountMeetingsAdministration == 0)
                {
                    return;
                }

                Thread.Sleep(100);
            }

            throw new Exception("Timeout for processing elapsed.");
        }
    }
}