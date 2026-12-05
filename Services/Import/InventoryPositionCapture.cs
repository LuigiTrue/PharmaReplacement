using Microsoft.EntityFrameworkCore;
using RepyPharma.Data;

namespace RepyPharma.Services.Import;

internal static class InventoryPositionCapture
{
    // Called inside the stock import transaction, after saving all balances and taking the catalog lock.
    public static async Task RecordAsync(AppDbContext db, DateTime utc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"));
        var month = new DateOnly(local.Year, local.Month, 1);
        await db.Set<Domain.Entities.InventoryPosition>().Where(p => p.Month == month).ExecuteDeleteAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO inventory_positions ("Month", "ItemId", "LocationId", "CapturedAt", "Quantity")
            SELECT {month}, "ItemId", "LocationId", {utc}, SUM("Quantity")
            FROM stock_balances GROUP BY "ItemId", "LocationId"
            """);
    }
}
