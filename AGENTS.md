# How agents work in this repo

This file is the team's instruction to any coding agent. A human still reviews the diff against the spec and owns the merge.

## Architecture

- `src/Domain` — entities, enums, quote math, quote status methods, work-order transition table. No EF, no ASP.NET, no HTTP.
- `src/Application` — use-case services behind interfaces, request and response types, the `IAppDbContext` port. References Domain and the EF Core package, not the SQL Server provider.
- `src/Infrastructure` — `AppDbContext`, migrations, demo seed. The only project that references `Microsoft.EntityFrameworkCore.SqlServer`.
- `src/Api` — composition root. Controllers, JWT, policies, ProblemDetails, `Program.cs`.
- `src/web` — React + TypeScript + Vite. Calls `/api/v1`. Production is built into the API image's `wwwroot`.

Controllers stay thin. Business rules live in services or, for quote status, on `Quote` (`Approve`, `Send`, `Accept`, `Reject`). Do not put SQL or workflow `if` ladders in a controller.

## Conventions

- Controllers, not minimal APIs, for resources. Health checks and the SPA fallback use the framework's endpoint helpers on purpose.
- Routes are `/api/v1/...` via `Asp.Versioning.Mvc`. Add a version by adding a controller, not by forking the pipeline.
- Async all the way. Take a `CancellationToken` and pass it to EF. Never `.Result` or `.Wait()`.
- Reads use `AsNoTracking()` and project into DTOs. Do not return entities. Do not loop queries (N+1). `Include` on one aggregate is a join, not N+1.
- No string-built SQL. No `FromSqlRaw` with concatenated text. LINQ only.
- Status changes on a quote go through the entity method. Invalid transitions throw `InvalidQuoteTransitionException`, which the API maps to **409** ProblemDetails. Do not assign `Quote.Status` from a service.
- Clocks: inject `TimeProvider` (registered as `TimeProvider.System`, singleton). Domain methods take a `DateTimeOffset`. Do not call `DateTime.Now`, `DateTime.UtcNow`, or `DateTimeOffset.UtcNow`.
- Roles are `Technician`, `Coordinator`, and `Manager`. Policies are `CoordinatorOrManager` and `ManagerOnly`. A new privileged action gets a policy on the action, not a role check buried in the UI only.
- Money is `decimal`. Line totals go through `QuoteMath.LineTotal`.
- Validation attributes on request types for shape (400). Conflicts with current state are 409, missing rows are 404, a known user with the wrong role is 403, a missing or bad token is 401.
- Configuration: connection string `ConnectionStrings__Default`, signing key `Jwt__SigningKey`. Do not commit a real secret. The placeholder in `appsettings.json` is allowed only in Development.

## Commands

```bash
dotnet build StsServiceDesk.sln
dotnet test StsServiceDesk.sln
npm test --prefix src/web
npm run build --prefix src/web
dotnet tool restore
dotnet ef migrations add <Name> --project src/Infrastructure --output-dir Persistence/Migrations
dotnet run --project src/Api -- --migrate
```

Integration tests need Docker. SQL Server is `mcr.microsoft.com/mssql/server:2022-latest` with `platform: linux/amd64`.

## Definition of done

- The spec's acceptance criteria are met, including the unhappy status codes.
- `dotnet test` and `npm test` pass. `npm run build` passes when the UI changed.
- A new table or column has a migration committed under `src/Infrastructure/Persistence/Migrations`. Startup in Production does not call `Migrate()`.
- Authorization is a policy (or an explicit resource check in the service, such as "this technician is assigned"). Anonymous access is deliberate and commented.
- The diff matches existing patterns: lifetimes, ProblemDetails, projections, `TimeProvider`.
- Docs that name a type or a route still match the code.

## Never

- Do not touch `infra/` or `.github/workflows/`. DevOps owns those.
- Do not add a real theater chain, a real logo, or customer data. Names stay fictional.
- Do not invent a NuGet or npm package. Confirm it exists before adding it.
- Do not swallow exceptions. Do not hide a failure by returning an empty list.
- Do not write a test that only asserts a fake returned the value the test just gave it.
- Do not register a singleton that depends on `AppDbContext`, `IAppDbContext`, or `ICurrentUser`.
- Do not implement `docs/specs/0002-quote-expiration.md` unless the task is that spec. It is the live demo change and is intentionally absent.
