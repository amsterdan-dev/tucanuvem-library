using CompanyName.MyMeetings.API.Configuration.Authorization;
using CompanyName.MyMeetings.BuildingBlocks.Application.Queries;
using CompanyName.MyMeetings.Modules.Meetings.Application.Contracts;
using CompanyName.MyMeetings.Modules.Meetings.Application.Countries;
using Microsoft.AspNetCore.Mvc;

namespace CompanyName.MyMeetings.API.Modules.Meetings.Countries
{
    [Route("api/meetings/countries")]
    [ApiController]
    public class CountriesController : ControllerBase
    {
        private readonly IMeetingsModule _meetingsModule;

        public CountriesController(IMeetingsModule meetingsModule)
        {
            _meetingsModule = meetingsModule;
        }

        [HttpGet("", Name = "getCountries")]
        [HasPermission(MeetingsPermissions.GetMeetingGroupProposals)]
        [ProducesResponseType(typeof(List<CountryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetAllCountries(int? page, int? perPage)
        {
            if (!PagedQueryHelper.IsValidPage(page, perPage))
            {
                return BadRequest();
            }

            var countries = await _meetingsModule.ExecuteQueryAsync(
                new GetAllCountriesQuery(page, perPage));

            return Ok(countries);
        }
    }
}