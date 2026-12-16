using CompanyName.MyMeetings.BuildingBlocks.Domain;
using Newtonsoft.Json;

namespace CompanyName.MyMeetings.Modules.Payments.Infrastructure.AggregateStore;

internal sealed class StoredEvent
{
    public long Position { get; set; }

    public string Type { get; set; }

    public string Data { get; set; }

    public IDomainEvent Deserialize() =>
        (IDomainEvent)JsonConvert.DeserializeObject(Data, DomainEventTypeMappings.Dictionary[Type]);
}
