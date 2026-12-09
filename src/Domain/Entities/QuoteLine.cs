namespace StsServiceDesk.Domain.Entities;

public sealed class QuoteLine
{
    public Guid Id { get; set; }

    public Guid QuoteId { get; set; }

    public Quote Quote { get; set; } = null!;

    public QuoteLineKind Kind { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    /// <summary>Persisted result of QuoteMath.LineTotal. The service is the only writer.</summary>
    public decimal LineTotal { get; set; }

    public int SortOrder { get; set; }
}
