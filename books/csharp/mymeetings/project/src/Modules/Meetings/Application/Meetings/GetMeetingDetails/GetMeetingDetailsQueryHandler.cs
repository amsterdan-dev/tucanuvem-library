using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.Meetings.GetMeetingDetails
{
    internal class GetMeetingDetailsQueryHandler : IQueryHandler<GetMeetingDetailsQuery, MeetingDetailsDto>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetMeetingDetailsQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<MeetingDetailsDto> Handle(GetMeetingDetailsQuery query, CancellationToken cancellationToken)
        {
            var connection = _sqlConnectionFactory.GetOpenConnection();

            return await connection.QuerySingleAsync<MeetingDetailsDto>(
                $"""
                 SELECT 
                     meetingdetails.id AS {nameof(MeetingDetailsDto.Id)},
                     meetingdetails.meetinggroupid AS {nameof(MeetingDetailsDto.MeetingGroupId)},
                     meetingdetails.title AS {nameof(MeetingDetailsDto.Title)},
                     meetingdetails.termstartdate AS {nameof(MeetingDetailsDto.TermStartDate)},
                     meetingdetails.termenddate AS {nameof(MeetingDetailsDto.TermEndDate)},
                     meetingdetails.description AS {nameof(MeetingDetailsDto.Description)},
                     meetingdetails.locationname AS {nameof(MeetingDetailsDto.LocationName)},
                     meetingdetails.locationaddress AS {nameof(MeetingDetailsDto.LocationAddress)},
                     meetingdetails.locationpostalcode AS {nameof(MeetingDetailsDto.LocationPostalCode)},
                     meetingdetails.locationcity AS {nameof(MeetingDetailsDto.LocationCity)},
                     meetingdetails.attendeeslimit AS {nameof(MeetingDetailsDto.AttendeesLimit)},
                     meetingdetails.guestslimit AS {nameof(MeetingDetailsDto.GuestsLimit)},
                     meetingdetails.rsvptermstartdate AS {nameof(MeetingDetailsDto.RSVPTermStartDate)},
                     meetingdetails.rsvptermenddate AS {nameof(MeetingDetailsDto.RSVPTermEndDate)},
                     meetingdetails.eventfeevalue AS {nameof(MeetingDetailsDto.EventFeeValue)},
                     meetingdetails.eventfeecurrency AS {nameof(MeetingDetailsDto.EventFeeCurrency)}
                 FROM meetings.v_meetingdetails AS meetingdetails
                 WHERE meetingdetails.id = @MeetingId
                 """,
                new
                {
                    query.MeetingId
                });
        }
    }
}