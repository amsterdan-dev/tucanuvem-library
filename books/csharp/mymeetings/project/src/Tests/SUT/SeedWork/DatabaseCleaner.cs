using System.Data;
using Dapper;

namespace CompanyName.MyMeetings.SUT.SeedWork
{
    internal static class DatabaseCleaner
    {
        internal static async Task ClearAllData(IDbConnection connection)
        {
            await ClearAdministration(connection);

            await ClearApp(connection);

            await ClearMeetings(connection);

            await ClearPayments(connection);

            await ClearUsers(connection);

            await ClearRegistration(connection);
        }

        private static async Task ClearUsers(IDbConnection connection)
        {
            var clearUsersSql =
                "DELETE FROM users.inboxmessages; " +
                "DELETE FROM users.internalcommands; " +
                "DELETE FROM users.outboxmessages; " +
                "DELETE FROM users.permissions; " +
                "DELETE FROM users.rolestopermissions; " +
                "DELETE FROM users.userroles; " +
                "DELETE FROM users.users; ";

            await connection.ExecuteScalarAsync(clearUsersSql);
        }

        private static async Task ClearPayments(IDbConnection connection)
        {
            var clearPaymentsSql =
                "DELETE FROM payments.inboxmessages; " +
                "DELETE FROM payments.internalcommands; " +
                "DELETE FROM payments.meetingfees; " +
                "DELETE FROM payments.messages; " +
                "DELETE FROM payments.outboxmessages; " +
                "DELETE FROM payments.payers; " +
                "DELETE FROM payments.pricelistitems; " +
                "DELETE FROM payments.subscriptioncheckpoints; " +
                "DELETE FROM payments.subscriptiondetails; " +
                "DELETE FROM payments.subscriptionpayments; ";

            await connection.ExecuteScalarAsync(clearPaymentsSql);
        }

        private static async Task ClearMeetings(IDbConnection connection)
        {
            var clearMeetingsSql =
                "DELETE FROM meetings.countries; " +
                "DELETE FROM meetings.inboxmessages; " +
                "DELETE FROM meetings.internalcommands; " +
                "DELETE FROM meetings.meetingattendees; " +
                "DELETE FROM meetings.meetingcommentingconfigurations; " +
                "DELETE FROM meetings.meetingmembercommentlikes; " +
                "DELETE FROM meetings.meetingcomments; " +
                "DELETE FROM meetings.meetinggroupmembers; " +
                "DELETE FROM meetings.meetinggroupproposals; " +
                "DELETE FROM meetings.meetinggroups; " +
                "DELETE FROM meetings.meetingnotattendees; " +
                "DELETE FROM meetings.meetings; " +
                "DELETE FROM meetings.meetingwaitlistmembers; " +
                "DELETE FROM meetings.members; " +
                "DELETE FROM meetings.membersubscriptions; " +
                "DELETE FROM meetings.outboxmessages; ";

            await connection.ExecuteScalarAsync(clearMeetingsSql);
        }

        private static async Task ClearApp(IDbConnection connection)
        {
            var clearAppSql =
                "DELETE FROM app.emails; ";
            await connection.ExecuteScalarAsync(clearAppSql);
        }

        private static async Task ClearAdministration(IDbConnection connection)
        {
            var clearAdministrationSql =
                "DELETE FROM administration.inboxmessages; " +
                "DELETE FROM administration.internalcommands; " +
                "DELETE FROM administration.meetinggroupproposals; " +
                "DELETE FROM administration.members; " +
                "DELETE FROM administration.outboxmessages; ";

            await connection.ExecuteScalarAsync(clearAdministrationSql);
        }

        private static async Task ClearRegistration(IDbConnection connection)
        {
            const string sql = "DELETE FROM registrations.inboxmessages; " +
                               "DELETE FROM registrations.internalcommands; " +
                               "DELETE FROM registrations.outboxmessages; " +
                               "DELETE FROM registrations.userregistrations; ";

            await connection.ExecuteScalarAsync(sql);
        }
    }
}