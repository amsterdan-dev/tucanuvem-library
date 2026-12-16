using System.Data;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Meetings;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.Meetings
{
    public class MeetingsQueryHelper
    {
        public static async Task<MeetingDto> GetMeeting(MeetingId meetingId, IDbConnection connection)
        {
            const string sql = $"""
                       SELECT
                           meeting.Id as {nameof(MeetingDto.Id)},
                           meeting.Title as {nameof(MeetingDto.Title)},
                           meeting.Description as {nameof(MeetingDto.Description)},
                           meeting.LocationAddress as {nameof(MeetingDto.LocationAddress)},
                           meeting.LocationCity as {nameof(MeetingDto.LocationCity)},
                           meeting.LocationPostalCode as {nameof(MeetingDto.LocationPostalCode)},
                           meeting.TermStartDate as {nameof(MeetingDto.TermStartDate)},
                           meeting.TermEndDate as {nameof(MeetingDto.TermEndDate)}
                       FROM meetings.v_meetings AS meeting
                       WHERE meeting.id = @Id
                       """;
            return await connection.QuerySingleAsync<MeetingDto>(
                sql,
                new
                {
                    Id = meetingId.Value
                });
        }
    }
}