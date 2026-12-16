using CompanyName.MyMeetings.BuildingBlocks.Application.Outbox;

namespace CompanyName.MyMeetings.Modules.Registrations.Infrastructure.Outbox
{
    public class OutboxAccessor : IOutbox
    {
        private readonly RegistrationsContext _userAccessContext;

        public OutboxAccessor(RegistrationsContext userAccessContext)
        {
            _userAccessContext = userAccessContext;
        }

        public void Add(OutboxMessage message)
        {
            _userAccessContext.OutboxMessages.Add(message);
        }
    }
}
