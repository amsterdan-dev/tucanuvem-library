using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroupProposals.GetMeetingGroupProposal;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Members;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroupProposals.GetMemberMeetingGroupProposals
{
    internal class GetMemberMeetingGroupProposalsQueryHandler : IQueryHandler<GetMemberMeetingGroupProposalsQuery, List<MeetingGroupProposalDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        private readonly IMemberContext _memberContext;

        public GetMemberMeetingGroupProposalsQueryHandler(
            ISqlConnectionFactory sqlConnectionFactory,
            IMemberContext memberContext)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
            _memberContext = memberContext;
        }

        public async Task<List<MeetingGroupProposalDto>> Handle(GetMemberMeetingGroupProposalsQuery query, CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                               SELECT 
                                   meetinggroupproposal.id AS {nameof(MeetingGroupProposalDto.Id)},
                                   meetinggroupproposal.name AS {nameof(MeetingGroupProposalDto.Name)},
                                   meetinggroupproposal.proposaluserid AS {nameof(MeetingGroupProposalDto.ProposalUserId)},
                                   meetinggroupproposal.locationcity AS {nameof(MeetingGroupProposalDto.LocationCity)},
                                   meetinggroupproposal.locationcountrycode AS {nameof(MeetingGroupProposalDto.LocationCountryCode)},
                                   meetinggroupproposal.description AS {nameof(MeetingGroupProposalDto.Description)},
                                   meetinggroupproposal.proposaldate AS {nameof(MeetingGroupProposalDto.ProposalDate)},
                                   meetinggroupproposal.statuscode AS {nameof(MeetingGroupProposalDto.StatusCode)}
                               FROM meetings.v_meetinggroupproposals AS meetinggroupproposal
                               WHERE meetinggroupproposal.ProposalUserId = @MemberId
                               ORDER BY meetinggroupproposal.name
                               """;

            var meetingGroupProposals = await connection.QueryAsync<MeetingGroupProposalDto>(
                sql,
                new
                {
                    MemberId = _memberContext.MemberId.Value
                });

            return meetingGroupProposals.AsList();
        }
    }
}