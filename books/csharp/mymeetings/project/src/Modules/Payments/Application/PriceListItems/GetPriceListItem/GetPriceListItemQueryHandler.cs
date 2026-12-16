using CompanyName.MyMeetings.BuildingBlocks.Application.Data;
using CompanyName.MyMeetings.Modules.Payments.Application.Configuration.Queries;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Application.PriceListItems.GetPriceListItem
{
    internal class GetPriceListItemQueryHandler : IQueryHandler<GetPriceListItemQuery, PriceListItemMoneyValueDto>
    {
        private readonly ISqlConnectionFactory _sqlConnectionFactory;

        public GetPriceListItemQueryHandler(ISqlConnectionFactory sqlConnectionFactory)
        {
            _sqlConnectionFactory = sqlConnectionFactory;
        }

        public async Task<PriceListItemMoneyValueDto> Handle(
            GetPriceListItemQuery query,
            CancellationToken cancellationToken)
        {
            using var connection = _sqlConnectionFactory.GetOpenConnection();

            const string sql = $"""
                                SELECT 
                                    pricelistitem.moneycurrency AS {nameof(PriceListItemMoneyValueDto.Currency)},
                                    pricelistitem.moneyvalue AS {nameof(PriceListItemMoneyValueDto.Value)}
                                FROM payments.pricelistitems AS pricelistitem
                                WHERE 
                                    pricelistitem.isactive = true
                                    AND pricelistitem.subscriptionperiodcode = @PeriodTypeCode
                                    AND pricelistitem.categorycode = @CategoryCode
                                    AND pricelistitem.countrycode = @CountryCode
                                """;
            return await connection.QuerySingleAsync<PriceListItemMoneyValueDto>(
                sql,
                new
                {
                    query.CategoryCode,
                    query.PeriodTypeCode,
                    query.CountryCode
                });
        }
    }
}