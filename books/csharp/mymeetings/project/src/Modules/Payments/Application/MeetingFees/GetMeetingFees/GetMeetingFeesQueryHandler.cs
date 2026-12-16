using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Payments.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Application.MeetingFees.GetMeetingFees
{
    internal class GetMeetingFeesQueryHandler : IQueryHandler<GetMeetingFeesQuery, List<MeetingFeeDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetMeetingFeesQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<List<MeetingFeeDto>> Handle(GetMeetingFeesQuery query, CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                                SELECT 
                                    meetingfee.MeetingFeeId AS {nameof(MeetingFeeDto.MeetingFeeId)},
                                    meetingfee.PayerId AS {nameof(MeetingFeeDto.PayerId)},
                                    meetingfee.FeeCurrency AS {nameof(MeetingFeeDto.FeeCurrency)},
                                    meetingfee.FeeValue AS {nameof(MeetingFeeDto.FeeValue)},
                                    meetingfee.MeetingId AS {nameof(MeetingFeeDto.MeetingId)},
                                    meetingfee.Status AS {nameof(MeetingFeeDto.Status)}
                                FROM payments.meetingfees AS meetingfee
                                WHERE meetingfee.MeetingId = @MeetingId
                                """;
            var meetingFees = await connection.QueryAsync<MeetingFeeDto>(
                sql,
                new
                {
                    query.MeetingId
                });

            return meetingFees.AsList();
        }
    }
}