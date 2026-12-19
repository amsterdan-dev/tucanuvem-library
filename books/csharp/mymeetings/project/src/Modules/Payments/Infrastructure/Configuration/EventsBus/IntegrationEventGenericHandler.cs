using Autofac;
using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.BuildingBlocks.Infrastructure.EventBus;

namespace CompanyName.MyMeetings.Modules.Payments.Infrastructure.Configuration.EventsBus;

internal class IntegrationEventGenericHandler<T> : IIntegrationEventHandler<T>
    where T : IntegrationEvent
{
    public async Task Handle(T @event)
    {
        using var scope = PaymentsCompositionRoot.BeginLifetimeScope();
        using var connection = scope.Resolve<ISqlConnectionFactory>().GetOpenConnection();
        await InboxWriter.ReceiveAsync(connection, "payments", @event);
    }
}
