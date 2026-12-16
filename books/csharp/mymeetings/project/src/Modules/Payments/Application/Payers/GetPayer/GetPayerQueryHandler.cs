using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Payments.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Application.Payers.GetPayer
{
    internal class GetPayerQueryHandler : IQueryHandler<GetPayerQuery, PayerDto>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetPayerQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<PayerDto> Handle(GetPayerQuery query, CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                               SELECT 
                                   payer.id as {nameof(PayerDto.Id)},
                                   payer.login as {nameof(PayerDto.Login)},
                                   payer.email as {nameof(PayerDto.Email)},
                                   payer.firstname as {nameof(PayerDto.FirstName)},
                                   payer.lastname as {nameof(PayerDto.LastName)},
                                   payer.name as {nameof(PayerDto.Name)}
                               FROM payments.payers AS payer
                               WHERE payer.id = @PayerId
                               """;

            return await connection.QuerySingleAsync<PayerDto>(sql, new
            {
                query.PayerId
            });
        }
    }
}