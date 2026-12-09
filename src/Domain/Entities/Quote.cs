using StsServiceDesk.Domain.Quotes;

namespace StsServiceDesk.Domain.Entities;

/// <summary>
/// A price offered to a theater. Status changes only through Approve, Send, Accept, and Reject.
/// The setter on <see cref="Status"/> is private so a service cannot assign a status the graph forbids.
/// EF Core can still populate it when reading a row.
/// </summary>
public sealed class Quote
{
    private static readonly IReadOnlyDictionary<QuoteStatus, QuoteStatus[]> Allowed =
        new Dictionary<QuoteStatus, QuoteStatus[]>
        {
            [QuoteStatus.Draft] = [QuoteStatus.Approved],
            [QuoteStatus.Approved] = [QuoteStatus.Sent],
            [QuoteStatus.Sent] = [QuoteStatus.Accepted, QuoteStatus.Rejected],
            [QuoteStatus.Accepted] = [],
            [QuoteStatus.Rejected] = [],
        };

    public Guid Id { get; set; }

    public string QuoteNumber { get; set; } = string.Empty;

    public Guid SiteId { get; set; }

    public Site Site { get; set; } = null!;

    public Guid? WorkOrderId { get; set; }

    public WorkOrder? WorkOrder { get; set; }

    public QuoteStatus Status { get; private set; } = QuoteStatus.Draft;

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? ApprovedAt { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    public Guid CreatedByStaffId { get; set; }

    /// <summary>
    /// SQL Server rowversion. EF Core compares this on update so two people
    /// cannot silently overwrite the same quote.
    /// </summary>
    public byte[] RowVersion { get; set; } = null!;

    public ICollection<QuoteLine> Lines { get; set; } = new List<QuoteLine>();

    public decimal Total => QuoteMath.Sum(Lines.Select(line => line.LineTotal));

    public static IReadOnlyList<QuoteStatus> AllowedFrom(QuoteStatus status) =>
        Allowed.TryGetValue(status, out var next) ? next : [];

    public static Quote CreateDraft(
        Guid id,
        string quoteNumber,
        Guid siteId,
        Guid? workOrderId,
        string? notes,
        Guid createdByStaffId,
        DateTimeOffset utcNow,
        IReadOnlyList<QuoteLineDraft> lines)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(quoteNumber);
        var quote = new Quote
        {
            Id = id,
            QuoteNumber = quoteNumber,
            SiteId = siteId,
            WorkOrderId = workOrderId,
            Notes = notes,
            CreatedByStaffId = createdByStaffId,
            Status = QuoteStatus.Draft,
            CreatedAt = utcNow,
            UpdatedAt = utcNow,
        };
        quote.ReplaceLines(lines);
        return quote;
    }

    public void ReplaceLines(IReadOnlyList<QuoteLineDraft> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (Status != QuoteStatus.Draft)
        {
            throw new InvalidQuoteTransitionException("Only a draft quote can be edited.");
        }

        Lines.Clear();
        var sortOrder = 0;
        foreach (var line in lines)
        {
            Lines.Add(new QuoteLine
            {
                Id = Guid.NewGuid(),
                QuoteId = Id,
                Kind = line.Kind,
                Description = line.Description.Trim(),
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                LineTotal = QuoteMath.LineTotal(line.Quantity, line.UnitPrice),
                SortOrder = sortOrder++,
            });
        }
    }

    /// <summary>
    /// Draft -> Approved. A manager is allowed to call this; the policy check is at the endpoint.
    /// Quote expiration is specified in docs/specs/0002-quote-expiration.md and is not enforced yet.
    /// That change adds its check here, after the status check and before Status is assigned.
    /// </summary>
    public void Approve(DateTimeOffset utcNow)
    {
        EnsureCanMoveTo(QuoteStatus.Approved);
        if (Lines.Count == 0)
        {
            throw new InvalidQuoteTransitionException("Add at least one line before approving a quote.");
        }

        Status = QuoteStatus.Approved;
        ApprovedAt = utcNow;
        UpdatedAt = utcNow;
    }

    public void Send(DateTimeOffset utcNow)
    {
        EnsureCanMoveTo(QuoteStatus.Sent);
        Status = QuoteStatus.Sent;
        SentAt = utcNow;
        UpdatedAt = utcNow;
    }

    public void Accept(DateTimeOffset utcNow)
    {
        EnsureCanMoveTo(QuoteStatus.Accepted);
        Status = QuoteStatus.Accepted;
        DecidedAt = utcNow;
        UpdatedAt = utcNow;
    }

    public void Reject(DateTimeOffset utcNow)
    {
        EnsureCanMoveTo(QuoteStatus.Rejected);
        Status = QuoteStatus.Rejected;
        DecidedAt = utcNow;
        UpdatedAt = utcNow;
    }

    private void EnsureCanMoveTo(QuoteStatus next)
    {
        if (!Allowed.TryGetValue(Status, out var options) || !options.Contains(next))
        {
            throw new InvalidQuoteTransitionException($"Cannot move a quote from {Status} to {next}.");
        }
    }
}
