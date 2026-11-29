using RepyPharma.Data;
using RepyPharma.Domain.Entities;
using RepyPharma.Services.Implementatios;
using Xunit;

namespace RepyPharma.Consumption.Tests;

public class StockExpiryRiskTests(ConsumptionDatabase database) : IClassFixture<ConsumptionDatabase>
{
    // Às 02h UTC ainda é 29/11 em Brasília.
    private static readonly FixedClock Clock = new(new DateTimeOffset(2026, 11, 30, 2, 0, 0, TimeSpan.Zero));
    private static readonly DateOnly Today = new(2026, 11, 29);

    [PostgresFact]
    public async Task StockWithoutConsumptionIsVisibleEvenWithoutAnyImportedMonth()
    {
        await database.ClearAsync();
        await using var db = database.CreateDbContext();
        var item = Product("8000");
        var lot = Lot(item, "A1", Today.AddYears(1));
        Balance(db, lot, "01", 7000);
        Balance(db, lot, "02", 1000);
        Balance(db, Lot(item, "SEM-SALDO", Today.AddDays(7)), "03", 0);
        Balance(db, Lot(item, "VENCIDO", Today.AddDays(-1)), "04", 400);
        Daily(db, item, Today.AddYears(-1), 5000);
        Daily(db, item, Today.AddDays(1), 6000);
        await db.SaveChangesAsync();

        var result = await new StockExpiryRiskService(database, Clock).GetCurrentAsync();
        var risk = Assert.Single(result.Lots);
        Assert.Equal(Today, result.AsOf);
        Assert.Equal(Today.AddYears(-1).AddDays(1), result.HistoryStart);
        Assert.Equal("A1", risk.BatchNumber);
        Assert.Equal(8000m, risk.Stock);
        Assert.Equal(8000m, risk.QuantityAtRisk);
        Assert.Equal(0, risk.RecordedDays);
        Assert.Null(risk.NetConsumption);
        Assert.Null(risk.ProjectedUse);
    }

    [PostgresFact]
    public async Task ForecastUsesObservedDaysAndAllocatesDemandOnceInExpiryOrder()
    {
        await database.ClearAsync();
        await using var db = database.CreateDbContext();
        var item = Product("FEFO");
        var first = Lot(item, "PRIMEIRO", Today.AddDays(1));
        Balance(db, first, "F1", 12);
        Balance(db, first, "F2", -2);
        Balance(db, Lot(item, "COBERTO", Today.AddDays(2)), "F3", 1);
        Balance(db, Lot(item, "ULTIMO", Today.AddDays(3)), "F4", 12);
        Daily(db, item, Today.AddYears(-1).AddDays(1), 10);
        Daily(db, item, Today.AddDays(-15), -1);
        Daily(db, item, Today, 0);

        var other = Product("COBERTO");
        Balance(db, Lot(other, "INTEGRAL", Today.AddDays(2)), "F5", 6);
        Daily(db, other, Today, 3);
        await db.SaveChangesAsync();

        var result = await new StockExpiryRiskService(database, Clock).GetCurrentAsync();
        Assert.Collection(result.Lots, firstRisk =>
        {
            Assert.Equal("PRIMEIRO", firstRisk.BatchNumber);
            Assert.Equal(10m, firstRisk.Stock);
            Assert.Equal(3, firstRisk.RecordedDays);
            Assert.Equal(9m, firstRisk.NetConsumption);
            Assert.Equal(3m, firstRisk.ProjectedUse);
            Assert.Equal(7m, firstRisk.QuantityAtRisk);
        }, lastRisk =>
        {
            Assert.Equal("ULTIMO", lastRisk.BatchNumber);
            Assert.Equal(5m, lastRisk.ProjectedUse);
            Assert.Equal(7m, lastRisk.QuantityAtRisk);
        });
    }

    [PostgresFact]
    public async Task RecordedZeroAndNetReturnsHaveZeroProjectedUseAndKeepTheirObservedTotal()
    {
        await database.ClearAsync();
        await using var db = database.CreateDbContext();
        foreach (var (code, quantity) in new[] { ("ZERO", 0m), ("DEV", -2.5m) })
        {
            var item = Product(code);
            Balance(db, Lot(item, code, Today), code, 4.125m);
            Daily(db, item, Today.AddDays(-2), quantity);
        }
        await db.SaveChangesAsync();

        var result = await new StockExpiryRiskService(database, Clock).GetCurrentAsync();
        Assert.Equal(new decimal?[] { -2.5m, 0m }, result.Lots.Select(lot => lot.NetConsumption));
        Assert.All(result.Lots, lot =>
        {
            Assert.Equal(1, lot.RecordedDays);
            Assert.Equal(0m, lot.ProjectedUse);
            Assert.Equal(4.125m, lot.QuantityAtRisk);
        });
    }

    private static Item Product(string code) => new() { Code = code, Name = code, Unit = "UN", CreatedAt = Clock.GetUtcNow().UtcDateTime };
    private static Batch Lot(Item item, string number, DateOnly date) => new() { Item = item, BatchNumber = number,
        Validity = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), CreatedAt = Clock.GetUtcNow().UtcDateTime };
    private static void Balance(AppDbContext db, Batch lot, string location, decimal quantity) =>
        db.StockBalances.Add(new() { Item = lot.Item, Batch = lot, Location = new() { Code = location, Name = location },
            Quantity = quantity, UpdatedAt = Clock.GetUtcNow().UtcDateTime });
    private static void Daily(AppDbContext db, Item item, DateOnly date, decimal quantity) =>
        db.DailyConsumptions.Add(new() { Item = item, Date = date, Quantity = quantity });
}
