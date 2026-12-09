# ADR 0001 — Layered projects

## Status

Accepted.

## Decision

Four projects: Domain, Application, Infrastructure, Api. The React app is `src/web` and is not a .NET project.

Domain has no infrastructure references. Application defines `IAppDbContext` and the services. Infrastructure implements the context with the SQL Server provider. Api is the only composition root.

## Why

The interview walks a request from a controller to a service to EF. That story is hard to tell if the controller calls SQL. It is also hard to tell if every query is hidden behind a repository that only forwards LINQ. The port is the DbContext interface: one unit of work, the shape the team already chose.

Quote status is a method on the entity so the rule cannot drift into a service `if` and a second helper. Work-order status is a small pure table (`WorkOrderWorkflow`) because those edges have no extra precondition. Spec 0002 adds a precondition to `Quote.Approve`, which is why that rule lives on the entity.

## Consequences

Application references the EF Core package so the port can expose `DbSet<T>`. It does not reference the SQL Server provider. A reviewer who wants repositories can say so; this ADR is the answer.
