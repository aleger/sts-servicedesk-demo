# ADR 0002 — SQL Server and EF Core

## Status

Accepted.

## Decision

EF Core 10 with the SQL Server provider. Migrations live in `src/Infrastructure/Persistence/Migrations` and are committed. Queries are LINQ. There is no Dapper and no hand-written SQL.

## Why

The team deploying this demo runs SQL Server. EF Core is the usual .NET ORM, and the walkthrough needs change tracking, `AsNoTracking`, a concurrency token, and a migration the reviewer can open.

Local Apple Silicon cannot run SQL Server natively. Compose sets `platform: linux/amd64` so Docker Desktop runs the 2022 image under Rosetta. Testcontainers uses the same image.

## Consequences

Indexes are fluent API, not a later SQL script, so the migration contains them. `Quote.RowVersion` is a `rowversion` column. Reads that do not save use `AsNoTracking` and projections so a list cannot accidentally lazy-load.
