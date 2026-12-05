using RepyPharma.Domain.Entities;
using RepyPharma.Models.Analytics;

namespace RepyPharma.Services.Interfaces;

public interface IExecutiveInventory
{
    Task<InventoryOptions> OptionsAsync(CancellationToken token);
    Task<InventoryPanel> ReadAsync(DateOnly end, int months, int? location, ItemType? category, CancellationToken token);
}
