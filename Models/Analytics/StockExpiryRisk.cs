namespace RepyPharma.Models.Analytics;

public sealed record StockExpiryRisk(DateOnly HistoryStart, DateOnly AsOf, IReadOnlyList<StockExpiryRiskLot> Lots);

public sealed record StockExpiryRiskLot(string Code, string Name, string Unit, string BatchNumber, DateOnly Expiry,
    decimal Stock, int RecordedDays, decimal? NetConsumption, decimal? ProjectedUse, decimal QuantityAtRisk);
