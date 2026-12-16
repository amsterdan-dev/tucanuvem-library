using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Payments.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Application.Subscriptions.GetSubscriptionDetails
{
    internal class GetSubscriptionDetailsQueryHandler : IQueryHandler<GetSubscriptionDetailsQuery, SubscriptionDetailsDto>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetSubscriptionDetailsQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<SubscriptionDetailsDto> Handle(GetSubscriptionDetailsQuery query, CancellationToken cancellationToken)
        {
            const string sql = $"""
                               SELECT 
                                   subscriptiondetails.id AS {nameof(SubscriptionDetailsDto.SubscriptionId)},
                                   subscriptiondetails.period AS {nameof(SubscriptionDetailsDto.Period)},
                                   subscriptiondetails.status AS {nameof(SubscriptionDetailsDto.Status)},
                                   subscriptiondetails.expirationdate AS {nameof(SubscriptionDetailsDto.ExpirationDate)}
                               FROM payments.subscriptiondetails AS subscriptiondetails
                               WHERE subscriptiondetails.id = @SubscriptionId
                               """;

            var connection = _sqlConnectionFactory.GetOpenConnection();

            return await connection.QuerySingleOrDefaultAsync<SubscriptionDetailsDto>(
                sql,
                new
                {
                    query.SubscriptionId
                });
        }
    }
}