using Microsoft.EntityFrameworkCore;
using RepyPharma.Data;
using RepyPharma.Models.Analytics;
using RepyPharma.Services.Interfaces;

namespace RepyPharma.Services.Implementatios;

public sealed class StockExpiryRiskService(IDbContextFactory<AppDbContext> factory, TimeProvider clock) : IStockExpiryRiskService
{
    public async Task<StockExpiryRisk> GetCurrentAsync(CancellationToken token = default)
    {
        var localTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), "America/Sao_Paulo");
        var today = DateOnly.FromDateTime(localTime.DateTime);
        var start = today.AddYears(-1).AddDays(1);
        // A validade é uma data de calendário armazenada à meia-noite UTC pelo importador.
        var firstValidity = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        await using var db = await factory.CreateDbContextAsync(token);
        var consumption = from day in db.DailyConsumptions
                          where day.Date >= start && day.Date <= today
                          group day by day.ItemId into history
                          select new { ItemId = history.Key, Days = history.Count(), Net = history.Sum(d => d.Quantity) };
        var balances = from balance in db.StockBalances
                       where balance.Batch.Validity >= firstValidity
                       group balance by new { balance.ItemId, balance.BatchId, balance.Batch.BatchNumber, balance.Batch.Validity } into lot
                       where lot.Sum(b => b.Quantity) > 0
                       select new { lot.Key.ItemId, lot.Key.BatchNumber, lot.Key.Validity, Stock = lot.Sum(b => b.Quantity) };

        var lots = await (from lot in balances
                          join item in db.Items on lot.ItemId equals item.Id
                          join history in consumption on lot.ItemId equals history.ItemId into histories
                          from history in histories.DefaultIfEmpty()
                          orderby lot.ItemId, lot.Validity, lot.BatchNumber
                          select new { lot.ItemId, item.Code, item.Name, item.Unit, lot.BatchNumber, lot.Validity, lot.Stock,
                              Days = (int?)history.Days ?? 0, Net = (decimal?)history.Net }).ToListAsync(token);

        var risk = new List<StockExpiryRiskLot>();
        foreach (var itemLots in lots.GroupBy(lot => lot.ItemId))
        {
            decimal allocated = 0;
            foreach (var lot in itemLots)
            {
                var expiry = DateOnly.FromDateTime(lot.Validity);
                decimal? projectedUse = null;
                if (lot.Net is decimal net)
                {
                    var remainingDays = expiry.DayNumber - today.DayNumber;
                    var demandThroughExpiry = Math.Max(0m, net) * remainingDays / lot.Days;
                    var use = Math.Clamp(demandThroughExpiry - allocated, 0m, lot.Stock);
                    allocated += use;
                    projectedUse = decimal.Round(use, 3, MidpointRounding.AwayFromZero);
                }
                var atRisk = lot.Stock - projectedUse.GetValueOrDefault();
                if (atRisk > 0)
                    risk.Add(new(lot.Code, lot.Name, lot.Unit, lot.BatchNumber, expiry, lot.Stock, lot.Days,
                        lot.Net, projectedUse, atRisk));
            }
        }
        return new(start, today, risk.OrderBy(lot => lot.Expiry).ThenBy(lot => lot.Code, StringComparer.Ordinal)
            .ThenBy(lot => lot.BatchNumber, StringComparer.Ordinal).ToArray());
    }
}
