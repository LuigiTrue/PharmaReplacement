using Microsoft.EntityFrameworkCore;
using RepyPharma.Data;

namespace RepyPharma.Services.Implementatios;

internal sealed class InventoryCosts
{
    private sealed record Cost(string Code, DateOnly Month, decimal Price, bool Financial);
    private readonly ILookup<string, Cost> _costs;
    private InventoryCosts(ILookup<string, Cost> costs) => _costs = costs;

    public decimal? UnitPrice(string code, DateOnly month, decimal? millilitersPerPackage) =>
        _costs[code].FirstOrDefault(c => c.Month <= month)?.Price / (millilitersPerPackage ?? 1m);

    public static async Task<InventoryCosts> ReadAsync(AppDbContext db, string[] codes, DateOnly through, CancellationToken token)
    {
        var end = new DateOnly(through.Year, through.Month, 1);
        var receipts = db.StockEntries.Where(e => e.DocumentTypeCode == "1" && e.InvoiceNumber != null &&
            e.InvoiceNumber.Trim() != "" && e.EntryDate <= through);
        var financial = await db.MonthlyItemPrices.Where(p => codes.Contains(p.ProductCode) && p.ReferenceMonth <= end &&
                p.ReferenceMonth == p.ReportMonth && p.UnitPurchasePrice > 0)
            .Select(p => new Cost(p.ProductCode, p.ReferenceMonth, p.UnitPurchasePrice!.Value, true)).ToListAsync(token);
        var entries = await receipts.Where(e => codes.Contains(e.Item.Code) && e.UnitPrice > 0 && e.Quantity > 0)
            .GroupBy(e => new { e.Item.Code, e.EntryDate.Year, e.EntryDate.Month })
            .Select(g => new Cost(g.Key.Code, new DateOnly(g.Key.Year, g.Key.Month, 1),
                g.Sum(e => e.Quantity * e.UnitPrice) / g.Sum(e => e.Quantity), false)).ToListAsync(token);
        return new InventoryCosts(financial.Concat(entries).OrderByDescending(c => c.Month).ThenByDescending(c => c.Financial).ToLookup(c => c.Code));
    }
}
