using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using InvestmentApp.Models;

namespace InvestmentApp.Services
{
    /// <summary>
    /// Local relational database service powered by 100% built-in .NET Framework 4.8.1 System.Data (DataSet/DataTable).
    /// Requires zero unsigned third-party NuGet DLLs, ensuring full compatibility with Windows Smart App Control / WDAC.
    /// </summary>
    public class SqliteDatabaseService : IDatabaseService
    {
        private readonly DataSet _dataSet;
        private readonly object _syncLock = new object();
        public string DatabasePath { get; }

        public SqliteDatabaseService()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string folder = Path.Combine(appData, "InvestmentPortfolioPro");
            Directory.CreateDirectory(folder);

            DatabasePath = Path.Combine(folder, "investments_db.xml");
            _dataSet = new DataSet("InvestmentDatabase");
        }

        public void Initialize()
        {
            lock (_syncLock)
            {
                _dataSet.Clear();
                _dataSet.Tables.Clear();

                // Build schema
                var invTable = new DataTable("Investments");
                var idCol = invTable.Columns.Add("Id", typeof(int));
                idCol.AutoIncrement = true;
                idCol.AutoIncrementSeed = 1;
                idCol.AutoIncrementStep = 1;
                invTable.PrimaryKey = new[] { idCol };

                invTable.Columns.Add("CompanyName", typeof(string));
                invTable.Columns.Add("TickerCode", typeof(string));
                invTable.Columns.Add("Category", typeof(string));
                invTable.Columns.Add("Sector", typeof(string));
                invTable.Columns.Add("Currency", typeof(string));
                invTable.Columns.Add("InvestedAmount", typeof(decimal));
                invTable.Columns.Add("CurrentValue", typeof(decimal));
                invTable.Columns.Add("Units", typeof(decimal));
                invTable.Columns.Add("ProfitLossPercentage", typeof(decimal));
                invTable.Columns.Add("ProfitLossAmount", typeof(decimal));
                invTable.Columns.Add("DividendReceived", typeof(decimal));
                invTable.Columns.Add("TargetProfitPercentage", typeof(decimal));
                invTable.Columns.Add("StopLossPercentage", typeof(decimal));
                invTable.Columns.Add("BrokerPlatform", typeof(string));
                invTable.Columns.Add("InvestmentDate", typeof(DateTime));
                invTable.Columns.Add("LastUpdated", typeof(DateTime));
                invTable.Columns.Add("Status", typeof(string));
                invTable.Columns.Add("Notes", typeof(string));

                var settingsTable = new DataTable("AppSettings");
                var keyCol = settingsTable.Columns.Add("Key", typeof(string));
                settingsTable.Columns.Add("Value", typeof(string));
                settingsTable.PrimaryKey = new[] { keyCol };

                _dataSet.Tables.Add(invTable);
                _dataSet.Tables.Add(settingsTable);

                if (File.Exists(DatabasePath))
                {
                    try
                    {
                        _dataSet.ReadXml(DatabasePath, XmlReadMode.IgnoreSchema);
                        // Ensure AutoIncrement seed is above max existing ID
                        if (invTable.Rows.Count > 0)
                        {
                            int maxId = 0;
                            foreach (DataRow r in invTable.Rows)
                            {
                                int curId = Convert.ToInt32(r["Id"]);
                                if (curId > maxId) maxId = curId;
                            }
                            idCol.AutoIncrementSeed = maxId + 1;
                        }
                    }
                    catch
                    {
                        // If corrupted file, start fresh and save
                        PersistToDisk();
                    }
                }
                else
                {
                    PersistToDisk();
                }
            }
        }

        private void PersistToDisk()
        {
            string tempFile = DatabasePath + ".tmp";
            _dataSet.WriteXml(tempFile, XmlWriteMode.WriteSchema);
            if (File.Exists(DatabasePath))
                File.Delete(DatabasePath);
            File.Move(tempFile, DatabasePath);
        }

        public List<InvestmentRecord> GetAllInvestments()
        {
            lock (_syncLock)
            {
                var list = new List<InvestmentRecord>();
                var table = _dataSet.Tables["Investments"];
                if (table == null) return list;

                foreach (DataRow row in table.Rows)
                {
                    var rec = new InvestmentRecord
                    {
                        Id = Convert.ToInt32(row["Id"]),
                        CompanyName = Convert.ToString(row["CompanyName"]) ?? string.Empty,
                        TickerCode = Convert.ToString(row["TickerCode"]) ?? string.Empty,
                        Category = Convert.ToString(row["Category"]) ?? "Stock / Equity",
                        Sector = Convert.ToString(row["Sector"]) ?? "Technology",
                        Currency = Enum.TryParse<CurrencyType>(Convert.ToString(row["Currency"]), true, out var curr)
                            ? curr
                            : CurrencyType.EUR,
                        InvestedAmount = row["InvestedAmount"] != DBNull.Value ? Convert.ToDecimal(row["InvestedAmount"]) : 0m,
                        CurrentValue = row["CurrentValue"] != DBNull.Value ? Convert.ToDecimal(row["CurrentValue"]) : 0m,
                        Units = row["Units"] != DBNull.Value ? Convert.ToDecimal(row["Units"]) : 1m,
                        ProfitLossPercentage = row["ProfitLossPercentage"] != DBNull.Value ? Convert.ToDecimal(row["ProfitLossPercentage"]) : 0m,
                        ProfitLossAmount = row["ProfitLossAmount"] != DBNull.Value ? Convert.ToDecimal(row["ProfitLossAmount"]) : 0m,
                        DividendReceived = row["DividendReceived"] != DBNull.Value ? Convert.ToDecimal(row["DividendReceived"]) : 0m,
                        TargetProfitPercentage = row["TargetProfitPercentage"] != DBNull.Value ? Convert.ToDecimal(row["TargetProfitPercentage"]) : (decimal?)null,
                        StopLossPercentage = row["StopLossPercentage"] != DBNull.Value ? Convert.ToDecimal(row["StopLossPercentage"]) : (decimal?)null,
                        BrokerPlatform = row["BrokerPlatform"] != DBNull.Value ? Convert.ToString(row["BrokerPlatform"]) ?? string.Empty : string.Empty,
                        InvestmentDate = row["InvestmentDate"] != DBNull.Value ? Convert.ToDateTime(row["InvestmentDate"]) : DateTime.Today,
                        LastUpdated = row["LastUpdated"] != DBNull.Value ? Convert.ToDateTime(row["LastUpdated"]) : DateTime.Now,
                        Status = row["Status"] != DBNull.Value ? Convert.ToString(row["Status"]) ?? "Active" : "Active",
                        Notes = row["Notes"] != DBNull.Value ? Convert.ToString(row["Notes"]) ?? string.Empty : string.Empty
                    };
                    list.Add(rec);
                }

                return list
                    .OrderByDescending(x => x.InvestmentDate)
                    .ThenByDescending(x => x.Id)
                    .ToList();
            }
        }

        public int SaveInvestment(InvestmentRecord record)
        {
            lock (_syncLock)
            {
                record.LastUpdated = DateTime.Now;
                var table = _dataSet.Tables["Investments"]!;
                DataRow? row = null;

                if (record.Id > 0)
                {
                    row = table.Rows.Find(record.Id);
                }

                bool isNew = row == null;
                if (isNew)
                {
                    row = table.NewRow();
                }

                row!["CompanyName"] = record.CompanyName.Trim();
                row["TickerCode"] = record.TickerCode.Trim().ToUpperInvariant();
                row["Category"] = record.Category;
                row["Sector"] = record.Sector;
                row["Currency"] = record.Currency.ToString();
                row["InvestedAmount"] = record.InvestedAmount;
                row["CurrentValue"] = record.CurrentValue;
                row["Units"] = record.Units;
                row["ProfitLossPercentage"] = record.ProfitLossPercentage;
                row["ProfitLossAmount"] = record.ProfitLossAmount;
                row["DividendReceived"] = record.DividendReceived;
                row["TargetProfitPercentage"] = record.TargetProfitPercentage.HasValue ? (object)record.TargetProfitPercentage.Value : DBNull.Value;
                row["StopLossPercentage"] = record.StopLossPercentage.HasValue ? (object)record.StopLossPercentage.Value : DBNull.Value;
                row["BrokerPlatform"] = record.BrokerPlatform ?? string.Empty;
                row["InvestmentDate"] = record.InvestmentDate;
                row["LastUpdated"] = record.LastUpdated;
                row["Status"] = string.IsNullOrWhiteSpace(record.Status) ? "Active" : record.Status;
                row["Notes"] = record.Notes ?? string.Empty;

                if (isNew)
                {
                    table.Rows.Add(row);
                    record.Id = Convert.ToInt32(row["Id"]);
                }

                PersistToDisk();
                return record.Id;
            }
        }

        public void DeleteInvestment(int id)
        {
            lock (_syncLock)
            {
                var table = _dataSet.Tables["Investments"];
                var row = table?.Rows.Find(id);
                if (row != null)
                {
                    table!.Rows.Remove(row);
                    PersistToDisk();
                }
            }
        }

        public string? GetSetting(string key, string? defaultValue = null)
        {
            lock (_syncLock)
            {
                var table = _dataSet.Tables["AppSettings"];
                var row = table?.Rows.Find(key);
                return row != null ? Convert.ToString(row["Value"]) : defaultValue;
            }
        }

        public void SaveSetting(string key, string value)
        {
            lock (_syncLock)
            {
                var table = _dataSet.Tables["AppSettings"]!;
                var row = table.Rows.Find(key);
                if (row == null)
                {
                    row = table.NewRow();
                    row["Key"] = key;
                    row["Value"] = value;
                    table.Rows.Add(row);
                }
                else
                {
                    row["Value"] = value;
                }
                PersistToDisk();
            }
        }

        public void SeedSampleDataIfEmpty()
        {
            lock (_syncLock)
            {
                var table = _dataSet.Tables["Investments"];
                if (table != null && table.Rows.Count > 0)
                    return;
            }

            var samples = new List<InvestmentRecord>
            {
                new InvestmentRecord
                {
                    CompanyName = "SAP SE",
                    TickerCode = "SAP.DE",
                    Category = "Stock / Equity",
                    Sector = "Technology",
                    Currency = CurrencyType.EUR,
                    InvestedAmount = 5400.00m,
                    CurrentValue = 6858.00m,
                    Units = 36m,
                    DividendReceived = 115.00m,
                    TargetProfitPercentage = 35m,
                    StopLossPercentage = -10m,
                    BrokerPlatform = "Trade Republic",
                    InvestmentDate = DateTime.Today.AddMonths(-8),
                    Status = "Active",
                    Notes = "Core European enterprise cloud & AI ERP position."
                },
                new InvestmentRecord
                {
                    CompanyName = "ASML Holding N.V.",
                    TickerCode = "ASML.AS",
                    Category = "Stock / Equity",
                    Sector = "Semiconductors",
                    Currency = CurrencyType.EUR,
                    InvestedAmount = 4200.00m,
                    CurrentValue = 4914.00m,
                    Units = 6m,
                    DividendReceived = 45.00m,
                    TargetProfitPercentage = 30m,
                    StopLossPercentage = -12m,
                    BrokerPlatform = "DEGIRO",
                    InvestmentDate = DateTime.Today.AddMonths(-6),
                    Status = "Active",
                    Notes = "EUV lithography monopoly long-term compounder."
                },
                new InvestmentRecord
                {
                    CompanyName = "NVIDIA Corporation",
                    TickerCode = "NVDA",
                    Category = "Stock / Equity",
                    Sector = "Technology",
                    Currency = CurrencyType.USD,
                    InvestedAmount = 6000.00m,
                    CurrentValue = 8640.00m,
                    Units = 65m,
                    DividendReceived = 18.00m,
                    TargetProfitPercentage = 50m,
                    StopLossPercentage = -15m,
                    BrokerPlatform = "Interactive Brokers",
                    InvestmentDate = DateTime.Today.AddMonths(-10),
                    Status = "Active",
                    Notes = "AI data center accelerator leader."
                },
                new InvestmentRecord
                {
                    CompanyName = "Apple Inc.",
                    TickerCode = "AAPL",
                    Category = "Stock / Equity",
                    Sector = "Technology",
                    Currency = CurrencyType.USD,
                    InvestedAmount = 4500.00m,
                    CurrentValue = 4275.00m,
                    Units = 20m,
                    DividendReceived = 38.00m,
                    TargetProfitPercentage = 25m,
                    StopLossPercentage = -10m,
                    BrokerPlatform = "Interactive Brokers",
                    InvestmentDate = DateTime.Today.AddMonths(-3),
                    Status = "Active",
                    Notes = "Consumer hardware ecosystem; temporary dip."
                },
                new InvestmentRecord
                {
                    CompanyName = "Reliance Industries Ltd",
                    TickerCode = "RELIANCE.NS",
                    Category = "Stock / Equity",
                    Sector = "Energy & Telecom",
                    Currency = CurrencyType.INR,
                    InvestedAmount = 250000.00m,
                    CurrentValue = 296250.00m,
                    Units = 100m,
                    DividendReceived = 1800.00m,
                    TargetProfitPercentage = 30m,
                    StopLossPercentage = -8m,
                    BrokerPlatform = "Zerodha Kite",
                    InvestmentDate = DateTime.Today.AddMonths(-9),
                    Status = "Active",
                    Notes = "Diversified Indian conglomerate (Jio + Retail + New Energy)."
                },
                new InvestmentRecord
                {
                    CompanyName = "Tata Consultancy Services",
                    TickerCode = "TCS.NS",
                    Category = "Stock / Equity",
                    Sector = "Technology",
                    Currency = CurrencyType.INR,
                    InvestedAmount = 180000.00m,
                    CurrentValue = 169200.00m,
                    Units = 45m,
                    DividendReceived = 3200.00m,
                    TargetProfitPercentage = 20m,
                    StopLossPercentage = -10m,
                    BrokerPlatform = "Zerodha Kite",
                    InvestmentDate = DateTime.Today.AddMonths(-4),
                    Status = "Active",
                    Notes = "IT services dividend compounder; accumulating on pullback."
                },
                new InvestmentRecord
                {
                    CompanyName = "Vanguard FTSE All-World UCITS ETF",
                    TickerCode = "VWCE.DE",
                    Category = "ETF / Index",
                    Sector = "Global Diversified",
                    Currency = CurrencyType.EUR,
                    InvestedAmount = 8000.00m,
                    CurrentValue = 9160.00m,
                    Units = 75m,
                    DividendReceived = 0m,
                    TargetProfitPercentage = 100m,
                    StopLossPercentage = -20m,
                    BrokerPlatform = "Trade Republic",
                    InvestmentDate = DateTime.Today.AddMonths(-12),
                    Status = "Active",
                    Notes = "Accumulating core global equity index ETF."
                }
            };

            foreach (var sample in samples)
            {
                sample.RecalculateFromCurrentValue();
                SaveInvestment(sample);
            }
        }
    }
}
