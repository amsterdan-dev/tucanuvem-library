using CompanyName.MyMeetings.BuildingBlocks.Domain;

namespace CompanyName.MyMeetings.Modules.Meetings.Domain.MeetingGroups.Rules
{
    public class MeetingHostsMustFitAttendeesLimitRule(int hosts, int? limit) : IBusinessRule
    {
        public bool IsBroken() => limit.HasValue && hosts > limit.Value;

        public string Message => "Meeting hosts must fit the attendee limit";
    }
}
