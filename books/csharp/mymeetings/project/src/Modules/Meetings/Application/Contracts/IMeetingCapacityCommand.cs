namespace CompanyName.MyMeetings.Modules.Meetings.Application.Contracts
{
    public interface IMeetingCapacityCommand : ICommand
    {
        Guid MeetingId { get; }
    }
}
