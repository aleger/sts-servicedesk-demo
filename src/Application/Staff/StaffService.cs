using Microsoft.EntityFrameworkCore;
using StsServiceDesk.Application.Abstractions;

namespace StsServiceDesk.Application.Staff;

public sealed class StaffService : IStaffService
{
    private readonly IAppDbContext _db;

    public StaffService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<StaffSummary>> ListAsync(CancellationToken cancellationToken)
    {
        // The projection lists the columns we are willing to show. The password hash is not one of them.
        return await _db.StaffMembers
            .AsNoTracking()
            .OrderBy(member => member.DisplayName)
            .Select(member => new StaffSummary(member.Id, member.DisplayName, member.Email, member.Role))
            .ToListAsync(cancellationToken);
    }
}
