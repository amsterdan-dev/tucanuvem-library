using CompanyName.MyMeetings.BuildingBlocks.Domain;

namespace CompanyName.MyMeetings.Modules.Payments.Domain.MeetingFees.Events
{
    public class MeetingFeePaidDomainEvent : DomainEventBase
    {
        public MeetingFeePaidDomainEvent(
            Guid meetingFeeId,
            string status,
            Guid? id = null,
            DateTime? occurredOn = null)
            : base(id, occurredOn)
        {
            MeetingFeeId = meetingFeeId;
            Status = status;
        }

        public Guid MeetingFeeId { get; }

        public string Status { get; }
    }
}