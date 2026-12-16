using System.Data;
using CompanyName.MyMeetings.Modules.Meetings.Domain.MeetingGroups;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Meetings;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Members;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.Members
{
    public class MembersQueryHelper
    {
        public static async Task<MemberDto> GetMember(MemberId memberId, IDbConnection connection)
        {
            const string sql = $"""
                                SELECT 
                                    member.Id as {nameof(MemberDto.Id)},
                                    member.name as {nameof(MemberDto.Name)},
                                    member.login as {nameof(MemberDto.Login)},
                                    member.email as {nameof(MemberDto.Email)}
                                FROM meetings.v_members AS member
                                WHERE member.id = @Id
                                """;
            return await connection.QuerySingleAsync<MemberDto>(
                sql,
                new
                {
                    Id = memberId.Value
                });
        }

        public static async Task<MeetingGroupMemberData> GetMeetingGroupMember(MemberId memberId, MeetingId meetingOfGroupId, IDbConnection connection)
        {
            const string sql = $"""
                               SELECT
                                   meetinggroupmember.{nameof(MeetingGroupMemberResponse.MeetingGroupId)},
                                   meetinggroupmember.{nameof(MeetingGroupMemberResponse.MemberId)}
                               FROM meetings.v_meetinggroupmembers AS meetinggroupmember
                                    INNER JOIN meetings.meetings AS meeting
                                            ON meeting.meetinggroupid = meetinggroupmember.meetinggroupid
                               WHERE meetinggroupmember.memberid = @MemberId
                                     AND meeting.id = @MeetingId
                               """;
            var result = await connection.QuerySingleAsync<MeetingGroupMemberResponse>(
                sql,
                new
                {
                    MemberId = memberId.Value,
                    MeetingId = meetingOfGroupId.Value
                });

            return new MeetingGroupMemberData(
                new MeetingGroupId(result.MeetingGroupId),
                new MemberId(result.MemberId));
        }

        private class MeetingGroupMemberResponse
        {
            public Guid MeetingGroupId { get; set; }

            public Guid MemberId { get; set; }
        }
    }
}