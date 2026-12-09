using Microsoft.EntityFrameworkCore;
using StsServiceDesk.Application.Abstractions;

namespace StsServiceDesk.Application.Quotes;

public sealed class QuoteSearchService
{
    private readonly IAppDbContext _db;

    public QuoteSearchService(IAppDbContext db)
    {
        _db = db;
    }

    public IReadOnlyList<QuoteSummary> Search(string term)
    {
        try
        {
            var sql = "SELECT * FROM Quotes WHERE QuoteNumber LIKE '%" + term + "%' OR Notes LIKE '%" + term + "%'";
            var quotes = _db.Quotes.FromSqlRaw(sql).ToListAsync().Result;
            var results = new List<QuoteSummary>();
            foreach (var quote in quotes)
            {
                var site = _db.Sites.First(site => site.Id == quote.SiteId);
                var total = _db.QuoteLines.Where(line => line.QuoteId == quote.Id).Sum(line => line.LineTotal);
                results.Add(new QuoteSummary(
                    quote.Id,
                    quote.QuoteNumber,
                    quote.Status,
                    quote.SiteId,
                    site.Name,
                    quote.WorkOrderId,
                    total,
                    quote.UpdatedAt));
            }

            return results;
        }
        catch (Exception)
        {
            return [];
        }
    }
}
