using InvestmentApp.Models;

namespace InvestmentApp.Services
{
    public interface IMarketDataService
    {
        Task<(decimal UsdPerEur, decimal InrPerEur, string Source)> FetchExchangeRatesAsync();
        Task<MarketQuote?> FetchQuoteAsync(string tickerCode, CurrencyType currency, decimal currentUnitPrice);
    }
}
