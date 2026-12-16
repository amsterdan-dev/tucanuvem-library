using CompanyName.MyMeetings.BuildingBlocks.Application;
using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Payments.Application.Configuration.Queries;
using CompanyName.MyMeetings.Modules.Payments.Application.Subscriptions.GetSubscriptionDetails;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Application.Subscriptions.GetPayerSubscription
{
    internal class GetAuthenticatedPayerSubscriptionQueryHandler : IQueryHandler<GetAuthenticatedPayerSubscriptionQuery, SubscriptionDetailsDto>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        private readonly IExecutionContextAccessor _executionContextAccessor;

        public GetAuthenticatedPayerSubscriptionQueryHandler(
            ISqlConnectionFactory sqlConnectionFactory,
            IExecutionContextAccessor executionContextAccessor)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
            _executionContextAccessor = executionContextAccessor;
        }

        public async Task<SubscriptionDetailsDto> Handle(GetAuthenticatedPayerSubscriptionQuery query, CancellationToken cancellationToken)
        {
            const string sql = $"""
                                SELECT
                                   subscriptiondetails.id AS {nameof(SubscriptionDetailsDto.SubscriptionId)},
                                   subscriptiondetails.period AS {nameof(SubscriptionDetailsDto.Period)},
                                   subscriptiondetails.status AS {nameof(SubscriptionDetailsDto.Status)},
                                   subscriptiondetails.expirationdate AS {nameof(SubscriptionDetailsDto.ExpirationDate)}
                                FROM payments.subscriptiondetails AS subscriptiondetails
                                WHERE subscriptiondetails.payerid = @PayerId
                                """;

            var connection = _sqlConnectionFactory.GetOpenConnection();

            return await connection.QuerySingleOrDefaultAsync<SubscriptionDetailsDto>(
                sql,
                new
                {
                    PayerId = _executionContextAccessor.UserId
                });
        }
    }
}