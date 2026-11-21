namespace InvestmentApp.Models
{
    public class ChartDataPoint
    {
        public string Label { get; set; } = string.Empty;
        public string SubLabel { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public decimal SecondaryValue { get; set; }
        public double Percentage { get; set; }
        public double NormalizedBarWidth { get; set; }
        public string FormattedValue { get; set; } = string.Empty;
        public string FormattedPercentage { get; set; } = string.Empty;
        public string AccentHex { get; set; } = "#3B82F6";
        public bool IsPositive { get; set; } = true;
    }

    public class CurrencySummaryItem
    {
        public CurrencyType Currency { get; set; }
        public string CurrencyCode => Currency.ToString();
        public string Symbol => CurrencyHelper.GetSymbol(Currency);
        public int HoldingsCount { get; set; }
        public decimal TotalInvested { get; set; }
        public decimal CurrentValue { get; set; }
        public decimal NetProfitLoss => CurrentValue - TotalInvested;
        public decimal TotalDividends { get; set; }
        public decimal ReturnPercentage => TotalInvested > 0 ? Math.Round((NetProfitLoss / TotalInvested) * 100m, 2) : 0m;
        public bool IsProfit => NetProfitLoss >= 0;

        public string FormattedInvested => CurrencyHelper.FormatAmount(TotalInvested, Currency);
        public string FormattedCurrentValue => CurrencyHelper.FormatAmount(CurrentValue, Currency);
        public string FormattedNetProfitLoss => CurrencyHelper.FormatAmount(NetProfitLoss, Currency, includePlusSign: true);
        public string FormattedDividends => CurrencyHelper.FormatAmount(TotalDividends, Currency);
        public string FormattedReturnPercentage => $"{(ReturnPercentage > 0 ? "+" : "")}{ReturnPercentage:N2}%";
    }

    public class MarketQuote
    {
        public string TickerCode { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public CurrencyType Currency { get; set; }
        public decimal LatestPrice { get; set; }
        public decimal DailyChangePercent { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string Source { get; set; } = "Live Market Feed";
    }
}
