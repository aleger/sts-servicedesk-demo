namespace StsServiceDesk.Domain.Entities;

public sealed class Equipment
{
    public Guid Id { get; set; }

    public Guid SiteId { get; set; }

    public Site Site { get; set; } = null!;

    public EquipmentType Type { get; set; }

    public string Manufacturer { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string SerialNumber { get; set; } = string.Empty;

    public DateOnly InstallDate { get; set; }
}
