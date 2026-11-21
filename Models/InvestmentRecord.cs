using InvestmentApp.Core;

namespace InvestmentApp.Models
{
    public class InvestmentRecord : ObservableObject
    {
        private int _id;
        private string _companyName = string.Empty;
        private string _tickerCode = string.Empty;
        private string _category = "Stock / Equity";
        private string _sector = "Technology";
        private CurrencyType _currency = CurrencyType.EUR;
        private decimal _investedAmount;
        private decimal _currentValue;
        private decimal _units = 1m;
        private decimal _profitLossPercentage;
        private decimal _profitLossAmount;
        private decimal _dividendReceived;
        private decimal? _targetProfitPercentage;
        private decimal? _stopLossPercentage;
        private string _brokerPlatform = string.Empty;
        private DateTime _investmentDate = DateTime.Today;
        private DateTime _lastUpdated = DateTime.Now;
        private string _status = "Active";
        private string _notes = string.Empty;

        public int Id
        {
            get => _id;
            set => SetProperty(ref _id, value);
        }

        public string CompanyName
        {
            get => _companyName;
            set => SetProperty(ref _companyName, value);
        }

        public string TickerCode
        {
            get => _tickerCode;
            set => SetProperty(ref _tickerCode, value);
        }

        public string Category
        {
            get => _category;
            set => SetProperty(ref _category, value);
        }

        public string Sector
        {
            get => _sector;
            set => SetProperty(ref _sector, value);
        }

        public CurrencyType Currency
        {
            get => _currency;
            set
            {
                if (SetProperty(ref _currency, value))
                {
                    RaiseFormattedProperties();
                }
            }
        }

        public decimal InvestedAmount
        {
            get => _investedAmount;
            set
            {
                if (SetProperty(ref _investedAmount, value))
                {
                    RaiseFormattedProperties();
                }
            }
        }

        public decimal CurrentValue
        {
            get => _currentValue;
            set
            {
                if (SetProperty(ref _currentValue, value))
                {
                    RaiseFormattedProperties();
                }
            }
        }

        public decimal Units
        {
            get => _units;
            set
            {
                if (SetProperty(ref _units, value))
                {
                    OnPropertyChanged(nameof(BuyPricePerUnit));
                    OnPropertyChanged(nameof(CurrentPricePerUnit));
                }
            }
        }

        public decimal ProfitLossPercentage
        {
            get => _profitLossPercentage;
            set
            {
                if (SetProperty(ref _profitLossPercentage, value))
                {
                    RaiseFormattedProperties();
                }
            }
        }

        public decimal ProfitLossAmount
        {
            get => _profitLossAmount;
            set
            {
                if (SetProperty(ref _profitLossAmount, value))
                {
                    RaiseFormattedProperties();
                }
            }
        }

        public decimal DividendReceived
        {
            get => _dividendReceived;
            set
            {
                if (SetProperty(ref _dividendReceived, value))
                {
                    RaiseFormattedProperties();
                }
            }
        }

        public decimal? TargetProfitPercentage
        {
            get => _targetProfitPercentage;
            set => SetProperty(ref _targetProfitPercentage, value);
        }

        public decimal? StopLossPercentage
        {
            get => _stopLossPercentage;
            set => SetProperty(ref _stopLossPercentage, value);
        }

        public string BrokerPlatform
        {
            get => _brokerPlatform;
            set => SetProperty(ref _brokerPlatform, value);
        }

        public DateTime InvestmentDate
        {
            get => _investmentDate;
            set => SetProperty(ref _investmentDate, value);
        }

        public DateTime LastUpdated
        {
            get => _lastUpdated;
            set => SetProperty(ref _lastUpdated, value);
        }

        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        public string Notes
        {
            get => _notes;
            set => SetProperty(ref _notes, value);
        }

        // Computed properties for UI display
        public string CurrencySymbol => CurrencyHelper.GetSymbol(Currency);

        public decimal BuyPricePerUnit => Units > 0 ? Math.Round(InvestedAmount / Units, 4) : 0m;

        public decimal CurrentPricePerUnit => Units > 0 ? Math.Round(CurrentValue / Units, 4) : 0m;

        public decimal TotalReturnWithDividends => ProfitLossAmount + DividendReceived;

        public decimal TotalReturnWithDividendsPercentage =>
            InvestedAmount > 0 ? Math.Round((TotalReturnWithDividends / InvestedAmount) * 100m, 2) : 0m;

        public bool IsProfit => ProfitLossAmount >= 0;

        public string FormattedInvested => CurrencyHelper.FormatAmount(InvestedAmount, Currency);

        public string FormattedCurrentValue => CurrencyHelper.FormatAmount(CurrentValue, Currency);

        public string FormattedProfitLossAmount => CurrencyHelper.FormatAmount(ProfitLossAmount, Currency, includePlusSign: true);

        public string FormattedDividend => CurrencyHelper.FormatAmount(DividendReceived, Currency);

        public string FormattedProfitLossPercentage =>
            $"{(ProfitLossPercentage > 0 ? "+" : "")}{ProfitLossPercentage:N2}%";

        public string FormattedTotalReturnPercentage =>
            $"{(TotalReturnWithDividendsPercentage > 0 ? "+" : "")}{TotalReturnWithDividendsPercentage:N2}%";

        public void RecalculateFromCurrentValue()
        {
            ProfitLossAmount = Math.Round(CurrentValue - InvestedAmount, 2);
            ProfitLossPercentage = InvestedAmount != 0
                ? Math.Round((ProfitLossAmount / InvestedAmount) * 100m, 2)
                : 0m;
            RaiseFormattedProperties();
        }

        public void RecalculateFromPercentage()
        {
            ProfitLossAmount = Math.Round(InvestedAmount * (ProfitLossPercentage / 100m), 2);
            CurrentValue = Math.Round(InvestedAmount + ProfitLossAmount, 2);
            RaiseFormattedProperties();
        }

        public void RaiseFormattedProperties()
        {
            OnPropertyChanged(nameof(CurrencySymbol));
            OnPropertyChanged(nameof(BuyPricePerUnit));
            OnPropertyChanged(nameof(CurrentPricePerUnit));
            OnPropertyChanged(nameof(TotalReturnWithDividends));
            OnPropertyChanged(nameof(TotalReturnWithDividendsPercentage));
            OnPropertyChanged(nameof(IsProfit));
            OnPropertyChanged(nameof(FormattedInvested));
            OnPropertyChanged(nameof(FormattedCurrentValue));
            OnPropertyChanged(nameof(FormattedProfitLossAmount));
            OnPropertyChanged(nameof(FormattedDividend));
            OnPropertyChanged(nameof(FormattedProfitLossPercentage));
            OnPropertyChanged(nameof(FormattedTotalReturnPercentage));
        }
    }
}
