using Microsoft.EntityFrameworkCore;

namespace StsServiceDesk.Application.Abstractions;

/// <summary>
/// The unit of work. Application services query through this interface so they can be
/// tested and so the API project is the only place that chooses SQL Server.
/// Scoped lifetime: one context per HTTP request, same as the DbContext EF registers.
/// </summary>
public interface IAppDbContext
{
    DbSet<Site> Sites { get; }

    DbSet<Equipment> Equipment { get; }

    DbSet<WorkOrder> WorkOrders { get; }

    DbSet<Quote> Quotes { get; }

    DbSet<QuoteLine> QuoteLines { get; }

    DbSet<StaffMember> StaffMembers { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Optimistic concurrency: the WHERE clause on the next update must match the
    /// rowversion the caller read, not whatever was just loaded.
    /// </summary>
    void SetOriginalRowVersion(Quote quote, byte[] rowVersion);
}
