using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Application.Payers.GetPayerEmail
{
    public static class PayerEmailProvider
    {
        public static async Task<string> GetPayerEmail(Guid payerId, ISqlConnectionFactory sqlConnectionFactory)
        {
            var connection = sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                                SELECT 
                                    payer.email
                                FROM payments.payers AS payer
                                WHERE payer.id = @PayerId
                                """;

            return await connection.QuerySingleAsync<string>(sql, new
            {
                payerId
            });
        }
    }
}