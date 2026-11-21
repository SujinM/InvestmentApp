using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using InvestmentApp.Models;

namespace InvestmentApp.Services
{
    /// <summary>
    /// Portable local relational database service powered by .NET Framework 4.8.1 System.Data (DataSet/DataTable).
    /// Stores data in a standalone portable database file (Database\InvestPro_Database.xml) that can be copied
    /// directly to another machine or opened/exported at runtime from the UI.
    /// </summary>
    public class SqliteDatabaseService : IDatabaseService
    {
        private readonly DataSet _dataSet;
        private readonly object _syncLock = new object();
        private readonly string _pointerFilePath;
        public string DatabasePath { get; private set; }

        public SqliteDatabaseService()
        {
            _dataSet = new DataSet("InvestmentDatabase");

            string appDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "InvestmentPortfolioPro");
            Directory.CreateDirectory(appDataFolder);
            _pointerFilePath = Path.Combine(appDataFolder, "active_db_path.txt");

            DatabasePath = ResolveDefaultDatabasePath(appDataFolder);
        }

        private string ResolveDefaultDatabasePath(string appDataFolder)
        {
            // 1. Check if user previously selected a custom portable database file
            if (File.Exists(_pointerFilePath))
            {
                try
                {
                    string savedPath = File.ReadAllText(_pointerFilePath).Trim();
                    if (!string.IsNullOrWhiteSpace(savedPath) && File.Exists(savedPath))
                    {
                        return savedPath;
                    }
                }
                catch
                {
                }
            }

            // 2. Default to a standalone "Database\InvestPro_Database.xml" folder right next to InvestmentApp.exe
            // so the user can see and copy the separate DB file directly from the application folder.
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string localDbFolder = Path.Combine(exeDir, "Database");
                Directory.CreateDirectory(localDbFolder);

                string localDbFile = Path.Combine(localDbFolder, "InvestPro_Database.xml");

                // Migrate existing data from AppData if localDbFile doesn't exist yet
                string legacyAppDataDb = Path.Combine(appDataFolder, "investments_db.xml");
                if (!File.Exists(localDbFile) && File.Exists(legacyAppDataDb))
                {
                    File.Copy(legacyAppDataDb, localDbFile, overwrite: true);
                }

                return localDbFile;
            }
            catch
            {
                // Fallback to AppData if installed in a write-protected directory
                return Path.Combine(appDataFolder, "InvestPro_Database.xml");
            }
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

                string? dir = Path.GetDirectoryName(DatabasePath);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);

                if (File.Exists(DatabasePath))
                {
                    try
                    {
                        _dataSet.ReadXml(DatabasePath, XmlReadMode.IgnoreSchema);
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
                        PersistToDisk();
                    }
                }
                else
                {
                    PersistToDisk();
                }
            }
        }

        public void SwitchDatabaseFile(string newFilePath)
        {
            if (string.IsNullOrWhiteSpace(newFilePath))
                return;

            lock (_syncLock)
            {
                DatabasePath = newFilePath;
                try
                {
                    File.WriteAllText(_pointerFilePath, newFilePath);
                }
                catch
                {
                }

                Initialize();
                SeedSampleDataIfEmpty();
            }
        }

        public void ExportDatabaseCopy(string destinationPath)
        {
            if (string.IsNullOrWhiteSpace(destinationPath))
                return;

            lock (_syncLock)
            {
                PersistToDisk();
                string? dir = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);

                File.Copy(DatabasePath, destinationPath, overwrite: true);
            }
        }

        private void PersistToDisk()
        {
            string? dir = Path.GetDirectoryName(DatabasePath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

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
                        Sector = Convert.ToString(row["Sector"]) ?? "Technology & Software",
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
                    CompanyName = "Rheinmetall AG",
                    TickerCode = "RHM.DE",
                    Category = "Stock / Equity",
                    Sector = "Aerospace & Defence",
                    Currency = CurrencyType.EUR,
                    InvestedAmount = 5200.00m,
                    CurrentValue = 6968.00m,
                    Units = 10m,
                    DividendReceived = 85.00m,
                    TargetProfitPercentage = 45m,
                    StopLossPercentage = -10m,
                    BrokerPlatform = "Trade Republic",
                    InvestmentDate = DateTime.Today.AddMonths(-9),
                    Status = "Active",
                    Notes = "European defence & aerospace systems leader."
                },
                new InvestmentRecord
                {
                    CompanyName = "SAP SE",
                    TickerCode = "SAP.DE",
                    Category = "Stock / Equity",
                    Sector = "Technology & Software",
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
                    Sector = "Semiconductors & AI",
                    Currency = CurrencyType.EUR,
                    InvestedAmount = 4200.00m,
                    CurrentValue = 4914.00m,
                    Units = 6m,
                    DividendReceived = 45.00m,
                    TargetProfitPercentage = 30m,
                    StopLossPercentage = -12m,
                    BrokerPlatform = "Trade Republic",
                    InvestmentDate = DateTime.Today.AddMonths(-6),
                    Status = "Active",
                    Notes = "EUV lithography monopoly long-term compounder."
                },
                new InvestmentRecord
                {
                    CompanyName = "NVIDIA Corporation",
                    TickerCode = "NVDA",
                    Category = "Stock / Equity",
                    Sector = "Semiconductors & AI",
                    Currency = CurrencyType.USD,
                    InvestedAmount = 6000.00m,
                    CurrentValue = 8640.00m,
                    Units = 65m,
                    DividendReceived = 18.00m,
                    TargetProfitPercentage = 50m,
                    StopLossPercentage = -15m,
                    BrokerPlatform = "eToro",
                    InvestmentDate = DateTime.Today.AddMonths(-10),
                    Status = "Active",
                    Notes = "AI data center accelerator leader."
                },
                new InvestmentRecord
                {
                    CompanyName = "Lockheed Martin Corp.",
                    TickerCode = "LMT",
                    Category = "Stock / Equity",
                    Sector = "Aerospace & Defence",
                    Currency = CurrencyType.USD,
                    InvestedAmount = 4500.00m,
                    CurrentValue = 5130.00m,
                    Units = 10m,
                    DividendReceived = 126.00m,
                    TargetProfitPercentage = 25m,
                    StopLossPercentage = -10m,
                    BrokerPlatform = "eToro",
                    InvestmentDate = DateTime.Today.AddMonths(-5),
                    Status = "Active",
                    Notes = "Global aerospace, defence & space systems contractor."
                },
                new InvestmentRecord
                {
                    CompanyName = "Tata Power Company Ltd",
                    TickerCode = "TATAPOWER.NS",
                    Category = "Stock / Equity",
                    Sector = "Power & Utilities",
                    Currency = CurrencyType.INR,
                    InvestedAmount = 220000.00m,
                    CurrentValue = 268400.00m,
                    Units = 550m,
                    DividendReceived = 2100.00m,
                    TargetProfitPercentage = 35m,
                    StopLossPercentage = -8m,
                    BrokerPlatform = "Upstox",
                    InvestmentDate = DateTime.Today.AddMonths(-9),
                    Status = "Active",
                    Notes = "Integrated power generation, EV charging & solar grid leader."
                },
                new InvestmentRecord
                {
                    CompanyName = "Hindustan Aeronautics Ltd",
                    TickerCode = "HAL.NS",
                    Category = "Stock / Equity",
                    Sector = "Aerospace & Defence",
                    Currency = CurrencyType.INR,
                    InvestedAmount = 190000.00m,
                    CurrentValue = 237500.00m,
                    Units = 50m,
                    DividendReceived = 1750.00m,
                    TargetProfitPercentage = 40m,
                    StopLossPercentage = -10m,
                    BrokerPlatform = "Upstox",
                    InvestmentDate = DateTime.Today.AddMonths(-7),
                    Status = "Active",
                    Notes = "Indian aerospace & defence aviation manufacturing compounder."
                },
                new InvestmentRecord
                {
                    CompanyName = "Tata Consultancy Services",
                    TickerCode = "TCS.NS",
                    Category = "Stock / Equity",
                    Sector = "Technology & Software",
                    Currency = CurrencyType.INR,
                    InvestedAmount = 180000.00m,
                    CurrentValue = 169200.00m,
                    Units = 45m,
                    DividendReceived = 3200.00m,
                    TargetProfitPercentage = 20m,
                    StopLossPercentage = -10m,
                    BrokerPlatform = "Upstox",
                    InvestmentDate = DateTime.Today.AddMonths(-4),
                    Status = "Active",
                    Notes = "IT services dividend compounder; accumulating on pullback."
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
