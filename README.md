# STS ServiceDesk (synthetic)

A small work-order and quoting app for theater AV equipment. The theaters, people, and manufacturers in this repo are fictional. It is an interview demo of an agentic .NET workflow, not a Strong Technical Services product and it does not ship an STS logo.

## What you run

One ASP.NET Core app. It serves `/api/v1/...`, `/health`, and the built React app from the same process.

| Piece | Where |
| --- | --- |
| Solution | `StsServiceDesk.sln` |
| HTTP host | `src/Api` |
| Use cases | `src/Application` |
| Domain rules | `src/Domain` |
| SQL Server and migrations | `src/Infrastructure` |
| React UI | `src/web` |
| Tests | `tests/Api.UnitTests`, `tests/Api.IntegrationTests` |

Dependency direction: `Api` → `Application` and `Infrastructure` → `Domain`. Domain does not reference EF or ASP.NET Core.

## Mac setup (Apple Silicon, Rider)

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) (ARM64) and Node.js 22.
2. Install Docker Desktop. SQL Server has no ARM image. In Docker Desktop, turn on **Use Rosetta for x86_64/amd64 emulation on Apple Silicon**. `docker-compose.yml` pins the database service to `platform: linux/amd64`.
3. Open `StsServiceDesk.sln` in Rider. Use the `http` launch profile. It listens on port **5080** and sets `ASPNETCORE_ENVIRONMENT=Development`.
4. The signing key in `appsettings.json` is a placeholder (`DEV-ONLY-NOT-A-SECRET-...`). Development allows it. To replace it locally:

```bash
dotnet user-secrets set "Jwt:SigningKey" "a-local-key-at-least-32-characters-long" --project src/Api
```

## One command

From the repo root, with Docker running:

```bash
make up
```

The first run writes a gitignored `.env` with a generated SQL Server password and stores the same password in user-secrets for Rider. Compose reads `MSSQL_SA_PASSWORD` from that file. The app is at <http://localhost:8080>. Development settings inside Compose apply migrations and seed fictional data on startup.

Stop and delete the database volume:

```bash
make down
```

## Day to day in Rider

```bash
make db          # SQL Server only, localhost:1433. Also writes .env and user-secrets.
dotnet run --project src/Api
```

In another terminal:

```bash
npm ci --prefix src/web
npm run dev --prefix src/web
```

The Vite server is <http://localhost:5173> and proxies `/api` to port 5080. Sign in there. Scalar is at <http://localhost:5080/scalar>.

Demo password for every account: `Demo-Passw0rd!`

| Person | Role | Email |
| --- | --- | --- |
| Alex Rivera | Technician | alex.rivera@demo.servicedesk.test |
| Jordan Hale | Coordinator | jordan.hale@demo.servicedesk.test |
| Morgan Ellis | Manager | morgan.ellis@demo.servicedesk.test |

A technician sees assigned work orders only. A coordinator opens work orders and drafts quotes. A manager does that plus approve, send, accept, and reject.

## Tests and the web build

```bash
dotnet test StsServiceDesk.sln
npm run lint --prefix src/web
npm test --prefix src/web
npm run build --prefix src/web
```

Integration tests start SQL Server 2022 with Testcontainers. Docker must be running.

## For the DevOps owner

Do not look in `infra/` for app behavior. This repo's container contract is:

- **Dockerfile:** `src/Api/Dockerfile`
- **Image contents:** the published API plus the Vite build copied to `wwwroot`. One process, one Cloud Run service.
- **Listen:** environment variable `PORT`. If it is unset, the process binds **8080**. Set `ASPNETCORE_URLS` is not required; the app calls `UseUrls` from `PORT`.
- **Required environment**
  - `ConnectionStrings__Default` — SQL Server connection string.
  - `Jwt__SigningKey` — HMAC secret, at least 32 characters. Outside Development the process refuses the placeholder committed in `appsettings.json`.
- **Optional environment**
  - `Jwt__Issuer` and `Jwt__Audience` — default `sts-servicedesk-demo`.
  - `ASPNETCORE_ENVIRONMENT=Production` on Cloud Run.
- **Do not set** `Database__ApplyMigrationsOnStartup` in production. The flag is ignored unless the environment is Development.

Migrations are **not** applied on startup in production. Run them as their own step. The same image exits after migrating when you pass `--migrate`:

```bash
docker run --rm \
  -e ConnectionStrings__Default='Server=HOST,1433;Database=StsServiceDesk;User Id=USER;Password=PASSWORD;Encrypt=True' \
  IMAGE \
  --migrate
```

`--seed` migrates, inserts the fictional demo rows if the database is empty, and exits. It is for a demo database, not for a customer.

Health:

- `GET /health` — process is up. Does not touch SQL Server.
- `GET /health/ready` — runs the EF Core DbContext check. Returns 503 when SQL Server is unreachable.

## Where to read next

- `AGENTS.md` — how agents work in this repo.
- `docs/specs/0001-work-orders-and-quotes.md` — what this foundation implements.
- `docs/specs/0002-quote-expiration.md` — approved, not built. The live interview change.
- `docs/walkthrough/` — line-by-line notes for the Rider walkthrough.
- `docs/demo/runbook.md` — the 30-minute script.
