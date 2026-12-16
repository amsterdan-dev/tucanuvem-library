using System.Data;
using CompanyName.MyMeetings.Modules.Payments.Domain.PriceListItems;
using CompanyName.MyMeetings.Modules.Payments.Domain.PriceListItems.PricingStrategies;
using CompanyName.MyMeetings.Modules.Payments.Domain.SeedWork;
using CompanyName.MyMeetings.Modules.Payments.Domain.Subscriptions;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Payments.Application.PriceListItems
{
    public static class PriceListFactory
    {
        public static async Task<PriceList> CreatePriceList(IDbConnection connection)
        {
            var priceListItemList = await GetPriceListItems(connection);

            var priceListItems = priceListItemList
                .Select(x =>
                    new PriceListItemData(
                        x.CountryCode,
                        SubscriptionPeriod.Of(x.SubscriptionPeriodCode),
                        MoneyValue.Of(x.MoneyValue, x.MoneyCurrency),
                        PriceListItemCategory.Of(x.CategoryCode)))
                .ToList();

            // This is place for selecting pricing strategy based on provided data and the system state.
            IPricingStrategy pricingStrategy = new DirectValueFromPriceListPricingStrategy(priceListItems);

            return PriceList.Create(
                priceListItems,
                pricingStrategy);
        }

        public static async Task<List<PriceListItemDto>> GetPriceListItems(IDbConnection connection)
        {
            const string sql = $"""
                                SELECT
                                    pricelistitem.countrycode AS {nameof(PriceListItemDto.CountryCode)},
                                    pricelistitem.subscriptionperiodcode AS {nameof(PriceListItemDto.SubscriptionPeriodCode)},
                                    pricelistitem.moneyvalue AS {nameof(PriceListItemDto.MoneyValue)},
                                    pricelistitem.moneycurrency AS {nameof(PriceListItemDto.MoneyCurrency)},
                                    pricelistitem.categorycode AS {nameof(PriceListItemDto.CategoryCode)}
                                FROM payments.pricelistitems AS pricelistitem
                                WHERE pricelistitem.isactive = true
                                """;
            var priceListItems = await connection.QueryAsync<PriceListItemDto>(
                sql);

            var priceListItemList = priceListItems.AsList();
            return priceListItemList;
        }
    }
}