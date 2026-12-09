using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StsServiceDesk.Application.Abstractions;
using StsServiceDesk.Application.Common;
using StsServiceDesk.Application.Exceptions;
using StsServiceDesk.Domain.Quotes;

namespace StsServiceDesk.Application.Quotes;

public sealed class QuoteService : IQuoteService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly TimeProvider _clock;
    private readonly ILogger<QuoteService> _logger;

    public QuoteService(IAppDbContext db, ICurrentUser current, TimeProvider clock, ILogger<QuoteService> logger)
    {
        _db = db;
        _current = current;
        _clock = clock;
        _logger = logger;
    }

    public async Task<PagedResult<QuoteSummary>> ListAsync(QuoteListQuery query, CancellationToken cancellationToken)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100)
        {
            throw new AppValidationException("Page must be at least 1 and page size must be between 1 and 100.");
        }

        var filtered = _db.Quotes.AsNoTracking().AsQueryable();
        if (query.SiteId is Guid siteId)
        {
            filtered = filtered.Where(quote => quote.SiteId == siteId);
        }

        if (query.Status is QuoteStatus status)
        {
            filtered = filtered.Where(quote => quote.Status == status);
        }

        var total = await filtered.CountAsync(cancellationToken);
        var items = await filtered
            .OrderByDescending(quote => quote.UpdatedAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(quote => new QuoteSummary(
                quote.Id,
                quote.QuoteNumber,
                quote.Status,
                quote.SiteId,
                quote.Site.Name,
                quote.WorkOrderId,
                quote.Lines.Sum(line => line.LineTotal),
                quote.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<QuoteSummary>(items, query.Page, query.PageSize, total);
    }

    public async Task<QuoteDetail> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await _db.Quotes
            .AsNoTracking()
            .Where(quote => quote.Id == id)
            .Select(quote => new
            {
                quote.Id,
                quote.QuoteNumber,
                quote.Status,
                quote.SiteId,
                SiteName = quote.Site.Name,
                quote.WorkOrderId,
                quote.Notes,
                Total = quote.Lines.Sum(line => line.LineTotal),
                quote.RowVersion,
                quote.CreatedAt,
                quote.UpdatedAt,
                quote.ApprovedAt,
                quote.SentAt,
                quote.DecidedAt,
                Lines = quote.Lines
                    .OrderBy(line => line.SortOrder)
                    .Select(line => new QuoteLineModel(
                        line.Id,
                        line.Kind,
                        line.Description,
                        line.Quantity,
                        line.UnitPrice,
                        line.LineTotal))
                    .ToList(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            throw new NotFoundException("Quote was not found.");
        }

        return new QuoteDetail(
            row.Id,
            row.QuoteNumber,
            row.Status,
            row.SiteId,
            row.SiteName,
            row.WorkOrderId,
            row.Notes,
            row.Total,
            RowVersions.Format(row.RowVersion),
            row.CreatedAt,
            row.UpdatedAt,
            row.ApprovedAt,
            row.SentAt,
            row.DecidedAt,
            row.Lines,
            Quote.AllowedFrom(row.Status));
    }

    public async Task<QuoteDetail> CreateAsync(CreateQuoteRequest request, CancellationToken cancellationToken)
    {
        await EnsureSiteAndWorkOrderAsync(request.SiteId, request.WorkOrderId, cancellationToken);
        var now = _clock.GetUtcNow();
        var quote = Quote.CreateDraft(
            Guid.NewGuid(),
            NewQuoteNumber(now),
            request.SiteId,
            request.WorkOrderId,
            Clean(request.Notes),
            _current.Id,
            now,
            ToDrafts(request.Lines));

        _db.Quotes.Add(quote);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Quote {QuoteNumber} drafted by {StaffId}", quote.QuoteNumber, _current.Id);
        return await GetAsync(quote.Id, cancellationToken);
    }

    public async Task<QuoteDetail> UpdateDraftAsync(Guid id, UpdateQuoteRequest request, CancellationToken cancellationToken)
    {
        var quote = await TrackedAsync(id, cancellationToken);
        _db.SetOriginalRowVersion(quote, RowVersions.Parse(request.RowVersion));
        quote.Notes = Clean(request.Notes);
        quote.ReplaceLines(ToDrafts(request.Lines));
        await _db.SaveChangesAsync(cancellationToken);
        return await GetAsync(quote.Id, cancellationToken);
    }

    public Task<QuoteDetail> ApproveAsync(Guid id, string rowVersion, CancellationToken cancellationToken) =>
        TransitionAsync(id, rowVersion, static (quote, now) => quote.Approve(now), "approved", cancellationToken);

    public Task<QuoteDetail> SendAsync(Guid id, string rowVersion, CancellationToken cancellationToken) =>
        TransitionAsync(id, rowVersion, static (quote, now) => quote.Send(now), "sent", cancellationToken);

    public Task<QuoteDetail> AcceptAsync(Guid id, string rowVersion, CancellationToken cancellationToken) =>
        TransitionAsync(id, rowVersion, static (quote, now) => quote.Accept(now), "accepted", cancellationToken);

    public Task<QuoteDetail> RejectAsync(Guid id, string rowVersion, CancellationToken cancellationToken) =>
        TransitionAsync(id, rowVersion, static (quote, now) => quote.Reject(now), "rejected", cancellationToken);

    private async Task<QuoteDetail> TransitionAsync(
        Guid id,
        string rowVersion,
        Action<Quote, DateTimeOffset> change,
        string verb,
        CancellationToken cancellationToken)
    {
        var quote = await TrackedAsync(id, cancellationToken);
        _db.SetOriginalRowVersion(quote, RowVersions.Parse(rowVersion));
        change(quote, _clock.GetUtcNow());
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Quote {QuoteNumber} {Verb} by {StaffId}", quote.QuoteNumber, verb, _current.Id);
        return await GetAsync(quote.Id, cancellationToken);
    }

    private async Task<Quote> TrackedAsync(Guid id, CancellationToken cancellationToken)
    {
        // Include is one join. Approve reads Lines.Count, so the lines have to be in memory.
        var quote = await _db.Quotes
            .Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        return quote ?? throw new NotFoundException("Quote was not found.");
    }

    private async Task EnsureSiteAndWorkOrderAsync(Guid siteId, Guid? workOrderId, CancellationToken cancellationToken)
    {
        var siteExists = await _db.Sites.AsNoTracking().AnyAsync(site => site.Id == siteId, cancellationToken);
        if (!siteExists)
        {
            throw new NotFoundException("Site was not found.");
        }

        if (workOrderId is not Guid linkedId)
        {
            return;
        }

        var linkedSiteId = await _db.WorkOrders
            .AsNoTracking()
            .Where(order => order.Id == linkedId)
            .Select(order => (Guid?)order.SiteId)
            .FirstOrDefaultAsync(cancellationToken);
        if (linkedSiteId is null)
        {
            throw new NotFoundException("Work order was not found.");
        }

        if (linkedSiteId != siteId)
        {
            throw new AppValidationException("The work order is for a different site.");
        }
    }

    private static IReadOnlyList<QuoteLineDraft> ToDrafts(IEnumerable<QuoteLineRequest> lines) =>
        lines.Select(line => new QuoteLineDraft(line.Kind, line.Description, line.Quantity, line.UnitPrice)).ToList();

    private static string NewQuoteNumber(DateTimeOffset now) =>
        $"Q-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
