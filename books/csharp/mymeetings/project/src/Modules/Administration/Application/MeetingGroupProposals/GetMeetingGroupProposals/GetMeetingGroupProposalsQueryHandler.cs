using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Administration.Application.Configuration.Queries;
using CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.GetMeetingGroupProposal;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.GetMeetingGroupProposals
{
    internal class GetMeetingGroupProposalsQueryHandler : IQueryHandler<GetMeetingGroupProposalsQuery, List<MeetingGroupProposalDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetMeetingGroupProposalsQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<List<MeetingGroupProposalDto>> Handle(GetMeetingGroupProposalsQuery query, CancellationToken cancellationToken)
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
                                    meetinggroupproposal.statuscode AS {nameof(MeetingGroupProposalDto.StatusCode)},
                                    meetinggroupproposal.decisiondate AS {nameof(MeetingGroupProposalDto.DecisionDate)},
                                    meetinggroupproposal.decisionuserid AS {nameof(MeetingGroupProposalDto.DecisionUserId)},
                                    meetinggroupproposal.decisioncode AS {nameof(MeetingGroupProposalDto.DecisionCode)},
                                    meetinggroupproposal.decisionrejectreason AS {nameof(MeetingGroupProposalDto.DecisionRejectReason)}
                                FROM administration.v_meetinggroupproposals AS meetinggroupproposal
                                """;

            return (await connection.QueryAsync<MeetingGroupProposalDto>(sql)).AsList();
        }
    }
}