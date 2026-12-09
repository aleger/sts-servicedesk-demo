using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StsServiceDesk.Infrastructure.Persistence;

/// <summary>
/// Used only by <c>dotnet ef</c>. Runtime uses ConnectionStrings__Default.
/// The password comes from MSSQL_SA_PASSWORD or from the gitignored .env that <c>make db</c> writes.
/// <c>migrations add</c> does not open a connection, so a missing password still builds the model.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var password = Environment.GetEnvironmentVariable("MSSQL_SA_PASSWORD") ?? ReadPasswordFromDotEnv();
        var connectionString = password is null
            ? "Server=localhost,1433;Database=StsServiceDesk;TrustServerCertificate=True;Encrypt=True"
            : $"Server=localhost,1433;Database=StsServiceDesk;User Id=sa;Password={password};TrustServerCertificate=True;Encrypt=True";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new AppDbContext(options);
    }

    private static string? ReadPasswordFromDotEnv()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory is not null)
        {
            var path = Path.Combine(directory.FullName, ".env");
            if (File.Exists(path))
            {
                foreach (var line in File.ReadAllLines(path))
                {
                    const string prefix = "MSSQL_SA_PASSWORD=";
                    if (line.StartsWith(prefix, StringComparison.Ordinal) && line.Length > prefix.Length)
                    {
                        return line[prefix.Length..].Trim();
                    }
                }
            }

            directory = directory.Parent;
        }

        return null;
    }
}
