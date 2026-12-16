using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroups.GetAllMeetingGroups
{
    internal class GetAllMeetingGroupsQueryHandler : IQueryHandler<GetAllMeetingGroupsQuery, List<MeetingGroupDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        internal GetAllMeetingGroupsQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<List<MeetingGroupDto>> Handle(GetAllMeetingGroupsQuery request, CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                               SELECT 
                                    meetinggroup.id as {nameof(MeetingGroupDto.Id)} ,
                                    meetinggroup.name as {nameof(MeetingGroupDto.Name)},
                                    meetinggroup.description as {nameof(MeetingGroupDto.Description)},
                                    meetinggroup.locationcountrycode as {nameof(MeetingGroupDto.LocationCountryCode)},
                                    meetinggroup.locationcity as {nameof(MeetingGroupDto.LocationCity)}
                               FROM meetings.v_meetinggroups AS meetinggroup
                               """;
            var meetingGroups = await connection.QueryAsync<MeetingGroupDto>(sql);

            return meetingGroups.AsList();
        }
    }
}