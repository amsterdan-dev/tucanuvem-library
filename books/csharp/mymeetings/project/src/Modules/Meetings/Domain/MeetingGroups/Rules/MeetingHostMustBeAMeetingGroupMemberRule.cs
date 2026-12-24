using CompanyName.MyMeetings.BuildingBlocks.Domain;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Members;

namespace CompanyName.MyMeetings.Modules.Meetings.Domain.MeetingGroups.Rules
{
    public class MeetingHostMustBeAMeetingGroupMemberRule : IBusinessRule
    {
        private readonly MemberId _creatorId;

        private readonly List<MemberId> _hostsMembersIds;

        private readonly List<MeetingGroupMember> _members;

        public MeetingHostMustBeAMeetingGroupMemberRule(
            MemberId creatorId,
            List<MemberId> hostsMembersIds,
            List<MeetingGroupMember> members)
        {
            _creatorId = creatorId;
            _hostsMembersIds = hostsMembersIds;
            _members = members;
        }

        public bool IsBroken()
        {
            bool IsActiveMember(MemberId id) => _members.Any(member => member.IsMember(id));
            return _hostsMembersIds.Count == 0
                ? !IsActiveMember(_creatorId)
                : _hostsMembersIds.Any(id => !IsActiveMember(id));
        }

        public string Message => "Meeting host must be a meeting group member";
    }
}