using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Payments.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Application.Subscriptions.GetSubscriptionPayments
{
    internal class
        GetSubscriptionPaymentsQueryHandler : IQueryHandler<GetSubscriptionPaymentsQuery, List<SubscriptionPaymentDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetSubscriptionPaymentsQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<List<SubscriptionPaymentDto>> Handle(
            GetSubscriptionPaymentsQuery query,
            CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                                SELECT 
                                    subscriptionpayment.paymentid AS {nameof(SubscriptionPaymentDto.PaymentId)},
                                    subscriptionpayment.payerid AS {nameof(SubscriptionPaymentDto.PayerId)},
                                    subscriptionpayment.status AS {nameof(SubscriptionPaymentDto.Status)},
                                    subscriptionpayment.moneycurrency AS {nameof(SubscriptionPaymentDto.MoneyCurrency)},
                                    subscriptionpayment.moneyvalue AS {nameof(SubscriptionPaymentDto.MoneyValue)},
                                    subscriptionpayment.date AS {nameof(SubscriptionPaymentDto.Date)},
                                    subscriptionpayment.subscriptionid AS {nameof(SubscriptionPaymentDto.SubscriptionId)},
                                    subscriptionpayment.type AS {nameof(SubscriptionPaymentDto.Type)},
                                    subscriptionpayment.period AS {nameof(SubscriptionPaymentDto.Period)}
                                FROM payments.subscriptionpayments AS subscriptionpayment
                                WHERE subscriptionpayment.PayerId = @PayerId
                                """;

            var subscriptionPayments = await connection.QueryAsync<SubscriptionPaymentDto>(
                sql,
                new
                {
                    query.PayerId
                });

            return subscriptionPayments.AsList();
        }
    }
}