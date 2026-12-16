using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroupProposals.GetMeetingGroupProposal
{
    internal class GetMeetingGroupProposalQueryHandler : IQueryHandler<GetMeetingGroupProposalQuery, MeetingGroupProposalDto>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetMeetingGroupProposalQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<MeetingGroupProposalDto> Handle(GetMeetingGroupProposalQuery query, CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                                SELECT meetinggroupproposal.id AS {nameof(MeetingGroupProposalDto.Id)},
                                       meetinggroupproposal.name AS {nameof(MeetingGroupProposalDto.Name)},
                                       meetinggroupproposal.proposaluserid AS {nameof(MeetingGroupProposalDto.ProposalUserId)},
                                       meetinggroupproposal.locationcity AS {nameof(MeetingGroupProposalDto.LocationCity)},
                                       meetinggroupproposal.locationcountrycode AS {nameof(MeetingGroupProposalDto.LocationCountryCode)},
                                       meetinggroupproposal.description AS {nameof(MeetingGroupProposalDto.Description)},
                                       meetinggroupproposal.proposaldate AS {nameof(MeetingGroupProposalDto.ProposalDate)},
                                       meetinggroupproposal.statuscode AS {nameof(MeetingGroupProposalDto.StatusCode)}
                                FROM meetings.v_meetinggroupproposals AS meetinggroupproposal
                                WHERE meetinggroupproposal.id = @MeetingGroupProposalId
                                """;

            return await connection.QuerySingleAsync<MeetingGroupProposalDto>(sql, new { query.MeetingGroupProposalId });
        }
    }
}