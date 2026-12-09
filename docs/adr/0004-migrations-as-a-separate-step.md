# ADR 0004 — Migrations are a separate step

## Status

Accepted.

## Decision

Production startup does not call `Database.Migrate()`. The image accepts `--migrate` (apply migrations and exit) and `--seed` (migrate, seed fictional data if empty, exit).

Development applies migrations on startup only when both are true: the environment is Development, and `Database:ApplyMigrationsOnStartup` is true. The environment check is what matters. Setting the flag in Production does nothing, because `Program.cs` does not read it there.

## Why

A Cloud Run instance that migrates on boot races every other instance. A failed migration then looks like a crash loop. A separate step is one writer, and the app only starts after the schema matches the code.

## Consequences

DevOps runs `docker run IMAGE --migrate` with `ConnectionStrings__Default` before shifting traffic. Local `make up` uses the Development flag so a clone still works in one command. See `DatabaseBootstrap`.
