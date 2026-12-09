using Microsoft.EntityFrameworkCore;
using StsServiceDesk.Application.Abstractions;
using StsServiceDesk.Domain.Entities;

namespace StsServiceDesk.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Site> Sites => Set<Site>();

    public DbSet<Equipment> Equipment => Set<Equipment>();

    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    public DbSet<Quote> Quotes => Set<Quote>();

    public DbSet<QuoteLine> QuoteLines => Set<QuoteLine>();

    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();

    public void SetOriginalRowVersion(Quote quote, byte[] rowVersion)
    {
        Entry(quote).Property(item => item.RowVersion).OriginalValue = rowVersion;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureSite(modelBuilder);
        ConfigureEquipment(modelBuilder);
        ConfigureStaff(modelBuilder);
        ConfigureWorkOrder(modelBuilder);
        ConfigureQuote(modelBuilder);
        ConfigureQuoteLine(modelBuilder);
    }

    private static void ConfigureSite(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Site>();
        entity.ToTable("Sites");
        entity.Property(site => site.Name).HasMaxLength(120).IsRequired();
        entity.Property(site => site.City).HasMaxLength(80).IsRequired();
        entity.Property(site => site.State).HasMaxLength(2).IsRequired();
    }

    private static void ConfigureEquipment(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Equipment>();
        entity.ToTable("Equipment");
        entity.Property(item => item.Manufacturer).HasMaxLength(80).IsRequired();
        entity.Property(item => item.Model).HasMaxLength(80).IsRequired();
        entity.Property(item => item.SerialNumber).HasMaxLength(80).IsRequired();
        entity.HasIndex(item => new { item.Manufacturer, item.SerialNumber }).IsUnique();
        entity.HasOne(item => item.Site)
            .WithMany(site => site.Equipment)
            .HasForeignKey(item => item.SiteId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureStaff(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<StaffMember>();
        entity.ToTable("StaffMembers");
        entity.Property(member => member.Email).HasMaxLength(200).IsRequired();
        entity.Property(member => member.DisplayName).HasMaxLength(120).IsRequired();
        entity.Property(member => member.PasswordHash).HasMaxLength(500).IsRequired();
        entity.HasIndex(member => member.Email).IsUnique();
    }

    private static void ConfigureWorkOrder(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<WorkOrder>();
        entity.ToTable("WorkOrders");
        entity.Property(order => order.Title).HasMaxLength(120).IsRequired();
        entity.Property(order => order.Notes).HasMaxLength(4000);

        // The dispatch board filters by theater and status. One composite index matches that
        // predicate so the list stays a seek as the table grows, instead of scanning every row.
        entity.HasIndex(order => new { order.SiteId, order.Status })
            .HasDatabaseName("IX_WorkOrders_SiteId_Status");

        // Technicians only see their own jobs. This is the "my work" filter.
        entity.HasIndex(order => order.AssignedTechnicianId)
            .HasDatabaseName("IX_WorkOrders_AssignedTechnicianId");

        entity.HasOne(order => order.Site)
            .WithMany(site => site.WorkOrders)
            .HasForeignKey(order => order.SiteId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(order => order.Equipment)
            .WithMany()
            .HasForeignKey(order => order.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Two foreign keys point at staff. Both are configured so EF does not guess a shadow relationship.
        entity.HasOne(order => order.AssignedTechnician)
            .WithMany()
            .HasForeignKey(order => order.AssignedTechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne<StaffMember>()
            .WithMany()
            .HasForeignKey(order => order.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureQuote(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Quote>();
        entity.ToTable("Quotes");
        entity.Property(quote => quote.QuoteNumber).HasMaxLength(40).IsRequired();
        entity.Property(quote => quote.Notes).HasMaxLength(4000);
        entity.Property(quote => quote.RowVersion).IsRowVersion();
        entity.HasIndex(quote => quote.QuoteNumber).IsUnique();

        // Quote lists are filtered the same way as the work-order board.
        entity.HasIndex(quote => new { quote.SiteId, quote.Status })
            .HasDatabaseName("IX_Quotes_SiteId_Status");

        entity.HasOne(quote => quote.Site)
            .WithMany(site => site.Quotes)
            .HasForeignKey(quote => quote.SiteId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(quote => quote.WorkOrder)
            .WithMany()
            .HasForeignKey(quote => quote.WorkOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne<StaffMember>()
            .WithMany()
            .HasForeignKey(quote => quote.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    private static void ConfigureQuoteLine(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<QuoteLine>();
        entity.ToTable("QuoteLines");
        entity.Property(line => line.Description).HasMaxLength(200).IsRequired();
        entity.Property(line => line.Quantity).HasPrecision(9, 2);
        entity.Property(line => line.UnitPrice).HasPrecision(12, 2);
        // Stored so a list can SUM the column. QuoteMath is the only writer.
        entity.Property(line => line.LineTotal).HasPrecision(14, 2);
        entity.HasOne(line => line.Quote)
            .WithMany(quote => quote.Lines)
            .HasForeignKey(line => line.QuoteId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
