using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using StsServiceDesk.Api.Auth;
using StsServiceDesk.Api.Exceptions;
using StsServiceDesk.Api.Hosting;
using StsServiceDesk.Application.Abstractions;
using StsServiceDesk.Application.Auth;
using StsServiceDesk.Application.Quotes;
using StsServiceDesk.Application.Sites;
using StsServiceDesk.Application.Staff;
using StsServiceDesk.Application.WorkOrders;
using StsServiceDesk.Domain;
using StsServiceDesk.Infrastructure.Persistence;

// Cloud Run sets PORT. Local launchSettings and docker-compose set it too.
// Kestrel must listen there or the platform's health check never connects.
var builder = WebApplication.CreateBuilder(args);
var port = builder.Configuration["PORT"];
if (string.IsNullOrWhiteSpace(port))
{
    port = "8080";
}

builder.WebHost.UseUrls($"http://+:{port}");

// Readable text locally. One JSON object per line everywhere else, which Cloud Logging splits into fields.
if (!builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole(options =>
    {
        options.IncludeScopes = true;
        options.JsonWriterOptions = new JsonWriterOptions { Indented = false };
    });
}

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:Default is empty. Set ConnectionStrings__Default, or run with the Development environment.");
}

var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var signingKey = jwtSection["SigningKey"];
var servingHttp = !args.Contains("--migrate") && !args.Contains("--seed");
if (string.IsNullOrWhiteSpace(signingKey) || signingKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:SigningKey must be at least 32 characters. Set it with user-secrets or Jwt__SigningKey.");
}

// The placeholder ships in appsettings so a clone runs. It must not serve traffic anywhere else.
if (servingHttp
    && !builder.Environment.IsDevelopment()
    && signingKey == DevJwt.PlaceholderSigningKey)
{
    throw new InvalidOperationException(
        "Refusing to start: Jwt:SigningKey is the dev placeholder. Set Jwt__SigningKey from the environment.");
}

builder.Services.Configure<JwtOptions>(jwtSection);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// URL versions (/api/v1/...) so a later demo can add v2 beside v1 without breaking this client.
builder.Services.AddApiVersioning(options =>
    {
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    })
    .AddMvc()
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    })
    .AddOpenApi();

// Scoped: one context per request. AddDbContext registers that lifetime; do not change it to singleton.
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(connectionString, sql =>
        sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(2), errorNumbersToAdd: null));
});
builder.Services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());

// Singleton clock. Domain methods take the instant as an argument; they do not read DateTime.Now.
builder.Services.AddSingleton(TimeProvider.System);

// Transient: no per-request state, and it does not depend on the DbContext.
builder.Services.AddTransient<IDemoTokenIssuer, JwtDemoTokenIssuer>();

// Scoped, same lifetime as the DbContext they use. A singleton here would be a captive dependency.
builder.Services.AddScoped<IDemoAuthService, DemoAuthService>();
builder.Services.AddScoped<ISiteService, SiteService>();
builder.Services.AddScoped<IStaffService, StaffService>();
builder.Services.AddScoped<IWorkOrderService, WorkOrderService>();
builder.Services.AddScoped<IQuoteService, QuoteService>();
builder.Services.AddScoped<QuoteSearchService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Leave claim names as we wrote them ("role", "sub"). The legacy map renames "role"
        // and policies then fail closed with 403 for a token we just issued.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            RoleClaimType = "role",
            NameClaimType = "name",
            ClockSkew = TimeSpan.FromMinutes(1),
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.CoordinatorOrManager, policy =>
        policy.RequireRole(nameof(UserRole.Coordinator), nameof(UserRole.Manager)));
    options.AddPolicy(Policies.ManagerOnly, policy =>
        policy.RequireRole(nameof(UserRole.Manager)));
});

// Liveness is this process. Readiness is this process plus SQL Server, tagged "ready".
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("sql", tags: ["ready"]);

// Spare for a browser that calls the API directly. The Vite dev server proxies /api, so day-to-day does not need CORS.
builder.Services.AddCors(options =>
{
    options.AddPolicy("ViteDev", policy =>
        policy.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod());
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Cloud Run is the proxy, and it is not in Kestrel's default trusted network list.
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

if (args.Contains("--migrate") || args.Contains("--seed"))
{
    await DatabaseBootstrap.ApplyAsync(
        app.Services,
        migrate: true,
        seed: args.Contains("--seed"),
        CancellationToken.None);
    return;
}

// Development only, and only when the flag is on. Production ignores the flag so a boot cannot migrate.
if (app.Environment.IsDevelopment())
{
    var migrate = app.Configuration.GetValue("Database:ApplyMigrationsOnStartup", false);
    var seed = app.Configuration.GetValue("Database:SeedDemoData", false);
    if (migrate || seed)
    {
        await DatabaseBootstrap.ApplyAsync(app.Services, migrate, seed, CancellationToken.None);
    }
}

// Outermost, so anything below can throw and the client still gets ProblemDetails.
app.UseExceptionHandler();

// Before anything that builds a URL. Cloud Run terminates TLS and sends X-Forwarded-Proto.
// There is no HTTPS redirect here: the container port is plain HTTP, and a redirect would break the platform health check.
app.UseForwardedHeaders();

// The React build is files in wwwroot. Serve them before authentication so the login page does not require a token.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.UseCors("ViteDev");
}

// Identify the caller, then decide what they may do. The reverse order cannot see a user.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Left on in this demo so Scalar is available in the interview. A customer API would limit this to Development.
app.MapOpenApi().WithDocumentPerVersion();
app.MapScalarApiReference(options =>
{
    var descriptions = app.DescribeApiVersions();
    for (var index = 0; index < descriptions.Count; index++)
    {
        var description = descriptions[index];
        options.AddDocument(description.GroupName, description.GroupName, isDefault: index == descriptions.Count - 1);
    }
});

app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false,
});
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready"),
});

// Client-side routes such as /quotes/123 are not files. /api and /health that miss a route stay JSON 404s.
app.MapFallback(async (HttpContext context, CancellationToken cancellationToken) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/api")
        || path.StartsWithSegments("/health")
        || path.StartsWithSegments("/openapi")
        || path.StartsWithSegments("/scalar"))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Not found",
            Detail = "No endpoint matches this URL.",
        }, cancellationToken);
        return;
    }

    var indexPath = Path.Combine(app.Environment.WebRootPath ?? "wwwroot", "index.html");
    if (!File.Exists(indexPath))
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await context.Response.WriteAsync(
            "The web app has not been built. From src/web run npm run build.",
            cancellationToken);
        return;
    }

    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(indexPath, cancellationToken);
});

app.Run();

public partial class Program;
