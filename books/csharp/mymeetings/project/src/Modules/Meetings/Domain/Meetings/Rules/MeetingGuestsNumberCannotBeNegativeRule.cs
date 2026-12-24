using CompanyName.MyMeetings.BuildingBlocks.Domain;

namespace CompanyName.MyMeetings.Modules.Meetings.Domain.Meetings.Rules
{
    public class MeetingGuestsNumberCannotBeNegativeRule : IBusinessRule
    {
        private readonly int _guestsNumber;

        public MeetingGuestsNumberCannotBeNegativeRule(int guestsNumber)
        {
            _guestsNumber = guestsNumber;
        }

        public bool IsBroken() => _guestsNumber < 0;

        public string Message => "Number of guests cannot be negative";
    }
}