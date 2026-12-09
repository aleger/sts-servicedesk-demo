namespace StsServiceDesk.Application.Sites;

public sealed record SiteSummary(Guid Id, string Name, string City, string State);

public sealed record EquipmentSummary(
    Guid Id,
    Guid SiteId,
    EquipmentType Type,
    string Manufacturer,
    string Model,
    string SerialNumber,
    DateOnly InstallDate);

public interface ISiteService
{
    Task<IReadOnlyList<SiteSummary>> ListAsync(CancellationToken cancellationToken);

    Task<SiteSummary> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<EquipmentSummary>> ListEquipmentAsync(Guid siteId, CancellationToken cancellationToken);
}
