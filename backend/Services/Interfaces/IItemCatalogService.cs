using RepyPharma.Models;

namespace RepyPharma.Services.Interfaces;

public interface IItemCatalogService
{
    bool CanEdit { get; }
    Task<CatalogLocation[]> LocationsAsync();
    Task<CatalogMatch[]> SearchAsync(string term, int? location = null);
    Task<ItemCatalogForm?> ReadAsync(int id);
    Task SaveAsync(ItemCatalogForm form);
}
