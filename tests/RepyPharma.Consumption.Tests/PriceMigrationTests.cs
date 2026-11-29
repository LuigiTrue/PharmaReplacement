using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RepyPharma.Domain.Entities;
using Xunit;

namespace RepyPharma.Consumption.Tests;

public class PriceMigrationTests(ConsumptionDatabase database) : IClassFixture<ConsumptionDatabase>
{
    [PostgresFact]
    public async Task MigrationPreservesLegacyConsumptionAndCopiesMonthlyPricesIncludingNull()
    {
        // This fixture owns a randomly named test database; never the configured application database.
        await using var db = database.CreateDbContext();
        await db.Database.EnsureDeletedAsync();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261124221329_EnableConsumptionCsvPersistence");
        var item = new Item { Code = "migration-test", Name = "Preserved item", Unit = "UN", CreatedAt = DateTime.UtcNow };
        db.Items.Add(item);
        await db.SaveChangesAsync();
        db.MonthlyConsumptions.AddRange(
            new() { ItemId = item.Id, Year = 2026, Month = 8, TotalQuantity = 31, AverageDailyConsumption = 1, RecordedDays = 31, IsComplete = true, UnitPurchasePrice = 1.234567m },
            new() { ItemId = item.Id, Year = 2026, Month = 9, TotalQuantity = -30, AverageDailyConsumption = -1, RecordedDays = 30, IsComplete = true, UnitPurchasePrice = null });
        db.DailyConsumptions.Add(new() { ItemId = item.Id, Date = new(2026, 8, 1), Quantity = 1 });
        await db.SaveChangesAsync();
        await migrator.MigrateAsync();
        Assert.False(db.Database.HasPendingModelChanges());
        var prices = await db.MonthlyItemPrices.OrderBy(p => p.ReferenceMonth).ToArrayAsync();
        Assert.Equal(2, prices.Length);
        Assert.Equal(1.234567m, prices[0].UnitPurchasePrice);
        Assert.Null(prices[1].UnitPurchasePrice);
        Assert.All(prices, p => Assert.Equal(item.Code, p.ProductCode));
        Assert.Single(await db.Items.ToArrayAsync());
        Assert.Single(await db.DailyConsumptions.ToArrayAsync());
        Assert.Equal(2, await db.MonthlyConsumptions.CountAsync());
        Assert.Empty(await db.FinancialImports.ToArrayAsync());
        await migrator.MigrateAsync("20261124221329_EnableConsumptionCsvPersistence");
        Assert.Equal(1.234567m, (await db.MonthlyConsumptions.AsNoTracking().SingleAsync(m => m.Month == 8)).UnitPurchasePrice);
        Assert.Single(await db.DailyConsumptions.AsNoTracking().ToArrayAsync());
    }
}
