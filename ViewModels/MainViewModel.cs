using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using InvestmentApp.Core;
using InvestmentApp.Models;
using InvestmentApp.Services;
using InvestmentApp.Views;
using Microsoft.Win32;

namespace InvestmentApp.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly IDatabaseService _dbService;
        private readonly IMarketDataService _marketService;

        // Authentication / Login State (Default user: 1, password: 1)
        private bool _isAuthenticated;
        private string _loginUsername = "1";
        private string _loginPassword = "1";
        private string _loginErrorMessage = string.Empty;

        // Navigation state: "Dashboard", "Portfolio", "Analytics", "OnlineData"
        private string _currentViewKey = "Dashboard";
        private bool _isDarkTheme = true;
        private string _statusMessage = "Ready — Local SQLite database connected.";

        // Base Currency & FX Rates (relative to 1 EUR)
        private CurrencyType _baseCurrency = CurrencyType.EUR;
        private decimal _usdPerEur = 1.0850m;
        private decimal _inrPerEur = 90.50m;
        private string _fxRateSource = "Default Reference Rates";
        private bool _isBusy;

        // Filter & Search State
        private string _searchText = string.Empty;
        private string _selectedCurrencyFilter = "All Currencies";
        private string _selectedCategoryFilter = "All Categories";
        private string _selectedPerformanceFilter = "All Positions";

        // Selected Grid Record
        private InvestmentRecord? _selectedInvestment;

        // Form Entry Fields (Two-way smart calculation between CurrentValue and ProfitLoss%)
        private int _editingId;
        private string _formCompanyName = string.Empty;
        private string _formTickerCode = string.Empty;
        private string _formCategory = "Stock / Equity";
        private string _formSector = "Technology & Software";
        private CurrencyType _formCurrency = CurrencyType.EUR;
        private decimal _formInvestedAmount = 1000m;
        private decimal _formCurrentValue = 1120m;
        private decimal _formUnits = 10m;
        private decimal _formProfitLossPercentage = 12.00m;
        private decimal _formProfitLossAmount = 120.00m;
        private decimal _formDividendReceived;
        private decimal? _formTargetProfitPercentage = 25m;
        private decimal? _formStopLossPercentage = -10m;
        private string _formBrokerPlatform = "Trade Republic";
        private DateTime _formInvestmentDate = DateTime.Today;
        private string _formStatus = "Active";
        private string _formNotes = string.Empty;
        private bool _isUpdatingFormCalculations;

        // Consolidated Portfolio KPIs (in BaseCurrency)
        private decimal _totalInvestedBase;
        private decimal _totalCurrentValueBase;
        private decimal _netProfitLossBase;
        private decimal _totalReturnPercentageBase;
        private decimal _totalDividendsBase;
        private int _totalHoldingsCount;
        private int _profitableHoldingsCount;
        private int _losingHoldingsCount;
        private string _bestPerformerSummary = "—";
        private string _worstPerformerSummary = "—";

        public ObservableCollection<InvestmentRecord> AllInvestments { get; } = new();
        public ObservableCollection<InvestmentRecord> FilteredInvestments { get; } = new();
        public ObservableCollection<CurrencySummaryItem> CurrencySummaries { get; } = new();

        // Chart Data Collections
        public ObservableCollection<ChartDataPoint> CurrencyAllocationChart { get; } = new();
        public ObservableCollection<ChartDataPoint> SectorAllocationChart { get; } = new();
        public ObservableCollection<ChartDataPoint> CategoryAllocationChart { get; } = new();
        public ObservableCollection<ChartDataPoint> HoldingPerformanceChart { get; } = new();
        public ObservableCollection<ChartDataPoint> GrowthTimelineChart { get; } = new();
        public ObservableCollection<MarketQuote> RecentMarketQuotes { get; } = new();

        // Lookup Lists for ComboBoxes
        public List<CurrencyType> AvailableCurrencies { get; } = new()
        {
            CurrencyType.EUR,
            CurrencyType.USD,
            CurrencyType.INR
        };

        public List<string> CurrencyFilterOptions { get; } = new()
        {
            "All Currencies",
            "EUR (€ - Euro)",
            "USD ($ - US Dollar)",
            "INR (₹ - Indian Rupee)"
        };

        public List<string> AvailableCategories { get; } = new()
        {
            "Stock / Equity",
            "ETF / Index",
            "Mutual Fund",
            "Crypto / Digital Asset",
            "Bonds / Fixed Income",
            "Commodities / Gold",
            "Real Estate / REIT"
        };

        public List<string> CategoryFilterOptions { get; } = new()
        {
            "All Categories",
            "Stock / Equity",
            "ETF / Index",
            "Mutual Fund",
            "Crypto / Digital Asset",
            "Bonds / Fixed Income",
            "Commodities / Gold",
            "Real Estate / REIT"
        };

        public List<string> AvailableSectors { get; } = new()
        {
            "Power & Utilities",
            "Aerospace & Defence",
            "Renewable & Clean Energy",
            "Technology & Software",
            "Semiconductors & AI",
            "Finance, Banking & FinTech",
            "Energy, Oil & Gas",
            "Telecommunications",
            "Healthcare, Pharma & Biotech",
            "Automotive & EV",
            "Industrial & Manufacturing",
            "Consumer Goods & Retail",
            "Infrastructure & Construction",
            "Chemicals & Materials",
            "Metals, Mining & Commodities",
            "Transportation & Logistics",
            "Real Estate & REITs",
            "Global Diversified"
        };

        public List<string> AvailableStatuses { get; } = new()
        {
            "Active",
            "Long-Term Core",
            "Watchlist",
            "Closed / Realized"
        };

        public List<string> AvailableBrokers { get; } = new()
        {
            "Trade Republic",
            "eToro",
            "Upstox",
            "Interactive Brokers",
            "Zerodha Kite",
            "DEGIRO",
            "Scalable Capital",
            "Direct / Bank Custody"
        };

        public List<string> PerformanceFilterOptions { get; } = new()
        {
            "All Positions",
            "Profitable Only (+)",
            "Loss Only (-)"
        };

        // Commands
        public RelayCommand LoginCommand { get; }
        public RelayCommand LogoutCommand { get; }
        public RelayCommand NavigateCommand { get; }
        public RelayCommand ToggleThemeCommand { get; }
        public RelayCommand SaveInvestmentCommand { get; }
        public RelayCommand NewClearFormCommand { get; }
        public RelayCommand EditInvestmentCommand { get; }
        public RelayCommand DeleteInvestmentCommand { get; }
        public RelayCommand DuplicateInvestmentCommand { get; }
        public RelayCommand SetTodayDateCommand { get; }
        public RelayCommand RefreshOnlineFxCommand { get; }
        public RelayCommand SimulateMarketQuotesCommand { get; }
        public RelayCommand ExportCsvCommand { get; }
        public RelayCommand OpenDatabaseFileCommand { get; }
        public RelayCommand ExportDatabaseFileCommand { get; }
        public RelayCommand OpenDatabaseFolderCommand { get; }
        public RelayCommand ResetSampleDataCommand { get; }

        public MainViewModel(IDatabaseService dbService, IMarketDataService marketService)
        {
            _dbService = dbService;
            _marketService = marketService;

            LoginCommand = new RelayCommand(ExecuteLogin);
            LogoutCommand = new RelayCommand(ExecuteLogout);

            NavigateCommand = new RelayCommand(param =>
            {
                if (param is string viewKey && !string.IsNullOrWhiteSpace(viewKey))
                    CurrentViewKey = viewKey;
            });

            ToggleThemeCommand = new RelayCommand(() => IsDarkTheme = !IsDarkTheme);
            SaveInvestmentCommand = new RelayCommand(SaveFormInvestment);
            NewClearFormCommand = new RelayCommand(ResetEntryForm);
            EditInvestmentCommand = new RelayCommand(param =>
            {
                if (param is InvestmentRecord rec)
                {
                    LoadRecordIntoForm(rec);
                    CurrentViewKey = "Portfolio";
                }
                else if (SelectedInvestment != null)
                {
                    LoadRecordIntoForm(SelectedInvestment);
                    CurrentViewKey = "Portfolio";
                }
            });
            DeleteInvestmentCommand = new RelayCommand(DeleteInvestment);
            DuplicateInvestmentCommand = new RelayCommand(DuplicateInvestment);
            SetTodayDateCommand = new RelayCommand(() => FormInvestmentDate = DateTime.Today);
            RefreshOnlineFxCommand = new RelayCommand(async () => await RefreshLiveExchangeRatesAsync());
            SimulateMarketQuotesCommand = new RelayCommand(async () => await RefreshLiveMarketQuotesAsync());
            ExportCsvCommand = new RelayCommand(ExportPortfolioToCsv);
            OpenDatabaseFileCommand = new RelayCommand(OpenExternalDatabaseFile);
            ExportDatabaseFileCommand = new RelayCommand(ExportPortableDatabaseFile);
            OpenDatabaseFolderCommand = new RelayCommand(OpenDatabaseFolderInExplorer);
            ResetSampleDataCommand = new RelayCommand(LoadSampleInvestments);

            InitializeData();
        }

        private void InitializeData()
        {
            _dbService.Initialize();
            _dbService.SeedSampleDataIfEmpty();

            if (decimal.TryParse(_dbService.GetSetting("UsdPerEur", "1.0850"), NumberStyles.Any, CultureInfo.InvariantCulture, out var usd))
                _usdPerEur = usd;
            if (decimal.TryParse(_dbService.GetSetting("InrPerEur", "90.50"), NumberStyles.Any, CultureInfo.InvariantCulture, out var inr))
                _inrPerEur = inr;
            if (Enum.TryParse<CurrencyType>(_dbService.GetSetting("BaseCurrency", "EUR"), true, out var baseCurr))
                _baseCurrency = baseCurr;

            ReloadFromDatabase();
            ResetEntryForm();
        }

        public string DatabaseFilePath => _dbService.DatabasePath;

        public bool IsAuthenticated
        {
            get => _isAuthenticated;
            set
            {
                if (SetProperty(ref _isAuthenticated, value))
                {
                    OnPropertyChanged(nameof(IsLoginViewVisible));
                    OnPropertyChanged(nameof(CurrentUserBadgeText));
                }
            }
        }

        public bool IsLoginViewVisible => !IsAuthenticated;

        public string LoginUsername
        {
            get => _loginUsername;
            set
            {
                if (SetProperty(ref _loginUsername, value))
                {
                    LoginErrorMessage = string.Empty;
                }
            }
        }

        public string LoginPassword
        {
            get => _loginPassword;
            set
            {
                if (SetProperty(ref _loginPassword, value))
                {
                    LoginErrorMessage = string.Empty;
                }
            }
        }

        public string LoginErrorMessage
        {
            get => _loginErrorMessage;
            set => SetProperty(ref _loginErrorMessage, value);
        }

        public string CurrentUserBadgeText => IsAuthenticated
            ? $"● User: {LoginUsername} (Online)"
            : "🔒 Terminal Locked";

        private void ExecuteLogin(object? parameter)
        {
            if (parameter is System.Windows.Controls.PasswordBox pb)
            {
                LoginPassword = pb.Password;
            }

            string user = (LoginUsername ?? string.Empty).Trim();
            string pass = (LoginPassword ?? string.Empty).Trim();

            if (user == "1" && pass == "1")
            {
                LoginErrorMessage = string.Empty;
                IsAuthenticated = true;
                StatusMessage = $"Authenticated as User '{user}' — Local database ready ({AllInvestments.Count} positions loaded).";
            }
            else
            {
                LoginErrorMessage = "Invalid credentials. Default Username is '1' and Password is '1'.";
            }
        }

        private void ExecuteLogout()
        {
            LoginErrorMessage = string.Empty;
            IsAuthenticated = false;
            StatusMessage = "Terminal locked. Please sign in to access portfolio data.";
        }

        public string CurrentViewKey
        {
            get => _currentViewKey;
            set
            {
                if (SetProperty(ref _currentViewKey, value))
                {
                    OnPropertyChanged(nameof(IsDashboardView));
                    OnPropertyChanged(nameof(IsPortfolioView));
                    OnPropertyChanged(nameof(IsAnalyticsView));
                    OnPropertyChanged(nameof(IsOnlineDataView));
                }
            }
        }

        public bool IsDashboardView => CurrentViewKey == "Dashboard";
        public bool IsPortfolioView => CurrentViewKey == "Portfolio";
        public bool IsAnalyticsView => CurrentViewKey == "Analytics";
        public bool IsOnlineDataView => CurrentViewKey == "OnlineData";

        public bool IsDarkTheme
        {
            get => _isDarkTheme;
            set
            {
                if (SetProperty(ref _isDarkTheme, value))
                {
                    ApplyTheme(value);
                    OnPropertyChanged(nameof(ThemeButtonText));
                }
            }
        }

        public string ThemeButtonText => IsDarkTheme ? "☀ Light Theme" : "🌙 Dark Theme";

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        // Base Currency & Exchange Rates
        public CurrencyType BaseCurrency
        {
            get => _baseCurrency;
            set
            {
                if (SetProperty(ref _baseCurrency, value))
                {
                    _dbService.SaveSetting("BaseCurrency", value.ToString());
                    RecalculatePortfolioSummariesAndCharts();
                }
            }
        }

        public decimal UsdPerEur
        {
            get => _usdPerEur;
            set
            {
                if (value > 0 && SetProperty(ref _usdPerEur, value))
                {
                    _dbService.SaveSetting("UsdPerEur", value.ToString(CultureInfo.InvariantCulture));
                    RecalculatePortfolioSummariesAndCharts();
                }
            }
        }

        public decimal InrPerEur
        {
            get => _inrPerEur;
            set
            {
                if (value > 0 && SetProperty(ref _inrPerEur, value))
                {
                    _dbService.SaveSetting("InrPerEur", value.ToString(CultureInfo.InvariantCulture));
                    RecalculatePortfolioSummariesAndCharts();
                }
            }
        }

        public string FxRateSource
        {
            get => _fxRateSource;
            set => SetProperty(ref _fxRateSource, value);
        }

        // Filters
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                    ApplyFilters();
            }
        }

        public string SelectedCurrencyFilter
        {
            get => _selectedCurrencyFilter;
            set
            {
                if (SetProperty(ref _selectedCurrencyFilter, value))
                    ApplyFilters();
            }
        }

        public string SelectedCategoryFilter
        {
            get => _selectedCategoryFilter;
            set
            {
                if (SetProperty(ref _selectedCategoryFilter, value))
                    ApplyFilters();
            }
        }

        public string SelectedPerformanceFilter
        {
            get => _selectedPerformanceFilter;
            set
            {
                if (SetProperty(ref _selectedPerformanceFilter, value))
                    ApplyFilters();
            }
        }

        public InvestmentRecord? SelectedInvestment
        {
            get => _selectedInvestment;
            set => SetProperty(ref _selectedInvestment, value);
        }

        // Entry Form Properties
        public int EditingId
        {
            get => _editingId;
            set
            {
                if (SetProperty(ref _editingId, value))
                {
                    OnPropertyChanged(nameof(FormModeTitle));
                    OnPropertyChanged(nameof(SaveButtonLabel));
                }
            }
        }

        public string FormModeTitle => EditingId == 0 ? "NEW INVESTMENT ENTRY" : $"EDITING POSITION #{EditingId}";
        public string SaveButtonLabel => EditingId == 0 ? "＋ Save Investment to Database" : "✔ Update Investment Record";

        public string FormCompanyName
        {
            get => _formCompanyName;
            set => SetProperty(ref _formCompanyName, value);
        }

        public string FormTickerCode
        {
            get => _formTickerCode;
            set => SetProperty(ref _formTickerCode, value);
        }

        public string FormCategory
        {
            get => _formCategory;
            set => SetProperty(ref _formCategory, value);
        }

        public string FormSector
        {
            get => _formSector;
            set => SetProperty(ref _formSector, value);
        }

        public CurrencyType FormCurrency
        {
            get => _formCurrency;
            set
            {
                if (SetProperty(ref _formCurrency, value))
                {
                    OnPropertyChanged(nameof(FormCurrencySymbol));
                    OnPropertyChanged(nameof(FormFormattedProfitLoss));
                    OnPropertyChanged(nameof(FormBuyPricePerUnitFormatted));
                    OnPropertyChanged(nameof(FormCurrentPricePerUnitFormatted));
                }
            }
        }

        public string FormCurrencySymbol => CurrencyHelper.GetSymbol(FormCurrency);

        public decimal FormInvestedAmount
        {
            get => _formInvestedAmount;
            set
            {
                if (SetProperty(ref _formInvestedAmount, value))
                {
                    if (!_isUpdatingFormCalculations)
                    {
                        _isUpdatingFormCalculations = true;
                        FormProfitLossAmount = Math.Round(FormCurrentValue - FormInvestedAmount, 2);
                        FormProfitLossPercentage = FormInvestedAmount != 0
                            ? Math.Round((FormProfitLossAmount / FormInvestedAmount) * 100m, 2)
                            : 0m;
                        _isUpdatingFormCalculations = false;
                    }
                    RaiseFormCalculatedProperties();
                }
            }
        }

        public decimal FormCurrentValue
        {
            get => _formCurrentValue;
            set
            {
                if (SetProperty(ref _formCurrentValue, value))
                {
                    if (!_isUpdatingFormCalculations)
                    {
                        _isUpdatingFormCalculations = true;
                        FormProfitLossAmount = Math.Round(FormCurrentValue - FormInvestedAmount, 2);
                        FormProfitLossPercentage = FormInvestedAmount != 0
                            ? Math.Round((FormProfitLossAmount / FormInvestedAmount) * 100m, 2)
                            : 0m;
                        _isUpdatingFormCalculations = false;
                    }
                    RaiseFormCalculatedProperties();
                }
            }
        }

        public decimal FormUnits
        {
            get => _formUnits;
            set
            {
                if (SetProperty(ref _formUnits, value))
                {
                    RaiseFormCalculatedProperties();
                }
            }
        }

        public decimal FormProfitLossPercentage
        {
            get => _formProfitLossPercentage;
            set
            {
                if (SetProperty(ref _formProfitLossPercentage, value))
                {
                    if (!_isUpdatingFormCalculations)
                    {
                        _isUpdatingFormCalculations = true;
                        FormProfitLossAmount = Math.Round(FormInvestedAmount * (FormProfitLossPercentage / 100m), 2);
                        FormCurrentValue = Math.Round(FormInvestedAmount + FormProfitLossAmount, 2);
                        _isUpdatingFormCalculations = false;
                    }
                    RaiseFormCalculatedProperties();
                }
            }
        }

        public decimal FormProfitLossAmount
        {
            get => _formProfitLossAmount;
            set
            {
                if (SetProperty(ref _formProfitLossAmount, value))
                {
                    RaiseFormCalculatedProperties();
                }
            }
        }

        public decimal FormDividendReceived
        {
            get => _formDividendReceived;
            set => SetProperty(ref _formDividendReceived, value);
        }

        public decimal? FormTargetProfitPercentage
        {
            get => _formTargetProfitPercentage;
            set => SetProperty(ref _formTargetProfitPercentage, value);
        }

        public decimal? FormStopLossPercentage
        {
            get => _formStopLossPercentage;
            set => SetProperty(ref _formStopLossPercentage, value);
        }

        public string FormBrokerPlatform
        {
            get => _formBrokerPlatform;
            set => SetProperty(ref _formBrokerPlatform, value);
        }

        public DateTime FormInvestmentDate
        {
            get => _formInvestmentDate;
            set => SetProperty(ref _formInvestmentDate, value);
        }

        public string FormStatus
        {
            get => _formStatus;
            set => SetProperty(ref _formStatus, value);
        }

        public string FormNotes
        {
            get => _formNotes;
            set => SetProperty(ref _formNotes, value);
        }

        public bool FormIsProfit => FormProfitLossAmount >= 0;

        public string FormFormattedProfitLoss =>
            $"{CurrencyHelper.FormatAmount(FormProfitLossAmount, FormCurrency, includePlusSign: true)} ({(FormProfitLossPercentage >= 0 ? "+" : "")}{FormProfitLossPercentage:N2}%)";

        public string FormBuyPricePerUnitFormatted =>
            FormUnits > 0
                ? CurrencyHelper.FormatAmount(FormInvestedAmount / FormUnits, FormCurrency)
                : $"{FormCurrencySymbol}0.00";

        public string FormCurrentPricePerUnitFormatted =>
            FormUnits > 0
                ? CurrencyHelper.FormatAmount(FormCurrentValue / FormUnits, FormCurrency)
                : $"{FormCurrencySymbol}0.00";

        private void RaiseFormCalculatedProperties()
        {
            OnPropertyChanged(nameof(FormIsProfit));
            OnPropertyChanged(nameof(FormFormattedProfitLoss));
            OnPropertyChanged(nameof(FormBuyPricePerUnitFormatted));
            OnPropertyChanged(nameof(FormCurrentPricePerUnitFormatted));
        }

        // Portfolio Consolidated KPI Properties
        public string FormattedTotalInvestedBase => CurrencyHelper.FormatAmount(_totalInvestedBase, BaseCurrency);
        public string FormattedTotalCurrentValueBase => CurrencyHelper.FormatAmount(_totalCurrentValueBase, BaseCurrency);
        public string FormattedNetProfitLossBase => CurrencyHelper.FormatAmount(_netProfitLossBase, BaseCurrency, includePlusSign: true);
        public string FormattedTotalDividendsBase => CurrencyHelper.FormatAmount(_totalDividendsBase, BaseCurrency);
        public string FormattedTotalReturnPercentageBase =>
            $"{(_totalReturnPercentageBase > 0 ? "+" : "")}{_totalReturnPercentageBase:N2}%";
        public bool IsPortfolioProfitable => _netProfitLossBase >= 0;

        public int TotalHoldingsCount
        {
            get => _totalHoldingsCount;
            set => SetProperty(ref _totalHoldingsCount, value);
        }

        public int ProfitableHoldingsCount
        {
            get => _profitableHoldingsCount;
            set => SetProperty(ref _profitableHoldingsCount, value);
        }

        public int LosingHoldingsCount
        {
            get => _losingHoldingsCount;
            set => SetProperty(ref _losingHoldingsCount, value);
        }

        public string WinRateText => TotalHoldingsCount > 0
            ? $"{ProfitableHoldingsCount} Profit / {LosingHoldingsCount} Loss ({Math.Round(ProfitableHoldingsCount * 100.0 / TotalHoldingsCount, 0)}% Win)"
            : "0 Positions";

        public string BestPerformerSummary
        {
            get => _bestPerformerSummary;
            set => SetProperty(ref _bestPerformerSummary, value);
        }

        public string WorstPerformerSummary
        {
            get => _worstPerformerSummary;
            set => SetProperty(ref _worstPerformerSummary, value);
        }

        // Database & Filtering Actions
        public void ReloadFromDatabase()
        {
            var records = _dbService.GetAllInvestments();
            AllInvestments.Clear();
            foreach (var r in records)
                AllInvestments.Add(r);

            ApplyFilters();
            RecalculatePortfolioSummariesAndCharts();
        }

        public void ApplyFilters()
        {
            FilteredInvestments.Clear();
            var query = AllInvestments.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string term = SearchText.Trim();
                query = query.Where(x =>
                    x.CompanyName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.TickerCode.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.Sector.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.BrokerPlatform.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.Notes.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            if (SelectedCurrencyFilter.StartsWith("EUR"))
                query = query.Where(x => x.Currency == CurrencyType.EUR);
            else if (SelectedCurrencyFilter.StartsWith("USD"))
                query = query.Where(x => x.Currency == CurrencyType.USD);
            else if (SelectedCurrencyFilter.StartsWith("INR"))
                query = query.Where(x => x.Currency == CurrencyType.INR);

            if (!string.IsNullOrWhiteSpace(SelectedCategoryFilter) && SelectedCategoryFilter != "All Categories")
                query = query.Where(x => x.Category.Equals(SelectedCategoryFilter, StringComparison.OrdinalIgnoreCase));

            if (SelectedPerformanceFilter.StartsWith("Profitable"))
                query = query.Where(x => x.ProfitLossAmount >= 0);
            else if (SelectedPerformanceFilter.StartsWith("Loss"))
                query = query.Where(x => x.ProfitLossAmount < 0);

            foreach (var item in query)
                FilteredInvestments.Add(item);
        }

        private void SaveFormInvestment()
        {
            if (string.IsNullOrWhiteSpace(FormCompanyName))
            {
                ThemedDialogWindow.ShowWarning(
                    "Company / Asset Name Required",
                    "Please enter the Company or Asset Name before saving to the database.");
                return;
            }

            if (string.IsNullOrWhiteSpace(FormTickerCode))
            {
                FormTickerCode = FormCompanyName.Length >= 4
                    ? FormCompanyName.Substring(0, 4).ToUpperInvariant()
                    : FormCompanyName.ToUpperInvariant();
            }

            if (FormInvestedAmount < 0)
            {
                ThemedDialogWindow.ShowWarning(
                    "Invalid Invested Amount",
                    "Invested Amount cannot be negative. Please enter a valid positive amount.");
                return;
            }

            var record = new InvestmentRecord
            {
                Id = EditingId,
                CompanyName = FormCompanyName.Trim(),
                TickerCode = FormTickerCode.Trim().ToUpperInvariant(),
                Category = FormCategory,
                Sector = FormSector,
                Currency = FormCurrency,
                InvestedAmount = FormInvestedAmount,
                CurrentValue = FormCurrentValue,
                Units = FormUnits <= 0 ? 1m : FormUnits,
                ProfitLossPercentage = FormProfitLossPercentage,
                ProfitLossAmount = FormProfitLossAmount,
                DividendReceived = FormDividendReceived,
                TargetProfitPercentage = FormTargetProfitPercentage,
                StopLossPercentage = FormStopLossPercentage,
                BrokerPlatform = FormBrokerPlatform.Trim(),
                InvestmentDate = FormInvestmentDate,
                Status = FormStatus,
                Notes = FormNotes.Trim()
            };

            bool wasNew = record.Id == 0;
            _dbService.SaveInvestment(record);

            ReloadFromDatabase();
            ResetEntryForm();
            StatusMessage = wasNew
                ? $"Added '{record.CompanyName} ({record.TickerCode})' [{record.Currency}] to database file."
                : $"Updated '{record.CompanyName} ({record.TickerCode})' in database file.";
        }

        public void LoadRecordIntoForm(InvestmentRecord rec)
        {
            _isUpdatingFormCalculations = true;
            EditingId = rec.Id;
            FormCompanyName = rec.CompanyName;
            FormTickerCode = rec.TickerCode;
            FormCategory = rec.Category;
            FormSector = rec.Sector;
            FormCurrency = rec.Currency;
            FormInvestedAmount = rec.InvestedAmount;
            FormCurrentValue = rec.CurrentValue;
            FormUnits = rec.Units;
            FormProfitLossPercentage = rec.ProfitLossPercentage;
            FormProfitLossAmount = rec.ProfitLossAmount;
            FormDividendReceived = rec.DividendReceived;
            FormTargetProfitPercentage = rec.TargetProfitPercentage;
            FormStopLossPercentage = rec.StopLossPercentage;
            FormBrokerPlatform = rec.BrokerPlatform;
            FormInvestmentDate = rec.InvestmentDate;
            FormStatus = rec.Status;
            FormNotes = rec.Notes;
            _isUpdatingFormCalculations = false;
            RaiseFormCalculatedProperties();

            StatusMessage = $"Loaded '{rec.CompanyName} ({rec.TickerCode})' for editing.";
        }

        private void ResetEntryForm()
        {
            _isUpdatingFormCalculations = true;
            EditingId = 0;
            FormCompanyName = string.Empty;
            FormTickerCode = string.Empty;
            FormCategory = "Stock / Equity";
            FormSector = "Technology & Software";
            FormCurrency = BaseCurrency;
            FormInvestedAmount = 1000.00m;
            FormCurrentValue = 1100.00m;
            FormUnits = 10m;
            FormProfitLossAmount = 100.00m;
            FormProfitLossPercentage = 10.00m;
            FormDividendReceived = 0.00m;
            FormTargetProfitPercentage = 25.00m;
            FormStopLossPercentage = -10.00m;
            FormBrokerPlatform = "Trade Republic";
            FormInvestmentDate = DateTime.Today;
            FormStatus = "Active";
            FormNotes = string.Empty;
            _isUpdatingFormCalculations = false;
            RaiseFormCalculatedProperties();
        }

        private void DeleteInvestment(object? param)
        {
            var target = param as InvestmentRecord ?? SelectedInvestment;
            if (target == null)
            {
                ThemedDialogWindow.ShowWarning(
                    "No Position Selected",
                    "Please select an investment position in the table first before clicking Delete.");
                return;
            }

            bool confirmed = ThemedDialogWindow.ShowConfirmDelete(
                $"Delete '{target.CompanyName} ({target.TickerCode})'?",
                $"Are you sure you want to permanently remove this {target.Currency} position (Invested: {target.FormattedInvested} | Current Value: {target.FormattedCurrentValue}) from your database?");

            if (!confirmed) return;

            _dbService.DeleteInvestment(target.Id);
            if (EditingId == target.Id)
                ResetEntryForm();

            ReloadFromDatabase();
            StatusMessage = $"Deleted '{target.CompanyName} ({target.TickerCode})' from database.";
        }

        private void OpenExternalDatabaseFile()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "InvestPro Portable Database (*.xml;*.ipdb)|*.xml;*.ipdb|All Files (*.*)|*.*",
                Title = "Open Portable InvestPro Database File (From Another Machine)"
            };

            if (dialog.ShowDialog() == true)
            {
                _dbService.SwitchDatabaseFile(dialog.FileName);
                OnPropertyChanged(nameof(DatabaseFilePath));
                ReloadFromDatabase();
                StatusMessage = $"Loaded portable database file: '{dialog.FileName}' ({AllInvestments.Count} records).";
                ThemedDialogWindow.ShowInfo(
                    "Database File Loaded",
                    $"Successfully switched to database file:\n{dialog.FileName}\n\nLoaded {AllInvestments.Count} investment positions.");
            }
        }

        private void ExportPortableDatabaseFile()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "InvestPro Portable Database (*.xml)|*.xml|InvestPro DB (*.ipdb)|*.ipdb",
                FileName = $"InvestPro_Database_{DateTime.Now:yyyyMMdd}.xml",
                Title = "Save Portable Database File (Copy to Another PC)"
            };

            if (dialog.ShowDialog() == true)
            {
                _dbService.ExportDatabaseCopy(dialog.FileName);
                StatusMessage = $"Saved portable database copy to '{dialog.FileName}'.";
                ThemedDialogWindow.ShowInfo(
                    "Portable Database Saved",
                    $"A standalone copy of your database has been saved to:\n{dialog.FileName}\n\nYou can copy this file to any other PC and open it using 'Open / Switch DB File'.");
            }
        }

        private void OpenDatabaseFolderInExplorer()
        {
            try
            {
                if (File.Exists(DatabaseFilePath))
                {
                    Process.Start("explorer.exe", $"/select,\"{DatabaseFilePath}\"");
                }
                else
                {
                    string? folder = Path.GetDirectoryName(DatabaseFilePath);
                    if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                        Process.Start("explorer.exe", folder);
                }
            }
            catch
            {
            }
        }

        private void DuplicateInvestment(object? param)
        {
            var target = param as InvestmentRecord ?? SelectedInvestment;
            if (target == null) return;

            LoadRecordIntoForm(target);
            EditingId = 0;
            FormInvestmentDate = DateTime.Today;
            CurrentViewKey = "Portfolio";
            StatusMessage = $"Duplicated '{target.CompanyName}' into entry form as a new record. Click Save to commit.";
        }

        private void LoadSampleInvestments()
        {
            _dbService.SeedSampleDataIfEmpty();
            ReloadFromDatabase();
            StatusMessage = "Portfolio synchronized with database.";
        }

        public void RecalculatePortfolioSummariesAndCharts()
        {
            // 1. Per-Currency Native Summaries (EUR, USD, INR)
            CurrencySummaries.Clear();
            foreach (var curr in AvailableCurrencies)
            {
                var items = AllInvestments.Where(x => x.Currency == curr).ToList();
                CurrencySummaries.Add(new CurrencySummaryItem
                {
                    Currency = curr,
                    HoldingsCount = items.Count,
                    TotalInvested = items.Sum(x => x.InvestedAmount),
                    CurrentValue = items.Sum(x => x.CurrentValue),
                    TotalDividends = items.Sum(x => x.DividendReceived)
                });
            }

            // 2. Consolidated Base Currency Totals
            decimal investedBase = 0m;
            decimal currentBase = 0m;
            decimal dividendsBase = 0m;

            foreach (var rec in AllInvestments)
            {
                investedBase += CurrencyHelper.Convert(rec.InvestedAmount, rec.Currency, BaseCurrency, UsdPerEur, InrPerEur);
                currentBase += CurrencyHelper.Convert(rec.CurrentValue, rec.Currency, BaseCurrency, UsdPerEur, InrPerEur);
                dividendsBase += CurrencyHelper.Convert(rec.DividendReceived, rec.Currency, BaseCurrency, UsdPerEur, InrPerEur);
            }

            _totalInvestedBase = Math.Round(investedBase, 2);
            _totalCurrentValueBase = Math.Round(currentBase, 2);
            _netProfitLossBase = Math.Round(_totalCurrentValueBase - _totalInvestedBase, 2);
            _totalDividendsBase = Math.Round(dividendsBase, 2);
            _totalReturnPercentageBase = _totalInvestedBase > 0
                ? Math.Round((_netProfitLossBase / _totalInvestedBase) * 100m, 2)
                : 0m;

            TotalHoldingsCount = AllInvestments.Count;
            ProfitableHoldingsCount = AllInvestments.Count(x => x.ProfitLossAmount >= 0);
            LosingHoldingsCount = AllInvestments.Count(x => x.ProfitLossAmount < 0);

            var best = AllInvestments.OrderByDescending(x => x.ProfitLossPercentage).FirstOrDefault();
            var worst = AllInvestments.OrderBy(x => x.ProfitLossPercentage).FirstOrDefault();

            BestPerformerSummary = best != null
                ? $"{best.TickerCode} ({best.FormattedProfitLossPercentage})"
                : "—";
            WorstPerformerSummary = worst != null
                ? $"{worst.TickerCode} ({worst.FormattedProfitLossPercentage})"
                : "—";

            OnPropertyChanged(nameof(FormattedTotalInvestedBase));
            OnPropertyChanged(nameof(FormattedTotalCurrentValueBase));
            OnPropertyChanged(nameof(FormattedNetProfitLossBase));
            OnPropertyChanged(nameof(FormattedTotalDividendsBase));
            OnPropertyChanged(nameof(FormattedTotalReturnPercentageBase));
            OnPropertyChanged(nameof(IsPortfolioProfitable));
            OnPropertyChanged(nameof(WinRateText));

            BuildCharts();
        }

        private void BuildCharts()
        {
            string[] palette = { "#3B82F6", "#10B981", "#F59E0B", "#8B5CF6", "#EC4899", "#06B6D4", "#6366F1", "#14B8A6" };

            // A. Currency Allocation Chart (converted to BaseCurrency)
            CurrencyAllocationChart.Clear();
            decimal totalCurrent = Math.Max(1m, _totalCurrentValueBase);
            foreach (var curr in AvailableCurrencies)
            {
                decimal valInBase = AllInvestments
                    .Where(x => x.Currency == curr)
                    .Sum(x => CurrencyHelper.Convert(x.CurrentValue, x.Currency, BaseCurrency, UsdPerEur, InrPerEur));

                double pct = (double)Math.Round((valInBase / totalCurrent) * 100m, 1);
                string color = curr switch
                {
                    CurrencyType.EUR => "#38BDF8",
                    CurrencyType.USD => "#10B981",
                    CurrencyType.INR => "#F59E0B",
                    _ => "#3B82F6"
                };

                CurrencyAllocationChart.Add(new ChartDataPoint
                {
                    Label = $"{curr} ({CurrencyHelper.GetSymbol(curr)})",
                    Value = valInBase,
                    Percentage = pct,
                    NormalizedBarWidth = Math.Max(6, pct * 2.2),
                    FormattedValue = CurrencyHelper.FormatAmount(valInBase, BaseCurrency),
                    FormattedPercentage = $"{pct:N1}%",
                    AccentHex = color
                });
            }

            // B. Sector Allocation Chart
            SectorAllocationChart.Clear();
            var sectorGroups = AllInvestments
                .GroupBy(x => string.IsNullOrWhiteSpace(x.Sector) ? "Other" : x.Sector)
                .Select(g => new
                {
                    Sector = g.Key,
                    ValueBase = g.Sum(x => CurrencyHelper.Convert(x.CurrentValue, x.Currency, BaseCurrency, UsdPerEur, InrPerEur))
                })
                .OrderByDescending(x => x.ValueBase)
                .ToList();

            int colorIdx = 0;
            foreach (var sg in sectorGroups)
            {
                double pct = _totalCurrentValueBase > 0
                    ? (double)Math.Round((sg.ValueBase / _totalCurrentValueBase) * 100m, 1)
                    : 0;
                SectorAllocationChart.Add(new ChartDataPoint
                {
                    Label = sg.Sector,
                    Value = sg.ValueBase,
                    Percentage = pct,
                    NormalizedBarWidth = Math.Max(8, pct * 2.1),
                    FormattedValue = CurrencyHelper.FormatAmount(sg.ValueBase, BaseCurrency),
                    FormattedPercentage = $"{pct:N1}%",
                    AccentHex = palette[colorIdx++ % palette.Length]
                });
            }

            // C. Asset Category Allocation Chart
            CategoryAllocationChart.Clear();
            var catGroups = AllInvestments
                .GroupBy(x => string.IsNullOrWhiteSpace(x.Category) ? "Other" : x.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    ValueBase = g.Sum(x => CurrencyHelper.Convert(x.CurrentValue, x.Currency, BaseCurrency, UsdPerEur, InrPerEur))
                })
                .OrderByDescending(x => x.ValueBase)
                .ToList();

            int catIdx = 0;
            foreach (var cg in catGroups)
            {
                double pct = _totalCurrentValueBase > 0
                    ? (double)Math.Round((cg.ValueBase / _totalCurrentValueBase) * 100m, 1)
                    : 0;
                CategoryAllocationChart.Add(new ChartDataPoint
                {
                    Label = cg.Category,
                    Value = cg.ValueBase,
                    Percentage = pct,
                    NormalizedBarWidth = Math.Max(8, pct * 2.1),
                    FormattedValue = CurrencyHelper.FormatAmount(cg.ValueBase, BaseCurrency),
                    FormattedPercentage = $"{pct:N1}%",
                    AccentHex = palette[(catIdx++ + 2) % palette.Length]
                });
            }

            // D. Individual Holding Profit/Loss % Bar Ranking
            HoldingPerformanceChart.Clear();
            var orderedHoldings = AllInvestments.OrderByDescending(x => x.ProfitLossPercentage).ToList();
            double maxAbsPct = orderedHoldings.Count > 0
                ? Math.Max(10.0, (double)orderedHoldings.Max(x => Math.Abs(x.ProfitLossPercentage)))
                : 100.0;

            foreach (var h in orderedHoldings)
            {
                double normWidth = Math.Max(10.0, ((double)Math.Abs(h.ProfitLossPercentage) / maxAbsPct) * 220.0);
                HoldingPerformanceChart.Add(new ChartDataPoint
                {
                    Label = $"{h.TickerCode} · {h.CompanyName}",
                    SubLabel = $"{h.Currency} · {h.FormattedCurrentValue}",
                    Value = h.ProfitLossAmount,
                    Percentage = (double)h.ProfitLossPercentage,
                    NormalizedBarWidth = normWidth,
                    FormattedValue = h.FormattedProfitLossAmount,
                    FormattedPercentage = h.FormattedProfitLossPercentage,
                    AccentHex = h.IsProfit ? "#10B981" : "#F43F5E",
                    IsPositive = h.IsProfit
                });
            }

            // E. Chronological Cumulative Growth Curve (Invested vs Current Value over time)
            GrowthTimelineChart.Clear();
            var chronological = AllInvestments.OrderBy(x => x.InvestmentDate).ThenBy(x => x.Id).ToList();
            decimal runningInvestedBase = 0m;
            decimal runningCurrentBase = 0m;

            foreach (var item in chronological)
            {
                runningInvestedBase += CurrencyHelper.Convert(item.InvestedAmount, item.Currency, BaseCurrency, UsdPerEur, InrPerEur);
                runningCurrentBase += CurrencyHelper.Convert(item.CurrentValue, item.Currency, BaseCurrency, UsdPerEur, InrPerEur);

                GrowthTimelineChart.Add(new ChartDataPoint
                {
                    Label = $"{item.TickerCode} ({item.InvestmentDate:MMM yy})",
                    Value = Math.Round(runningCurrentBase, 0),
                    SecondaryValue = Math.Round(runningInvestedBase, 0),
                    FormattedValue = CurrencyHelper.FormatAmount(Math.Round(runningCurrentBase, 0), BaseCurrency)
                });
            }
        }

        public async Task RefreshLiveExchangeRatesAsync()
        {
            if (IsBusy) return;
            IsBusy = true;
            StatusMessage = "Fetching live EUR / USD / INR exchange rates from ECB feed...";

            try
            {
                var (usd, inr, source) = await _marketService.FetchExchangeRatesAsync();
                UsdPerEur = usd;
                InrPerEur = inr;
                FxRateSource = $"{source} ({DateTime.Now:HH:mm:ss})";
                StatusMessage = $"Exchange rates updated: 1 EUR = ${UsdPerEur:N4} USD | ₹{InrPerEur:N2} INR via {source}.";
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task RefreshLiveMarketQuotesAsync()
        {
            if (IsBusy) return;
            IsBusy = true;
            StatusMessage = "Synchronizing market quotes for active portfolio holdings...";

            try
            {
                RecentMarketQuotes.Clear();
                foreach (var holding in AllInvestments.ToList())
                {
                    var quote = await _marketService.FetchQuoteAsync(holding.TickerCode, holding.Currency, holding.CurrentPricePerUnit);
                    if (quote != null)
                    {
                        quote.CompanyName = holding.CompanyName;
                        RecentMarketQuotes.Add(quote);

                        decimal units = holding.Units > 0 ? holding.Units : 1m;
                        holding.CurrentValue = Math.Round(quote.LatestPrice * units, 2);
                        holding.RecalculateFromCurrentValue();
                        _dbService.SaveInvestment(holding);
                    }
                }

                RecalculatePortfolioSummariesAndCharts();
                StatusMessage = $"Market quotes synchronized for {RecentMarketQuotes.Count} holdings at {DateTime.Now:HH:mm:ss}.";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ExportPortfolioToCsv()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "CSV File (*.csv)|*.csv",
                FileName = $"InvestmentPortfolio_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                Title = "Export Portfolio Database to CSV"
            };

            if (dialog.ShowDialog() == true)
            {
                var sb = new StringBuilder();
                sb.AppendLine("Id,CompanyName,TickerCode,Category,Sector,Currency,InvestedAmount,CurrentValue,Units,ProfitLossAmount,ProfitLossPercentage,DividendReceived,TargetProfitPct,StopLossPct,BrokerPlatform,InvestmentDate,Status,Notes");

                foreach (var r in AllInvestments)
                {
                    sb.AppendLine(string.Join(",",
                        r.Id,
                        EscapeCsv(r.CompanyName),
                        EscapeCsv(r.TickerCode),
                        EscapeCsv(r.Category),
                        EscapeCsv(r.Sector),
                        r.Currency,
                        r.InvestedAmount.ToString(CultureInfo.InvariantCulture),
                        r.CurrentValue.ToString(CultureInfo.InvariantCulture),
                        r.Units.ToString(CultureInfo.InvariantCulture),
                        r.ProfitLossAmount.ToString(CultureInfo.InvariantCulture),
                        r.ProfitLossPercentage.ToString(CultureInfo.InvariantCulture),
                        r.DividendReceived.ToString(CultureInfo.InvariantCulture),
                        r.TargetProfitPercentage?.ToString(CultureInfo.InvariantCulture) ?? "",
                        r.StopLossPercentage?.ToString(CultureInfo.InvariantCulture) ?? "",
                        EscapeCsv(r.BrokerPlatform),
                        r.InvestmentDate.ToString("yyyy-MM-dd"),
                        EscapeCsv(r.Status),
                        EscapeCsv(r.Notes)));
                }

                File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
                StatusMessage = $"Exported {AllInvestments.Count} investment records to '{dialog.FileName}'.";
            }
        }

        private static string EscapeCsv(string? val)
        {
            if (val == null || val.Length == 0) return "";
            if (val.IndexOf(',') >= 0 || val.IndexOf('"') >= 0 || val.IndexOf('\n') >= 0)
                return $"\"{val.Replace("\"", "\"\"")}\"";
            return val;
        }

        private static void ApplyTheme(bool isDark)
        {
            var app = Application.Current;
            if (app == null) return;

            string uriPath = isDark ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml";
            var newTheme = new ResourceDictionary { Source = new Uri(uriPath, UriKind.Relative) };

            if (app.Resources.MergedDictionaries.Count > 0)
                app.Resources.MergedDictionaries[0] = newTheme;
            else
                app.Resources.MergedDictionaries.Add(newTheme);
        }
    }
}
