using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using StsServiceDesk.Application.Security;
using StsServiceDesk.Domain;
using StsServiceDesk.Domain.Entities;
using StsServiceDesk.Domain.Quotes;
using StsServiceDesk.Infrastructure.Persistence;

namespace StsServiceDesk.Infrastructure.Seeding;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(
        AppDbContext db,
        TimeProvider clock,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        if (await db.Sites.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Demo seed skipped because sites already exist.");
            return;
        }

        var now = clock.GetUtcNow();
        var passwordHash = Pbkdf2PasswordHasher.Hash(DemoAccounts.Password);

        db.StaffMembers.AddRange(
            Staff(DemoIds.AlexRivera, DemoAccounts.TechnicianEmail, DemoAccounts.TechnicianName, UserRole.Technician, passwordHash),
            Staff(DemoIds.JordanHale, DemoAccounts.CoordinatorEmail, DemoAccounts.CoordinatorName, UserRole.Coordinator, passwordHash),
            Staff(DemoIds.MorganEllis, DemoAccounts.ManagerEmail, DemoAccounts.ManagerName, UserRole.Manager, passwordHash));

        db.Sites.AddRange(
            Site(DemoIds.Rivergate, "Rivergate Cinema", "Omaha", "NE", now),
            Site(DemoIds.Lakeside, "Lakeside Picture House", "Lincoln", "NE", now),
            Site(DemoIds.PrairieLantern, "Prairie Lantern Theater", "Des Moines", "IA", now),
            Site(DemoIds.CedarAndMain, "Cedar & Main Cinema", "Kansas City", "MO", now));

        db.Equipment.AddRange(
            Equipment(DemoIds.RivergateProjector, DemoIds.Rivergate, EquipmentType.DigitalProjector, "LumenForge", "LF-2200", "LF2200-4418", new DateOnly(2019, 4, 12)),
            Equipment(DemoIds.RivergateSound, DemoIds.Rivergate, EquipmentType.SoundProcessor, "Harmonia Audio", "HA-800", "HA800-1902", new DateOnly(2019, 4, 12)),
            Equipment(DemoIds.RivergateScreen, DemoIds.Rivergate, EquipmentType.Screen, "Horizon Screen Co.", "HS-60", "HS60-7741", new DateOnly(2018, 11, 3)),
            Equipment(DemoIds.LakesideProjector, DemoIds.Lakeside, EquipmentType.DigitalProjector, "LumenForge", "LF-1800", "LF1800-2280", new DateOnly(2021, 6, 18)),
            Equipment(DemoIds.LakesideSound, DemoIds.Lakeside, EquipmentType.SoundProcessor, "Harmonia Audio", "HA-640", "HA640-8831", new DateOnly(2021, 6, 18)),
            Equipment(DemoIds.PrairieScreen, DemoIds.PrairieLantern, EquipmentType.Screen, "Horizon Screen Co.", "HS-40", "HS40-5520", new DateOnly(2017, 2, 9)),
            Equipment(DemoIds.CedarProjector, DemoIds.CedarAndMain, EquipmentType.DigitalProjector, "LumenForge", "LF-2200", "LF2200-9904", new DateOnly(2022, 9, 1)));

        var lampJob = new WorkOrder
        {
            Id = Guid.Parse("cccccccc-0000-0000-0000-000000000001"),
            SiteId = DemoIds.Rivergate,
            EquipmentId = DemoIds.RivergateProjector,
            Title = "Lamp flicker during trailers",
            Notes = "House manager reports a flicker in the last ten minutes of the trailer pack.",
            Priority = WorkOrderPriority.High,
            Status = WorkOrderStatus.Open,
            CreatedByStaffId = DemoIds.JordanHale,
            CreatedAt = now.AddDays(-2),
            UpdatedAt = now.AddDays(-2),
        };
        var soundJob = new WorkOrder
        {
            Id = Guid.Parse("cccccccc-0000-0000-0000-000000000002"),
            SiteId = DemoIds.Lakeside,
            EquipmentId = DemoIds.LakesideSound,
            Title = "Surround dropouts on the left wall",
            Notes = "Scheduled before the Friday show.",
            Priority = WorkOrderPriority.Normal,
            Status = WorkOrderStatus.Scheduled,
            AssignedTechnicianId = DemoIds.AlexRivera,
            ScheduledFor = now.AddDays(1),
            CreatedByStaffId = DemoIds.JordanHale,
            CreatedAt = now.AddDays(-1),
            UpdatedAt = now.AddHours(-5),
        };
        var screenJob = new WorkOrder
        {
            Id = Guid.Parse("cccccccc-0000-0000-0000-000000000003"),
            SiteId = DemoIds.PrairieLantern,
            EquipmentId = DemoIds.PrairieScreen,
            Title = "Screen tear along the bottom masking",
            Priority = WorkOrderPriority.Urgent,
            Status = WorkOrderStatus.InProgress,
            AssignedTechnicianId = DemoIds.AlexRivera,
            CreatedByStaffId = DemoIds.MorganEllis,
            CreatedAt = now.AddDays(-3),
            UpdatedAt = now.AddHours(-2),
        };
        var closedJob = new WorkOrder
        {
            Id = Guid.Parse("cccccccc-0000-0000-0000-000000000004"),
            SiteId = DemoIds.CedarAndMain,
            EquipmentId = DemoIds.CedarProjector,
            Title = "Replace air filter",
            Priority = WorkOrderPriority.Low,
            Status = WorkOrderStatus.Completed,
            AssignedTechnicianId = DemoIds.AlexRivera,
            CreatedByStaffId = DemoIds.JordanHale,
            CreatedAt = now.AddDays(-20),
            UpdatedAt = now.AddDays(-18),
        };
        db.WorkOrders.AddRange(lampJob, soundJob, screenJob, closedJob);

        var draft = Quote.CreateDraft(
            Guid.Parse("dddddddd-0000-0000-0000-000000000001"),
            "Q-2026-0001",
            DemoIds.Rivergate,
            lampJob.Id,
            "Lamp kit plus the labor to swap it before Friday.",
            DemoIds.JordanHale,
            now.AddDays(-1),
            [
                new QuoteLineDraft(QuoteLineKind.Part, "LumenForge lamp kit LF-2200", 1, 840.00m),
                new QuoteLineDraft(QuoteLineKind.Labor, "Booth technician, on site", 2, 95.00m),
            ]);
        var approved = Quote.CreateDraft(
            Guid.Parse("dddddddd-0000-0000-0000-000000000002"),
            "Q-2026-0002",
            DemoIds.Lakeside,
            soundJob.Id,
            "Amplifier module for the left surround chain.",
            DemoIds.JordanHale,
            now.AddDays(-4),
            [new QuoteLineDraft(QuoteLineKind.Part, "Harmonia HA-640 output module", 1, 1260.00m)]);
        approved.Approve(now.AddDays(-3));

        var sent = Quote.CreateDraft(
            Guid.Parse("dddddddd-0000-0000-0000-000000000003"),
            "Q-2026-0003",
            DemoIds.PrairieLantern,
            screenJob.Id,
            "Replacement screen panel.",
            DemoIds.MorganEllis,
            now.AddDays(-6),
            [new QuoteLineDraft(QuoteLineKind.Part, "Horizon HS-40 panel", 1, 2100.00m)]);
        sent.Approve(now.AddDays(-5));
        sent.Send(now.AddDays(-4));

        db.Quotes.AddRange(draft, approved, sent);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded fictional theaters, staff, work orders, and quotes.");
    }

    private static StaffMember Staff(Guid id, string email, string name, UserRole role, string passwordHash) =>
        new()
        {
            Id = id,
            Email = email,
            DisplayName = name,
            Role = role,
            PasswordHash = passwordHash,
        };

    private static Site Site(Guid id, string name, string city, string state, DateTimeOffset createdAt) =>
        new()
        {
            Id = id,
            Name = name,
            City = city,
            State = state,
            CreatedAt = createdAt,
        };

    private static Equipment Equipment(
        Guid id,
        Guid siteId,
        EquipmentType type,
        string manufacturer,
        string model,
        string serial,
        DateOnly installed) =>
        new()
        {
            Id = id,
            SiteId = siteId,
            Type = type,
            Manufacturer = manufacturer,
            Model = model,
            SerialNumber = serial,
            InstallDate = installed,
        };
}
