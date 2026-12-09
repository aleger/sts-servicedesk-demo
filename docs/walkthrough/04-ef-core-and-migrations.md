# The DbContext and a migration

Open `src/Infrastructure/Persistence/AppDbContext.cs`.

## The model

`OnModelCreating` is split by entity so the file can be read one table at a time. A few choices that come up in interviews:

- **Two foreign keys to staff** on `WorkOrder` (`AssignedTechnicianId` and `CreatedByStaffId`). Both are configured. If you leave them to convention, EF invents a shadow relationship or picks the wrong navigation.
- **Delete behavior is Restrict** for sites, equipment, and staff. Deleting a theater must not silently delete work history. Quote lines cascade with the quote, because a line has no meaning without it.
- **`IX_WorkOrders_SiteId_Status`**. The board filters by theater and status. The composite index matches that predicate (site, then status) so the list stays a seek. The comment in `ConfigureWorkOrder` says this. A single-column index on status would not serve "this site, these open jobs" as well.
- **`IX_WorkOrders_AssignedTechnicianId`**. That is the technician's "my work" filter.
- **`Quote.RowVersion` is `IsRowVersion()`**. SQL Server maintains the bytes. EF puts them in the `WHERE` clause of `UPDATE`. The client sends the value it read; `SetOriginalRowVersion` is how we tell EF to use the client's bytes rather than whatever we just loaded.
- **Decimals have precision.** Money columns are not the default `(18,2)` by accident on quantity; quantity is `(9,2)`, unit price `(12,2)`, line total `(14,2)`.
- **Enums are ints.** Adding a value at the end of `WorkOrderPriority` is safe. Renumbering changes the meaning of existing rows. The numeric order of priority is also the sort order on the board.

Reads in the services call `AsNoTracking()` and `Select` into records. Tracking is a cache of entities you intend to update. A list you only display should not fill that cache, and a projection does not pull columns you did not ask for.

Change tracking is still on for `TrackedAsync`, which does not use `AsNoTracking`. That is the approve/update path. `SaveChanges` compares current values to original values and writes an `UPDATE`.

There is no `FromSqlRaw` in this solution.

## How the migration was generated

The tool is pinned in `dotnet-tools.json`:

```bash
dotnet tool restore
dotnet ef migrations add InitialCreate --project src/Infrastructure --output-dir Persistence/Migrations
```

`AppDbContextFactory` exists so the tool can build the model without booting the web app. It reads `MSSQL_SA_PASSWORD` from the environment or from `.env`. It does not embed a password. Runtime uses `ConnectionStrings__Default`.

The generated files are:

- `src/Infrastructure/Persistence/Migrations/*_InitialCreate.cs` — the `Up` / `Down` operations. You can show `IX_WorkOrders_SiteId_Status` and the `rowversion` column in this file.
- `*_InitialCreate.Designer.cs` and `AppDbContextModelSnapshot.cs` — the model at that point. The next migration diffs against the snapshot. Do not hand-edit the snapshot; change the entity and run `migrations add` again.

## How it is applied

Not on production startup. See ADR 0004.

- Development, with the flag in `appsettings.Development.json`: `DatabaseBootstrap.ApplyAsync` runs before the app listens.
- Explicit, local: `dotnet run --project src/Api -- --migrate`
- Container / Cloud Run job: `docker run --rm -e ConnectionStrings__Default='...' IMAGE --migrate`
- A developer who wants the EF tool against a running database: `dotnet ef database update --project src/Infrastructure`

`Migrate()` creates the database if it is missing, applies pending migrations in order, and records them in `__EFMigrationsHistory`. It is idempotent. Running it twice does not rebuild tables.

`--seed` calls migrate and then `DemoDataSeeder`. The seeder returns immediately if any site exists, so a restart does not duplicate theaters. Changing seed data later does not update a database that already has rows. Seed is not a migration.

## Likely questions

**What is the difference between `Migrate` and `EnsureCreated`?** `EnsureCreated` builds tables from the model and does not use migrations. The next model change will not apply. We use migrations so the history is in git.

**What does `AsNoTracking` change in the SQL?** Often nothing visible in the `SELECT`. It changes the client: EF does not snapshot the entities. You cannot `SaveChanges` those instances and expect updates. That is why the write path uses a different query.

**Could two managers approve at once?** Both send the same `rowVersion`. The first `UPDATE` succeeds and SQL Server changes the rowversion. The second `UPDATE` matches zero rows. EF throws `DbUpdateConcurrencyException`. The client sees 409 and reloads.
