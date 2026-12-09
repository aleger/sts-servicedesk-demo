using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StsServiceDesk.Infrastructure.Persistence;

/// <summary>
/// Used only by <c>dotnet ef migrations add</c>. The connection string is not read at runtime;
/// the API reads ConnectionStrings__Default. This placeholder lets the tool build the model
/// on a machine that has no database running.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public const string DesignTimeConnectionString =
        "Server=localhost,1433;Database=StsServiceDesk;User Id=sa;Password=Dev_Only_NotForProd_2026!;TrustServerCertificate=True;Encrypt=True";

    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(DesignTimeConnectionString)
            .Options;
        return new AppDbContext(options);
    }
}
