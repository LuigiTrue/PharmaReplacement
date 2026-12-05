namespace RepyPharma.Domain.Entities;

public sealed class InventoryPosition
{
    public DateOnly Month { get; set; }
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public int LocationId { get; set; }
    public DateTime CapturedAt { get; set; }
    public decimal Quantity { get; set; }
}
