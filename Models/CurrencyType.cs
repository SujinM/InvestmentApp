namespace InvestmentApp.Models
{
    public enum CurrencyType
    {
        EUR,
        USD,
        INR
    }

    public static class CurrencyHelper
    {
        public static string GetSymbol(CurrencyType currency) => currency switch
        {
            CurrencyType.EUR => "€",
            CurrencyType.USD => "$",
            CurrencyType.INR => "₹",
            _ => "€"
        };

        public static string GetDisplayName(CurrencyType currency) => currency switch
        {
            CurrencyType.EUR => "EUR (€ - Euro)",
            CurrencyType.USD => "USD ($ - US Dollar)",
            CurrencyType.INR => "INR (₹ - Indian Rupee)",
            _ => currency.ToString()
        };

        public static string FormatAmount(decimal amount, CurrencyType currency, bool includePlusSign = false)
        {
            string symbol = GetSymbol(currency);
            string sign = amount > 0 && includePlusSign ? "+" : (amount < 0 ? "-" : "");
            decimal absVal = Math.Abs(amount);
            return $"{sign}{symbol}{absVal:N2}";
        }

        /// <summary>
        /// Converts an amount from source currency to target base currency using configurable rates relative to EUR.
        /// Default indicative rates: 1 EUR = 1.08 USD, 1 EUR = 90.50 INR.
        /// </summary>
        public static decimal Convert(decimal amount, CurrencyType from, CurrencyType to, decimal usdPerEur = 1.08m, decimal inrPerEur = 90.50m)
        {
            if (from == to) return amount;

            // Convert source to EUR first
            decimal inEur = from switch
            {
                CurrencyType.EUR => amount,
                CurrencyType.USD => usdPerEur > 0 ? amount / usdPerEur : amount,
                CurrencyType.INR => inrPerEur > 0 ? amount / inrPerEur : amount,
                _ => amount
            };

            // Convert EUR to target
            return to switch
            {
                CurrencyType.EUR => inEur,
                CurrencyType.USD => inEur * usdPerEur,
                CurrencyType.INR => inEur * inrPerEur,
                _ => inEur
            };
        }
    }
}
