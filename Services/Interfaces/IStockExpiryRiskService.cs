using RepyPharma.Models.Analytics;

namespace RepyPharma.Services.Interfaces;

public interface IStockExpiryRiskService
{
    Task<StockExpiryRisk> GetCurrentAsync(CancellationToken token = default);
}
