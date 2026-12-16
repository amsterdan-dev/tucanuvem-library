using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Payments.Application.Configuration.Commands;
using CompanyName.MyMeetings.Modules.Payments.Application.Subscriptions.ExpireSubscriptionPayment;
using CompanyName.MyMeetings.Modules.Payments.Application.Subscriptions.GetSubscriptionPayments;
using CompanyName.MyMeetings.Modules.Payments.Domain.SeedWork;
using CompanyName.MyMeetings.Modules.Payments.Domain.SubscriptionPayments;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Application.Subscriptions.ExpireSubscriptionPayments
{
    internal class ExpireSubscriptionPaymentsCommandHandler : ICommandHandler<ExpireSubscriptionPaymentsCommand>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        private readonly ICommandsScheduler _commandsScheduler;

        public ExpireSubscriptionPaymentsCommandHandler(
            ISqlConnectionFactory sqlConnectionFactory,
            ICommandsScheduler commandsScheduler)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
            _commandsScheduler = commandsScheduler;
        }

        public async Task Handle(ExpireSubscriptionPaymentsCommand request, CancellationToken cancellationToken)
        {
            const string sql = """
                                SELECT 
                                    subscriptionpayment.PaymentId
                                FROM payments.subscriptionpayments AS subscriptionpayment
                                WHERE 
                                    subscriptionpayment.Date <= @Cutoff
                                    AND subscriptionpayment.status = @Status
                                    AND subscriptionpayment.type = @Type
                                """;

            var connection = _sqlConnectionFactory.GetOpenConnection();

            var timeForPayment = TimeSpan.FromMinutes(20);
            var cutoff = SystemClock.Now.Subtract(timeForPayment);

            var expiredSubscriptionPaymentsIds =
                await connection.QueryAsync<Guid>(sql, new
                {
                    Cutoff = cutoff,
                    Status = SubscriptionPaymentStatus.WaitingForPayment.Code,
                    Type = SubscriptionPaymentsProjector.InitialPaymentType
                });

            var expiredSubscriptionsPaymentsIdsList = expiredSubscriptionPaymentsIds.AsList();

            foreach (var subscriptionPaymentId in expiredSubscriptionsPaymentsIdsList)
            {
                await _commandsScheduler.EnqueueAsync(
                    new ExpireSubscriptionPaymentCommand(subscriptionPaymentId));
            }
        }
    }
}