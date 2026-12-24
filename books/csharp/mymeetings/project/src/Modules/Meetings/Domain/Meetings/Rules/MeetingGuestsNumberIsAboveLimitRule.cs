using CompanyName.MyMeetings.BuildingBlocks.Domain;

namespace CompanyName.MyMeetings.Modules.Meetings.Domain.Meetings.Rules
{
    public class MeetingGuestsNumberIsAboveLimitRule : IBusinessRule
    {
        private readonly int _guestsNumber;

        private readonly int _guestsLimit;

        public MeetingGuestsNumberIsAboveLimitRule(int guestsLimit, int guestsNumber)
        {
            _guestsNumber = guestsNumber;
            _guestsLimit = guestsLimit;
        }

        public bool IsBroken() => _guestsNumber > _guestsLimit;

        public string Message => "Meeting guests number is above limit";
    }
}