using InvestmentApp.Models;

namespace InvestmentApp.Services
{
    public interface IDatabaseService
    {
        string DatabasePath { get; }
        void Initialize();
        List<InvestmentRecord> GetAllInvestments();
        int SaveInvestment(InvestmentRecord record);
        void DeleteInvestment(int id);
        string? GetSetting(string key, string? defaultValue = null);
        void SaveSetting(string key, string value);
        void SeedSampleDataIfEmpty();
    }
}
