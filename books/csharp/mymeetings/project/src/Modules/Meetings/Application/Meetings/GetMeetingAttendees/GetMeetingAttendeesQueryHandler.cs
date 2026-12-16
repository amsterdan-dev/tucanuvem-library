using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.Meetings.GetMeetingAttendees
{
    internal class GetMeetingAttendeesQueryHandler : IQueryHandler<GetMeetingAttendeesQuery, List<MeetingAttendeeDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetMeetingAttendeesQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<List<MeetingAttendeeDto>> Handle(GetMeetingAttendeesQuery query, CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();
            const string sql = $"""
                                SELECT
                                    meetingattendee.firstname AS {nameof(MeetingAttendeeDto.FirstName)},
                                    meetingattendee.lastname AS {nameof(MeetingAttendeeDto.LastName)},
                                    meetingattendee.rolecode AS {nameof(MeetingAttendeeDto.RoleCode)},
                                    meetingattendee.decisiondate AS {nameof(MeetingAttendeeDto.DecisionDate)},
                                    meetingattendee.guestsnumber AS {nameof(MeetingAttendeeDto.GuestsNumber)},
                                    meetingattendee.attendeeid AS {nameof(MeetingAttendeeDto.AttendeeId)}
                                FROM meetings.v_meetingattendees AS meetingattendee
                                WHERE meetingattendee.meetingid = @MeetingId
                                """;
            return (await connection.QueryAsync<MeetingAttendeeDto>(
                sql,
                new
                {
                    query.MeetingId
                })).AsList();
        }
    }
}