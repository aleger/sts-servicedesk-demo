namespace StsServiceDesk.Domain.Entities;

/// <summary>A fictional theater. Required navigations are filled by EF Core, hence null!.</summary>
public sealed class Site
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();

    public ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();

    public ICollection<Quote> Quotes { get; set; } = new List<Quote>();
}
