# Dependency injection and lifetimes

The registrations are in `src/Api/Program.cs` around lines 94–115. Three lifetimes exist. This file uses each one on purpose.

## Scoped: the database

```csharp
builder.Services.AddDbContext<AppDbContext>(...);
builder.Services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
```

`AddDbContext` is scoped. One HTTP request gets one `AppDbContext`. That is the unit of work: the service loads a quote, calls `quote.Approve`, and `SaveChanges` writes one transaction's worth of changes. The next request gets a new context. A context is not thread-safe and it caches entities. Sharing it process-wide would mix two users' changes.

`IAppDbContext` is the same instance, also scoped. Services depend on the interface. The API project is the place that decides the implementation is SQL Server.

The application services (`WorkOrderService`, `QuoteService`, `DemoAuthService`, …) are scoped because they take that context. `ICurrentUser` is scoped because it reads the current request.

## Singleton: the clock

```csharp
builder.Services.AddSingleton(TimeProvider.System);
```

`TimeProvider.System` has no per-request data. One instance for the process is right. Services call `_clock.GetUtcNow()` and pass that `DateTimeOffset` into `Quote.Approve`. The entity does not ask the clock itself, so a unit test can approve "at" 15:00 on 1 June 2026 without replacing a static `DateTime.Now`.

Search the solution for `DateTime.Now`. The only hit should be the comment that forbids it.

## Transient: the token issuer

```csharp
builder.Services.AddTransient<IDemoTokenIssuer, JwtDemoTokenIssuer>();
```

`JwtDemoTokenIssuer` keeps nothing between calls. Its dependencies are `IOptions<JwtOptions>` and `TimeProvider`, both safe for the life of the process. Transient means "a new instance each time someone asks." That is the third lifetime, and it is safe here **because it does not take the DbContext**.

## The captive-dependency mistake

A captive dependency is a long-lived object holding a short-lived one.

If `DemoAuthService` were a singleton, it would capture the `AppDbContext` from whichever request constructed it first. Every later login would use a disposed context, or worse, one user's context. The compiler does not catch this. `Program.cs` is where you see it: scoped services are the ones whose constructors take `IAppDbContext` or `ICurrentUser`.

`JwtDemoTokenIssuer` could have been a singleton and would still be correct. It is transient so the walkthrough has a real example of all three lifetimes, not a dummy class registered and never called. `DemoAuthService.SignInAsync` calls `_tokens.Issue(...)`.

## Likely questions

**Why not `new` the service in the controller?** Then the controller chooses the database, the clock, and the logger. Tests cannot substitute them, and you lose the lifetime rules. Constructor injection makes the dependencies visible.

**What is `IOptions<JwtOptions>`?** `Configure<JwtOptions>` binds the `Jwt` configuration section. The issuer receives `IOptions<JwtOptions>` and reads `.Value`. Options are registered by the framework as a singleton. That is fine: the signing key does not change per request.

**Does the container dispose the DbContext?** Yes. A scoped service is disposed at the end of the request. That returns the SQL connection to the pool. You do not call `Dispose` yourself in the controller.
