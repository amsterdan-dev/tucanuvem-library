using CompanyName.MyMeetings.BuildingBlocks.Domain;

namespace CompanyName.MyMeetings.Modules.Administration.Domain.MeetingGroupProposals.Events
{
    public class MeetingGroupProposalAcceptedDomainEvent : DomainEventBase
    {
        public MeetingGroupProposalAcceptedDomainEvent(
            MeetingGroupProposalId meetingGroupProposalId,
            Guid? id = null,
            DateTime? occurredOn = null)
            : base(id, occurredOn)
        {
            MeetingGroupProposalId = meetingGroupProposalId;
        }

        public MeetingGroupProposalId MeetingGroupProposalId { get; }
    }
}