namespace StsServiceDesk.Domain.Quotes;

/// <summary>A line the caller wants on a draft, before the entity prices it.</summary>
public sealed record QuoteLineDraft(QuoteLineKind Kind, string Description, decimal Quantity, decimal UnitPrice);
