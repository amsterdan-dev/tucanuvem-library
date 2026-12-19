namespace CompanyName.MyMeetings.BuildingBlocks.Domain
{
    public class DomainEventBase : IDomainEvent
    {
        public Guid Id { get; }

        public DateTime OccurredOn { get; }

        public DomainEventBase()
            : this(null, null)
        {
        }

        protected DomainEventBase(Guid? id, DateTime? occurredOn)
        {
            this.Id = id ?? Guid.NewGuid();
            this.OccurredOn = occurredOn ?? DateTime.UtcNow;
        }
    }
}