using CompanyName.MyMeetings.BuildingBlocks.Application;
using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroups.GetAuthenticationMemberMeetingGroups
{
    internal class GetAuthenticationMemberMeetingGroupsQueryHandler :
        IQueryHandler<GetAuthenticationMemberMeetingGroupsQuery, List<MemberMeetingGroupDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        private readonly IExecutionContextAccessor _executionContextAccessor;

        public GetAuthenticationMemberMeetingGroupsQueryHandler(
            ISqlConnectionFactory sqlConnectionFactory,
            IExecutionContextAccessor executionContextAccessor)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
            _executionContextAccessor = executionContextAccessor;
        }

        public async Task<List<MemberMeetingGroupDto>> Handle(
            GetAuthenticationMemberMeetingGroupsQuery query,
            CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                               SELECT 
                                   membermeetinggroup.id AS {nameof(MemberMeetingGroupDto.Id)},
                                   membermeetinggroup.name AS {nameof(MemberMeetingGroupDto.Name)},
                                   membermeetinggroup.description AS {nameof(MemberMeetingGroupDto.Description)},
                                   membermeetinggroup.locationcountrycode AS {nameof(MemberMeetingGroupDto.LocationCountryCode)},
                                   membermeetinggroup.locationcity AS {nameof(MemberMeetingGroupDto.LocationCity)},
                                   membermeetinggroup.memberid AS {nameof(MemberMeetingGroupDto.MemberId)},
                                   membermeetinggroup.rolecode AS {nameof(MemberMeetingGroupDto.RoleCode)}
                               FROM meetings.v_membermeetinggroups AS membermeetinggroup
                               WHERE 
                                   membermeetinggroup.MemberId = @MemberId AND
                                   membermeetinggroup.isactive = true
                               """;

            var meetingGroups = await connection.QueryAsync<MemberMeetingGroupDto>(
                sql,
                new
                {
                    MemberId = _executionContextAccessor.UserId
                });

            return meetingGroups.AsList();
        }
    }
}