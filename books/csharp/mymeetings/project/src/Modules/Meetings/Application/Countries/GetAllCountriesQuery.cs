using CompanyName.MyMeetings.BuildingBlocks.Application.Queries;
using CompanyName.MyMeetings.Modules.Meetings.Application.Contracts;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.Countries
{
    public class GetAllCountriesQuery(int? page = null, int? perPage = null) : QueryBase<List<CountryDto>>, IPagedQuery
    {
        public int? Page { get; } = page;

        public int? PerPage { get; } = perPage;
    }
}