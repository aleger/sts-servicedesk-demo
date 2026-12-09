namespace StsServiceDesk.Application.Staff;

public sealed record StaffSummary(Guid Id, string DisplayName, string Email, UserRole Role);

public interface IStaffService
{
    Task<IReadOnlyList<StaffSummary>> ListAsync(CancellationToken cancellationToken);
}
