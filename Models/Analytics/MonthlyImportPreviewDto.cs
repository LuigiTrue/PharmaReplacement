namespace RepyPharma.Models.Analytics;

public sealed record MonthlyImportProductDto(string ProductCode, string Description,
    decimal? TotalQuantity = null, decimal? AverageDailyConsumption = null,
    decimal? UnitPurchasePrice = null, bool WillCreateItem = false);

public sealed record MonthlyImportPreviewDto
{
    public Guid ValidationId { get; init; }
    public DateOnly ReferenceMonth { get; init; }
    public string SourceFileName { get; init; } = "";
    public DateTimeOffset ExpiresAt { get; init; }
    public IReadOnlyList<MonthlyImportProductDto> Products { get; init; } = [];
    public IReadOnlyList<ConsumptionImportIssueDto> Issues { get; init; } = [];
    public bool CanConfirm { get; init; }
}
