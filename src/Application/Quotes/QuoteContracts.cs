using System.ComponentModel.DataAnnotations;
using StsServiceDesk.Application.Common;

namespace StsServiceDesk.Application.Quotes;

public sealed class QuoteListQuery
{
    public Guid? SiteId { get; set; }

    public QuoteStatus? Status { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}

public sealed class QuoteLineRequest
{
    [Required]
    [EnumDataType(typeof(QuoteLineKind))]
    public QuoteLineKind Kind { get; set; }

    [Required]
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "100000")]
    public decimal Quantity { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal UnitPrice { get; set; }
}

public sealed class CreateQuoteRequest
{
    [Required]
    public Guid SiteId { get; set; }

    public Guid? WorkOrderId { get; set; }

    [MaxLength(4000)]
    public string? Notes { get; set; }

    [Required]
    [MinLength(1)]
    public List<QuoteLineRequest> Lines { get; set; } = [];
}

public sealed class UpdateQuoteRequest
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Notes { get; set; }

    [Required]
    [MinLength(1)]
    public List<QuoteLineRequest> Lines { get; set; } = [];
}

public sealed class RowVersionRequest
{
    [Required]
    public string RowVersion { get; set; } = string.Empty;
}

public sealed record QuoteLineModel(
    Guid Id,
    QuoteLineKind Kind,
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record QuoteSummary(
    Guid Id,
    string QuoteNumber,
    QuoteStatus Status,
    Guid SiteId,
    string SiteName,
    Guid? WorkOrderId,
    decimal Total,
    DateTimeOffset UpdatedAt);

public sealed record QuoteDetail(
    Guid Id,
    string QuoteNumber,
    QuoteStatus Status,
    Guid SiteId,
    string SiteName,
    Guid? WorkOrderId,
    string? Notes,
    decimal Total,
    string RowVersion,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? SentAt,
    DateTimeOffset? DecidedAt,
    IReadOnlyList<QuoteLineModel> Lines,
    IReadOnlyList<QuoteStatus> AllowedTransitions);

public interface IQuoteService
{
    Task<PagedResult<QuoteSummary>> ListAsync(QuoteListQuery query, CancellationToken cancellationToken);

    Task<QuoteDetail> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<QuoteDetail> CreateAsync(CreateQuoteRequest request, CancellationToken cancellationToken);

    Task<QuoteDetail> UpdateDraftAsync(Guid id, UpdateQuoteRequest request, CancellationToken cancellationToken);

    Task<QuoteDetail> ApproveAsync(Guid id, string rowVersion, CancellationToken cancellationToken);

    Task<QuoteDetail> SendAsync(Guid id, string rowVersion, CancellationToken cancellationToken);

    Task<QuoteDetail> AcceptAsync(Guid id, string rowVersion, CancellationToken cancellationToken);

    Task<QuoteDetail> RejectAsync(Guid id, string rowVersion, CancellationToken cancellationToken);
}
