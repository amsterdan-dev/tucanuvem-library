using System.Data;
using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroups.GetMeetingGroupDetails
{
    internal class GetMeetingGroupDetailsQueryHandler : IQueryHandler<GetMeetingGroupDetailsQuery, MeetingGroupDetailsDto>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetMeetingGroupDetailsQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<MeetingGroupDetailsDto> Handle(GetMeetingGroupDetailsQuery query, CancellationToken cancellationToken)
        {
            using var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                                SELECT
                                    meetinggroup.id AS {nameof(MeetingGroupDetailsDto.Id)},
                                    meetinggroup.name AS {nameof(MeetingGroupDetailsDto.Name)},
                                    meetinggroup.description AS {nameof(MeetingGroupDetailsDto.Description)},
                                    meetinggroup.locationcity AS {nameof(MeetingGroupDetailsDto.LocationCity)},
                                    meetinggroup.locationcountrycode AS {nameof(MeetingGroupDetailsDto.LocationCountryCode)}
                                FROM meetings.v_meetinggroups AS meetinggroup
                                WHERE meetinggroup.id = @MeetingGroupId
                                """;
            var meetingGroup = await connection.QuerySingleOrDefaultAsync<MeetingGroupDetailsDto>(
                sql,
                new
                {
                    query.MeetingGroupId
                });

            if (meetingGroup is null)
            {
                return null;
            }

            meetingGroup.MembersCount = await GetMembersCount(query.MeetingGroupId, connection);

            return meetingGroup;
        }

        private static async Task<int> GetMembersCount(Guid meetingGroupId, IDbConnection connection)
        {
            const string sql = """
                               SELECT COUNT(*)
                               FROM meetings.v_membermeetinggroups AS membermeetinggroup
                               WHERE
                                   membermeetinggroup.id = @MeetingGroupId AND
                                   membermeetinggroup.isactive = true
                               """;

            return await connection.ExecuteScalarAsync<int>(
                sql,
                new
                {
                    meetingGroupId
                });
        }
    }
}