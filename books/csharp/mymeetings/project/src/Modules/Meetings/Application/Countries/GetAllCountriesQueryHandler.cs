using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.BuildingBlocks.Application.Queries;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Meetings.Application.Countries
{
    internal class GetAllCountriesQueryHandler : IQueryHandler<GetAllCountriesQuery, List<CountryDto>>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetAllCountriesQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<List<CountryDto>> Handle(GetAllCountriesQuery query, CancellationToken cancellationToken)
        {
            using var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                               SELECT
                                   country.code AS {nameof(CountryDto.Code)},
                                   country.name AS {nameof(CountryDto.Name)}
                               FROM meetings.v_countries AS country
                               ORDER BY country.code
                               """;

            var page = PagedQueryHelper.GetPageData(query);
            return (await connection.QueryAsync<CountryDto>(PagedQueryHelper.AppendPageStatement(sql), page)).AsList();
        }
    }
}