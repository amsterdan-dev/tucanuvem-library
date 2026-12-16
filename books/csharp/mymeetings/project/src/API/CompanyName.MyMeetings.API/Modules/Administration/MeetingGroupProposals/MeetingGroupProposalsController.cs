using CompanyName.MyMeetings.API.Configuration.Authorization;
using CompanyName.MyMeetings.BuildingBlocks.Application.Observability;
using CompanyName.MyMeetings.Modules.Administration.Application.Contracts;
using CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.AcceptMeetingGroupProposal;
using CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.GetMeetingGroupProposal;
using CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.GetMeetingGroupProposals;
using Microsoft.AspNetCore.Mvc;

namespace CompanyName.MyMeetings.API.Modules.Administration.MeetingGroupProposals
{
    [Route("api/administration/meetingGroupProposals")]
    [ApiController]
    public class MeetingGroupProposalsController : ControllerBase
    {
        private readonly IAdministrationModule _administrationModule;

        public MeetingGroupProposalsController(IAdministrationModule administrationModule)
        {
            _administrationModule = administrationModule;
        }

        [HttpGet("", Name = "getProposalsForReview")]
        [HasPermission(AdministrationPermissions.AcceptMeetingGroupProposal)]
        [ProducesResponseType(typeof(List<MeetingGroupProposalDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMeetingGroupProposals()
        {
            var meetingGroupProposals =
                await _administrationModule.ExecuteQueryAsync(new GetMeetingGroupProposalsQuery());

            return Ok(meetingGroupProposals);
        }

        [HttpPatch("{meetingGroupProposalId:guid}/accept", Name = "approveProposal")]
        [HasPermission(AdministrationPermissions.AcceptMeetingGroupProposal)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> AcceptMeetingGroupProposal(Guid meetingGroupProposalId)
        {
            using var activity = MeetingsTelemetry.Activities.StartActivity("proposal.approve");
            activity?.SetTag(MeetingsTelemetry.ProposalIdTag, meetingGroupProposalId.ToString());

            await _administrationModule.ExecuteCommandAsync(
                new AcceptMeetingGroupProposalCommand(meetingGroupProposalId));

            MeetingsTelemetry.RecordProposalTransition("approved");
            return Ok();
        }
    }
}