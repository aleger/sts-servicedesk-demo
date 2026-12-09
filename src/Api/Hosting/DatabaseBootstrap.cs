using Microsoft.EntityFrameworkCore;
using StsServiceDesk.Infrastructure.Persistence;
using StsServiceDesk.Infrastructure.Seeding;

namespace StsServiceDesk.Api.Hosting;

public static class DatabaseBootstrap
{
    public static async Task ApplyAsync(
        IServiceProvider services,
        bool migrate,
        bool seed,
        CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("StsServiceDesk.Database");

        if (migrate)
        {
            logger.LogInformation("Applying EF Core migrations.");
            await db.Database.MigrateAsync(cancellationToken);
        }

        if (seed)
        {
            var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();
            await DemoDataSeeder.SeedAsync(db, clock, logger, cancellationToken);
        }
    }
}
