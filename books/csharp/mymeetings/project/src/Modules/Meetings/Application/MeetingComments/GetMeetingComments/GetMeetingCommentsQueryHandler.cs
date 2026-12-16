using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.MeetingComments.GetMeetingComments
{
    internal class GetMeetingCommentsQueryHandler : IQueryHandler<GetMeetingCommentsQuery, List<MeetingCommentDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetMeetingCommentsQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<List<MeetingCommentDto>> Handle(GetMeetingCommentsQuery query, CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                                SELECT
                                    meetingcomment.id AS {nameof(MeetingCommentDto.Id)},
                                    meetingcomment.inreplytocommentid AS {nameof(MeetingCommentDto.InReplyToCommentId)},
                                    meetingcomment.authorid AS {nameof(MeetingCommentDto.AuthorId)},
                                    meetingcomment.comment AS {nameof(MeetingCommentDto.Comment)},
                                    meetingcomment.createdate AS {nameof(MeetingCommentDto.CreateDate)},
                                    meetingcomment.editdate AS {nameof(MeetingCommentDto.EditDate)},
                                    meetingcomment.likescount AS {nameof(MeetingCommentDto.LikesCount)}
                                FROM meetings.v_meetingcomments AS meetingcomment
                                WHERE meetingcomment.meetingid = @MeetingId
                                """;
            var meetingComments = await connection.QueryAsync<MeetingCommentDto>(sql, new { query.MeetingId });

            return meetingComments.AsList();
        }
    }
}