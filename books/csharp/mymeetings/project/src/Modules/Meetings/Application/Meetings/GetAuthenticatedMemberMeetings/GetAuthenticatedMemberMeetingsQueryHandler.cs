using CompanyName.MyMeetings.BuildingBlocks.Application;
using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.Meetings.GetAuthenticatedMemberMeetings
{
    internal class GetAuthenticatedMemberMeetingsQueryHandler : IQueryHandler<GetAuthenticatedMemberMeetingsQuery, List<MemberMeetingDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        private readonly IExecutionContextAccessor _executionContextAccessor;

        public GetAuthenticatedMemberMeetingsQueryHandler(
            ISqlConnectionFactory sqlConnectionFactory,
            IExecutionContextAccessor executionContextAccessor)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
            _executionContextAccessor = executionContextAccessor;
        }

        public async Task<List<MemberMeetingDto>> Handle(GetAuthenticatedMemberMeetingsQuery request, CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            return (await connection.QueryAsync<MemberMeetingDto>(
                $"""
                 SELECT meeting.id AS {nameof(MemberMeetingDto.MeetingId)},
                        meeting.rolecode AS {nameof(MemberMeetingDto.RoleCode)},
                        meeting.locationcity AS {nameof(MemberMeetingDto.LocationCity)},
                        meeting.locationaddress AS {nameof(MemberMeetingDto.LocationAddress)},
                        meeting.locationpostalcode AS {nameof(MemberMeetingDto.LocationPostalCode)},
                        meeting.termstartdate AS {nameof(MemberMeetingDto.TermStartDate)},
                        meeting.termenddate AS {nameof(MemberMeetingDto.TermEndDate)},
                        meeting.title AS {nameof(MemberMeetingDto.Title)}
                 FROM meetings.v_membermeetings AS meeting
                 WHERE meeting.attendeeid = @AttendeeId AND meeting.isremoved = false
                 """,
                new
                {
                    AttendeeId = _executionContextAccessor.UserId
                })).AsList();
        }
    }
}