# DevOps guide: STS Service Desk demo on Google Cloud

Synthetic demo app (ASP.NET Core 10 API + React/Vite front end, SQL Server) deployed to **Cloud Run** with
**Cloud SQL for SQL Server (Express)**, built and shipped by **GitHub Actions** using **keyless Workload
Identity Federation (WIF)**. Everything is tuned to cost a few dollars a week and to be torn down with one command.

> **Branching model.** Feature branches open PRs **into `dev`** (CI runs, nothing deploys).
> A push/merge to **`dev`** deploys Cloud Run service `servicedesk-dev` (GitHub environment `dev`, no approval).
> A PR **`dev` -> `main`** promotes; a push/merge to **`main`** deploys `servicedesk`
> (GitHub environment `production`, **manual approval**). Repo: `github.com/aleger/sts-servicedesk-demo` (private for now).

## 1. Architecture

```mermaid
flowchart LR
  dev([Developer]) -->|PR into dev| GH
  subgraph GH[GitHub: aleger/sts-servicedesk-demo]
    CI[ci.yml<br/>build, test, Sonar, docker build]
    DEP[deploy.yml<br/>push dev -> env dev<br/>push main -> env production]
    CI --- DEP
  end
  DEP -->|OIDC token<br/>branch + environment claims| WIF[Workload Identity Federation<br/>pool github / provider github-oidc]
  WIF -->|impersonate, no keys| DSA[Deployer SAs<br/>sd-dev-deployer / sd-prod-deployer]
  DSA -->|push image :sha| AR[(Artifact Registry<br/>servicedesk/api)]
  DSA -->|deploy| RUN
  subgraph RUN[Cloud Run, min 0 / max 1 instance]
    direction TB
    SVC[service servicedesk-dev / servicedesk<br/>container app :8080 + proxy sidecar]
    JOB[job *-migrate<br/>same image, --migrate<br/>+ proxy sidecar]
  end
  AR -.->|image| SVC
  AR -.->|image| JOB
  SM[(Secret Manager<br/>per env: connection string + Jwt__SigningKey)] -.->|env vars| SVC
  SM -.->|env vars| JOB
  SVC -->|127.0.0.1:1433<br/>Cloud SQL Auth Proxy, IAM + TLS 1.3| SQL
  JOB -->|127.0.0.1:1433| SQL
  subgraph SQL[Cloud SQL for SQL Server 2022 Express, one instance]
    DB1[(servicedesk_dev)]
    DB2[(servicedesk)]
  end
  user([Browser]) --> SVC
```

Two environments share one SQL instance (two databases, separate logins, separate secrets) because a second instance would double the biggest cost.

| Resource | dev | prod |
|---|---|---|
| Git branch / GitHub environment | `dev` / `dev` (no approval) | `main` / `production` (required reviewer) |
| Cloud Run service / migration job | `servicedesk-dev` / `servicedesk-dev-migrate` | `servicedesk` / `servicedesk-migrate` |
| Database / SQL login | `servicedesk_dev` / `sd_dev` | `servicedesk` / `sd_prod` |
| Secrets (Secret Manager) | `servicedesk-dev-db-connection`, `servicedesk-dev-jwt-signing-key` | `servicedesk-db-connection`, `servicedesk-jwt-signing-key` |
| Runtime / deployer service accounts | `sd-dev-runtime`, `sd-dev-deployer` | `sd-prod-runtime`, `sd-prod-deployer` |

## 2. One-time setup (in order)

Prerequisites on the Mac: `brew install --cask google-cloud-sdk`, `brew install gh openssl`, logged in with
`gcloud auth login` and `gh auth login`. The scripts are bash 3.2 / BSD-safe. Nothing in them needs GNU tools.

1. **Create the GCP project** (done: name `strongtech`, project number **750062577623**). The scripts take the
   *number* and resolve the ID with `gcloud projects describe 750062577623 --format='value(projectId)'`. The ID is never assumed.
2. **Link billing** to the project and note your billing account ID (`gcloud billing accounts list`). `bootstrap.sh` does the link if it is missing.
   You need *Billing Account Administrator* (or User plus Budget Creator) for the link and the budget.
3. **Create the config**: `cp infra/config.env.example infra/config.env`, set `BILLING_ACCOUNT`, check `GITHUB_REPO`,
   `REGION`. Keep `infra/config.env` out of git (add `infra/config.env` to `.gitignore`; it holds no secrets but is local).
4. **Run bootstrap**: `./infra/bootstrap.sh`. It is idempotent; re-run any time. It:
   - enables the APIs; creates the Artifact Registry repo with a cleanup policy (keep the 3 newest versions per image, delete anything else older than 1 day);
   - creates the Cloud SQL Express instance (public IP, **no authorized networks**), both databases and both SQL logins;
   - generates every password and the JWT signing keys locally with `openssl`, **piped straight into Secret Manager / Cloud SQL via stdin**. Nothing is printed, put in argv, or written to disk;
   - creates the WIF pool/provider and the per-environment runtime and deployer service accounts with least-privilege IAM;
   - creates a placeholder Cloud Run service and migration job per environment (so CI never needs permission to set IAM policy);
   - creates the $5 budget with 50/90/100% alerts;
   - prints the exact `gh` commands for step 5.
5. **Configure GitHub** by pasting the commands bootstrap printed: repository **variables** (`GCP_PROJECT_ID`, `GCP_REGION`,
   `WIF_PROVIDER`, `AR_REPOSITORY`, `CLOUDSQL_INSTANCE`), the two **environments** (`dev`, `production`) and their
   environment-level variables (`CLOUD_RUN_SERVICE`, `CLOUD_RUN_MIGRATE_JOB`, `DB_SECRET_NAME`, `JWT_SECRET_NAME`,
   `RUNTIME_SA`, `DEPLOYER_SA`). There are **no GitHub secrets** for GCP (that is the point of WIF). Then protect `production`:
   Settings -> Environments -> production -> *Required reviewers* = you, *Deployment branches* = `main` only.
   (On a private repo on the free plan, environment reviewers/branch rules may be unavailable until the repo is public or the plan is upgraded; see 8.)
6. **SonarQube Cloud (optional; the CI step skips cleanly without it)**:
   1. sonarcloud.io -> sign in with GitHub -> import the organization and the repo. SonarQube Cloud's **free plan only analyzes public repos**, so until the repo is public the step is skipped and CI is still green.
   2. Create the project, choose **"With GitHub Actions"**, and turn **off Automatic Analysis** (CI-based analysis is required for coverage and .NET).
   3. Add repo secret `SONAR_TOKEN` and variables `SONAR_ORGANIZATION`, `SONAR_PROJECT_KEY` (bootstrap prints the `gh` lines).
   4. For a branch analysis the default branch should be `main`; PRs into `dev` are decorated as pull-request analyses.
7. **Bring the app repo in line** with section 7 (layout assumptions), commit `.github/workflows/*` to `dev`, push. The first dev deploy
   creates the real revision and runs the first migration. Open a PR `dev` -> `main` for the first production deploy and approve it.
8. Make sure the SQL instance is running when you deploy (`./infra/sql-start.sh`), since the pipeline refuses to migrate against a stopped instance with a clear error.

## 3. Daily rehearsal flow

```
./infra/sql-start.sh     # ~2-5 min until RUNNABLE; data is preserved
# ... rehearse the demo / push to dev / approve prod ...
./infra/sql-stop.sh      # compute billing stops immediately
```

Cloud Run itself scales to zero, so only the database matters for the bill. A code-only deploy while the database is
stopped is possible with *Actions -> Deploy -> Run workflow* and **"Run the migration job" unchecked** (smoke then only checks `/health`).
When the whole thing is finished: `./infra/teardown.sh` (type the project ID to confirm; `FORCE=true` skips the prompt).

## 4. Cost estimate

Prices are us-central1 list prices checked 2026-12; verify before you rely on them. Sources:
[Cloud SQL pricing](https://cloud.google.com/sql/pricing), [Cloud Run pricing](https://cloud.google.com/run/pricing),
[Secret Manager pricing](https://cloud.google.com/secret-manager/pricing), [Artifact Registry pricing](https://cloud.google.com/artifact-registry/pricing),
[VPC/IPv4 pricing](https://cloud.google.com/vpc/network-pricing), [Cloud NAT pricing](https://cloud.google.com/nat/pricing).

| Item | Basis | Per hour | Per week | Per month (730 h) |
|---|---|---|---|---|
| Cloud SQL SQL Server **Express**, 1 vCPU / 3.75 GB (`db-custom-1-3840`), zonal, **while running** | vCPU + RAM; Express licence $0 | ~$0.0676 | ~$11.35 | ~$49 |
| Cloud SQL SSD storage, 20 GB (the minimum), no backups | $0.17/GB-month | n/a | ~$0.78 | ~$3.40 |
| Public IPv4 on the instance, **while running** | in-use $0.005/h | $0.005 | ~$0.84 | ~$3.65 |
| Public IPv4 on the instance, **while stopped** | idle $0.01/h | $0.01 | ~$1.68 | ~$7.30 |
| Cloud Run (min 0, max 1, request-based) | demo traffic is inside the free tier | ~0 | ~0 | ~0 |
| Secret Manager (4 secrets, 1 version each) | 6 active versions free | 0 | 0 | 0 |
| Artifact Registry (a few images, cleanup policy) | first 0.5 GB free; ~$0.10/GB after | ~0 | <$0.05 | <$0.25 |
| Cloud SQL Auth Proxy, WIF, IAM, GitHub Actions | no charge | 0 | 0 | 0 |

| Scenario | Per week | Per month |
|---|---|---|
| **SQL stopped between rehearsals** (e.g. 5 sessions x 2 h running per week) | **~$3.1** (= $2.46 floor + 10 h x $0.0676) | ~$13 |
| SQL stopped all week (floor: disk + idle IPv4) | ~$2.5 | ~$10.7 |
| **SQL left running 24x7** | **~$13** | ~$56 |

**Heads-up on the budget:** the $5/month alert you asked for is *below* even the stopped floor (~$10.7/month), so it will fire
roughly mid-month in any case. It is an alert, not a cap. Raise it with `BUDGET_AMOUNT=15` in `infra/config.env` and re-run bootstrap if you want it to mean
something. To drop the floor to ~$0 while idle for weeks, run `teardown.sh` and bootstrap again later (the database content is synthetic).

## 5. Why Cloud SQL connectivity is done this way

Cloud Run -> Cloud SQL for **SQL Server** is *not* like MySQL/PostgreSQL: the built-in Unix-socket integration
(`--add-cloudsql-instances`) is not available, and Google has no language connector for .NET. Google's docs list these options:

| Option | Verdict |
|---|---|
| **A. Cloud SQL Auth Proxy as a Cloud Run sidecar** over the instance's public IP, **no authorized networks** (chosen) | Cheapest secure option. The proxy authorizes with the runtime SA's `cloudsql.client` IAM role and encrypts with TLS 1.3. The app connects to `127.0.0.1,1433`. No VPC, no static egress IP, nothing exposed. Works from any .NET driver. Cost: one tiny extra container. |
| B. Public IP + SSL + authorized networks | Cloud Run egress IPs are dynamic; a fixed allow-list needs VPC + Cloud NAT + static IP (~$32/month). Rejected on cost. |
| C. Private IP + Direct VPC egress | Good for production, more moving parts (VPC peering/PSA, subnet, egress config, teardown ordering). Would save only the idle IPv4 fee (~$1.68/week). Rejected as over-engineered for a demo. |
| D. Language connectors (Go/Java/Python) | No .NET connector. Not applicable. |

Docs relied on:
- Connect overview: <https://cloud.google.com/sql/docs/sqlserver/connect-overview>
- Connect from Cloud Run (SQL Server): <https://cloud.google.com/sql/docs/sqlserver/connect-run>
- About the Auth Proxy: <https://cloud.google.com/sql/docs/sqlserver/sql-proxy>
- Connect with the Auth Proxy: <https://cloud.google.com/sql/docs/sqlserver/connect-auth-proxy>
- Auth Proxy flags/source (v2.x): <https://github.com/GoogleCloudPlatform/cloud-sql-proxy>
- Cloud Run sidecars (multi-container): <https://cloud.google.com/run/docs/deploying#sidecars>
- Start/stop (activation policy): <https://cloud.google.com/sql/docs/sqlserver/start-stop-restart-instance>
- Instance settings / editions: <https://cloud.google.com/sql/docs/sqlserver/instance-settings>
- Artifact Registry cleanup policies: <https://cloud.google.com/artifact-registry/docs/repositories/cleanup-policy>
- WIF with deployment pipelines (GitHub): <https://cloud.google.com/iam/docs/workload-identity-federation-with-deployment-pipelines>

Connection string (stored in Secret Manager, exposed as env var `ConnectionStrings__Default`):
`Server=127.0.0.1,1433;Database=<db>;User Id=<login>;Password=<generated>;Encrypt=True;TrustServerCertificate=True;Connect Timeout=30`.
`TrustServerCertificate=True` is acceptable here because the hop is loopback to the proxy; the proxy-to-Google leg is the encrypted, IAM-verified one.

## 6. Database migrations

Migrations are **never run at app startup** (no race between instances, a failed migration cannot crash-loop the service).
Instead `deploy.yml` creates/updates a **Cloud Run job** (`servicedesk-migrate` / `servicedesk-dev-migrate`) from the **same
image** that is about to be deployed, plus the Auth Proxy sidecar, and executes it with `--wait` **before** the new revision
gets any traffic. If it fails, the deploy stops and the old revision keeps serving. Order: build image -> run migration job -> deploy candidate
revision with no traffic -> smoke `/health` and `/health/ready` on the candidate URL -> promote -> smoke live -> drop the tag.
Because additive migrations run first, the *old* revision must tolerate the new schema (expand/contract discipline).

The job's command/args are configurable in the workflow `env:` block, so the app team can choose either style with a one-line change:

```yaml
# default: the API image has a migrate mode (`dotnet StsServiceDesk.Api.dll --migrate`; ENTRYPOINT is the app)
MIGRATE_COMMAND: ""
MIGRATE_ARGS: "--migrate"

# alternative: an EF Core bundle baked into the image (dotnet ef migrations bundle --self-contained -r linux-x64)
MIGRATE_COMMAND: "/bin/sh"
MIGRATE_ARGS: '^@^-c@/app/efbundle --connection "$ConnectionStrings__Default"'
```
(`^@^` is gcloud's way of changing the list delimiter so spaces/commas in the args survive.) The `--migrate` mode must run migrations
and **exit 0** (and non-zero on failure) *without* starting the web host.

**Known risk (verify on the first dev deploy):** a Cloud Run job task with a sidecar must end when the *main* container exits.
If the proxy keeps the task alive until `--task-timeout` (10 min), switch to the wrapper: `MIGRATE_COMMAND=/bin/sh` and args
`^@^-c@<your migrate command>; rc=$?; (exec 3<>/dev/tcp/127.0.0.1/9091 && printf 'POST /quitquitquit HTTP/1.0\r\n\r\n' >&3) 2>/dev/null; exit $rc`
(the job proxy already runs with `--quitquitquit --exit-zero-on-sigterm`; the image needs `/bin/sh` with `/dev/tcp`, i.e. bash, otherwise use `curl`).

## 7. Repo-layout assumptions (the app repo must match)

- `StsServiceDesk.sln` at the repo root (may include `src/Api`, `src/Application`, `src/Domain`, `src/Infrastructure`). CI builds/tests the `.sln`; no project lists are hard-coded. Until `StsServiceDesk.sln`, `src/web/package-lock.json`, or `src/Api/Dockerfile` exist, the matching CI job emits a notice and skips. A deploy still fails if the Dockerfile is missing.
- Tests in `tests/Api.UnitTests` and `tests/Api.IntegrationTests` (xUnit; integration tests use Testcontainers SQL Server, amd64 image, needs Docker on `ubuntu-latest`, which GitHub provides). Coverage via the `coverlet.collector` package (referenced by the test projects).
- Front end in `src/web` with `package.json` scripts `test` and `build` (CI uses `npm ci --ignore-scripts` + `package-lock.json`; Node 24). `npm run build` is required. Lint and test use `npm run --if-present`; lint runs once `src/web` adds a `lint` script. The test step sets `CI=true` so Vitest/Jest runs once instead of watching. Modern esbuild (>=0.15, used by Vite) ships its platform binary through `optionalDependencies` and does not need its postinstall, so the Vite build works with `--ignore-scripts`. If a future dependency truly needs a lifecycle script, allow-list it with `npm rebuild <pkg>` after install rather than dropping `--ignore-scripts`.
- **Dockerfile at `src/Api/Dockerfile`, build context = repo root**, multi-stage, also builds `src/web`, listens on **8080**, `linux/amd64` (Cloud Run is amd64; on an Apple Silicon Mac use `docker buildx build --platform linux/amd64` for local parity; CI builds natively on amd64). It is owned by the app team and **not** part of this deliverable.
- Endpoints: `GET /health` (liveness only; used by probes and the first smoke test) and `GET /health/ready` (checks SQL; used after migrations).
- Configuration comes from env vars: `ConnectionStrings__Default` and `Jwt__SigningKey` (both injected from Secret Manager), plus `ASPNETCORE_ENVIRONMENT` (optionally override per GitHub environment with the variable `ASPNETCORE_ENVIRONMENT`, default `Production`).
- The app honors `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (set by deploy) behind Cloud Run's HTTPS terminator.
- A migrate mode (`--migrate`) or an EF bundle in the image (section 6).
- `infra/` and `.github/workflows/` belong to DevOps; app builds do not touch them. Scripts read `infra/config.env` (git-ignored).

## 8. Interview talking points

- **Why WIF instead of service-account keys?** No long-lived credential exists to leak, rotate, or commit. GitHub mints a
  short-lived OIDC token per job; Google exchanges it for a short-lived token for one service account. The provider condition pins the **repo** and
  pairs **branch with environment** (`dev`+`dev`, `main`+`production`), so a branch that is not `main` can never obtain the production identity, and the
  `production` environment's required-reviewer gate cannot be bypassed by editing a workflow.
- **Why `max-instances 1` (and min 0)?** It is a cost and safety ceiling: a runaway loop, scraper, or load test cannot scale the bill or exhaust the
  small SQL instance's connections (one instance = at most one proxy and a bounded pool). Scale-to-zero makes the idle cost nil; the cost is a cold start of a few seconds, softened by `--cpu-boost`. For real production raise the max and size the pool/DB accordingly.
- **Why migrations run as a separate job before traffic shifts?** Single writer, no startup race across instances, failures stop the deploy while the old revision
  still serves, the same artifact that is deployed is the one migrated (no drift between a migrator image and the app), and the app's runtime SQL login does not have to be allowed to do schema changes in a more mature setup.
- **Least privilege:** runtime SA = `cloudsql.client` + `secretAccessor` on *its own two secrets* only. Deployer SA = `run.developer` on *its own service and job only* (resource-level),
  `artifactregistry.writer` on one repo, `iam.serviceAccountUser` on *its own runtime SA only*, and `cloudsql.viewer` (to check the DB is up). Bootstrap (run by a human)
  creates the resources and IAM so CI never needs `setIamPolicy`. Dev and prod have separate SAs, logins, databases, and secrets; no SA JSON keys exist anywhere; no secret is ever printed or put on a command line.
- **Why Cloud SQL Auth Proxy sidecar?** IAM-authorized, TLS 1.3, no allow-listed IPs, no VPC cost; see section 5.
- **Cost discipline as a design input:** Express edition ($0 licence), smallest tier, no HA, no backups (synthetic data), activation-policy stop/start, AR cleanup, budget alerts, one-command teardown.
- **Safe rollout:** candidate revision with a tag and no traffic -> smoke test on the tagged URL -> promote -> smoke test live; a failed smoke test leaves production on the previous revision.
- **Supply chain:** actions are pinned to major versions; image is tagged with the commit SHA (immutable, traceable); CI-only workflow has read-only token and no cloud credentials.

## 9. Troubleshooting

| Symptom | Likely cause / fix |
|---|---|
| `Check configuration` step fails | An environment-level variable is missing; re-run the `gh variable set` lines from bootstrap. |
| WIF `unauthorized_client` / condition error | Branch and environment must match the pair (`dev`+`dev`, `main`+`production`), repo name must match `GITHUB_REPO` exactly (case-sensitive). Re-run bootstrap after changing config. |
| "Cloud SQL instance is not running" | `./infra/sql-start.sh`, or run the workflow manually with migrations unchecked. |
| Migration job hangs until the timeout | See the sidecar risk in section 6. |
| Revision fails to start / `/health` times out | Check the `app` container logs. Common: Dockerfile does not listen on 8080 or the app crashes without `Jwt__SigningKey`/`ConnectionStrings__Default`. |
| `Login failed for user` | Re-run `ROTATE_DB_PASSWORD=true ./infra/bootstrap.sh` (rotates login and secret together; then redeploy). `ROTATE_JWT_KEY=true` rotates the JWT key (this invalidates issued tokens). |
| Deployer gets 403 on the service/job | Resource-level `run.developer` was not sufficient: set `RUN_IAM_SCOPE=project` in `infra/config.env` and re-run bootstrap (project-wide `run.developer`). |
| Sonar skipped | Expected without `SONAR_TOKEN`/`SONAR_ORGANIZATION`/`SONAR_PROJECT_KEY` (and for fork PRs). |

## 10. Known uncertainties (not verifiable without a live project)

1. Whether Cloud Run jobs end a task when the main container exits while a sidecar is still running (section 6 fallback ready).
2. Whether `run.developer` on a service/job alone lets the deployer use `--set-secrets` (it also needs the *runtime* SA to be the secret accessor, which it is; the deployer needs no direct secret access) and replace containers; fallback `RUN_IAM_SCOPE=project`.
3. Whether SQL Server users created through Cloud SQL get the server-wide `CustomerDbRootRole`. This means `sd_dev` could technically see `servicedesk`. Isolation is by credentials/secrets, not by engine permissions; a stricter setup would use contained users per database.
4. The 20 GB SSD minimum for SQL Server and the exact Express tier availability in the chosen region (`db-custom-1-3840` was the smallest dedicated-core Express shape per the docs).
5. Environment reviewers / deployment-branch rules on **private repos need a paid GitHub plan** (they are free on public repos). On the free plan the `production` approval gate would not exist (the WIF pairing still limits production deploys to pushes on `main`).
6. The WIF `principalSet://.../attribute.environment/<env>` binding relies on the `attribute.environment` mapping created by bootstrap (`assertion.environment`); this is standard but first verified on the first deploy.
7. Prices drift; re-check the pricing pages in section 4.
