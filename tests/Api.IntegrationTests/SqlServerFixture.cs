using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using StsServiceDesk.Api.Hosting;
using Testcontainers.MsSql;

namespace StsServiceDesk.Api.IntegrationTests;

public sealed class SqlServerFixture : IAsyncLifetime
{
    private MsSqlContainer? _container;

    public ServiceDeskApiFactory Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
        await _container.StartAsync();

        Factory = new ServiceDeskApiFactory(_container.GetConnectionString());
        await DatabaseBootstrap.ApplyAsync(Factory.Services, migrate: true, seed: true, CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

public sealed class ServiceDeskApiFactory : WebApplicationFactory<Program>
{
    public const string SigningKey = "integration-test-signing-key-not-a-secret-0123456789";

    private readonly string _connectionString;

    public ServiceDeskApiFactory(string connectionString)
    {
        _connectionString = connectionString;

        // CreateBuilder reads configuration before WebApplicationFactory can append a source,
        // and appsettings.json stores an empty connection string. Environment variables are
        // how Cloud Run configures the process, and they override that JSON.
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", connectionString);
        Environment.SetEnvironmentVariable("Jwt__SigningKey", SigningKey);
        Environment.SetEnvironmentVariable("Jwt__Issuer", "sts-servicedesk-demo");
        Environment.SetEnvironmentVariable("Jwt__Audience", "sts-servicedesk-demo");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
    }
}

public static class IntegrationTest
{
    public const string Collection = "sqlserver";
}

[CollectionDefinition(IntegrationTest.Collection)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
}
