using Autofac;
using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.BuildingBlocks.Infrastructure.EventBus;

namespace CompanyName.MyMeetings.Modules.Administration.Infrastructure.Configuration.EventsBus;

internal class IntegrationEventGenericHandler<T> : IIntegrationEventHandler<T>
    where T : IntegrationEvent
{
    public async Task Handle(T @event)
    {
        using var scope = AdministrationCompositionRoot.BeginLifetimeScope();
        using var connection = scope.Resolve<ISqlConnectionFactory>().GetOpenConnection();
        await InboxWriter.ReceiveAsync(connection, "administration", @event);
    }
}
