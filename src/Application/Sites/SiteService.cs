using Microsoft.EntityFrameworkCore;
using StsServiceDesk.Application.Abstractions;
using StsServiceDesk.Application.Exceptions;

namespace StsServiceDesk.Application.Sites;

public sealed class SiteService : ISiteService
{
    private readonly IAppDbContext _db;

    public SiteService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<SiteSummary>> ListAsync(CancellationToken cancellationToken)
    {
        return await _db.Sites
            .AsNoTracking()
            .OrderBy(site => site.Name)
            .Select(site => new SiteSummary(site.Id, site.Name, site.City, site.State))
            .ToListAsync(cancellationToken);
    }

    public async Task<SiteSummary> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var site = await _db.Sites
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new SiteSummary(item.Id, item.Name, item.City, item.State))
            .FirstOrDefaultAsync(cancellationToken);

        return site ?? throw new NotFoundException("Site was not found.");
    }

    public async Task<IReadOnlyList<EquipmentSummary>> ListEquipmentAsync(Guid siteId, CancellationToken cancellationToken)
    {
        var siteExists = await _db.Sites.AsNoTracking().AnyAsync(site => site.Id == siteId, cancellationToken);
        if (!siteExists)
        {
            throw new NotFoundException("Site was not found.");
        }

        return await _db.Equipment
            .AsNoTracking()
            .Where(item => item.SiteId == siteId)
            .OrderBy(item => item.Type)
            .ThenBy(item => item.Model)
            .Select(item => new EquipmentSummary(
                item.Id,
                item.SiteId,
                item.Type,
                item.Manufacturer,
                item.Model,
                item.SerialNumber,
                item.InstallDate))
            .ToListAsync(cancellationToken);
    }
}
