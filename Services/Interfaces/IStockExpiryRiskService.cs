using RepyPharma.Models.Analytics;

namespace RepyPharma.Services.Interfaces;

public interface IStockExpiryRiskService
{
    Task<ExpiryHorizon> GetHorizonAsync(RepyPharma.Domain.Entities.ItemType? category, CancellationToken token = default);
    Task<StockExpiryRisk> GetCurrentAsync(CancellationToken token = default);
}
