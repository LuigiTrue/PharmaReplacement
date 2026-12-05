using RepyPharma.Models.Analytics;

namespace RepyPharma.Services.Interfaces;

public interface IStockTransferQueryService
{
    Task<IReadOnlyList<StockTransferRow>> GetCurrentAsync(CancellationToken token = default);
}
