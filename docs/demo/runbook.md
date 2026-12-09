# 30-minute demo script

Presenter notes. The audience does not need this file. Have Rider open on `StsServiceDesk.sln`, a terminal at the repo root, and the foundation PR plus the draft "DEMO ONLY" PR already loaded. Run `dotnet test` once before anyone arrives so NuGet and the SQL image are cached.

If the network dies, skip to **Fallback** at the bottom. Do not start a restore.

## SonarQube on the foundation PR

SonarQube caught agent-written issues on the foundation PR. Here's what it found and how they were fixed.

- `docker-compose.yml` had the SQL password in the file. Compose now reads `MSSQL_SA_PASSWORD` from a gitignored `.env`. `.env.example` names the variable. `make up` creates `.env` with a generated local password when the file is missing, and stores the same password in user-secrets so Rider matches.
- The image ran `npm ci` without `--ignore-scripts`, so a dependency could execute code during the build. The Dockerfile passes `--ignore-scripts`.
- The final image ran as root. It now uses `USER $APP_UID`, the non-root user that ships with the ASP.NET image.
- Several pages fired a request inside `useEffect` and ignored the rejection. `useAsyncEffect` runs that load and keeps the error for the banner.

The pull request had no security hotspots. The password findings were issues.

## 0:00–0:03 — The loop, then start the small change

Say the loop in one breath: spec in the repo, an agent implements it, a person reviews against the spec, CI and a human own the merge.

Open `docs/specs/0002-quote-expiration.md`. It is approved and not in the code. Start it now so it has time to exist before you review it:

- Either hand the implement-a-spec prompt (`docs/ai/prompt-templates/implement-a-spec.md`) to an agent pointed at 0002, or
- Type the first cut yourself: add `DateOnly? ExpiresOn` on `Quote` and leave the cursor in `Approve`, on the comment that says spec 0002 inserts the check here.

Do not finish it yet. Switch away on purpose.

## 0:03–0:10 — Context and Program.cs

`AGENTS.md`, then `src/Api/Program.cs` with `docs/walkthrough/01-program-and-middleware.md`.

Hit three lines out loud:

- `PORT` (Cloud Run).
- `UseExceptionHandler` first, `UseAuthentication` before `UseAuthorization`.
- No HTTPS redirect, because the container is HTTP behind the proxy.

Then the three lifetimes in the same file (`docs/walkthrough/02-dependency-injection.md`): scoped DbContext, singleton `TimeProvider.System`, transient token issuer. Say the captive-dependency sentence: a singleton must not hold a DbContext.

## 0:10–0:18 — One request, then auth

Open `QuotesController.Approve` and step into `QuoteService` and `Quote.Approve` (`docs/walkthrough/03-request-path.md`).

Show the private setter and the throw that becomes 409. Mention the 0002 comment without implementing it yet.

Then authentication versus authorization (`docs/walkthrough/05-authentication-and-authorization.md`):

- Demo token endpoint, key from configuration, placeholder refused outside Development.
- `ManagerOnly` on approve. Coordinator is 403, no token is 401.
- `EnsureVisible` for the technician, because a policy cannot see the row.

If the app is up (`make up` or the Rider profile plus `npm run dev`), sign in as Jordan Hale and as Morgan Ellis and show that only Morgan gets **Approve quote**.

## 0:18–0:24 — Review the bad draft

Open the draft PR **DEMO ONLY: AI first draft (do not merge)**. Do not open `docs/demo/planted-bugs.md` on the shared screen.

Walk `docs/ai/review-checklist.md` against that diff only. Let the room find:

- the query-per-row,
- the `.Result`,
- the concatenated SQL,
- the empty `catch`,
- the test that asserts a stub,
- the missing `[Authorize]`.

Say what the fix is in words. Do not merge it.

## 0:24–0:29 — Come back to spec 0002

The change you started at minute 0 should be ready to read. Review it against `docs/specs/0002-quote-expiration.md`, not against how pretty the diff is.

Check, in order:

- `ExpiresOn` is nullable so old rows still approve.
- The new check is inside `Quote.Approve`, before `Status` changes, and it throws `InvalidQuoteTransitionException` (already 409).
- `PATCH /api/v1/quotes/{id}/expiry` is `ManagerOnly`.
- `Quotes:DefaultValidityDays` is configuration, and create uses `TimeProvider`, not `DateTime.Now`.
- A migration was added with `dotnet ef migrations add QuoteExpiration --project src/Infrastructure --output-dir Persistence/Migrations`.
- A unit test approves an expired draft and asserts the status is still Draft.

If those hold, you merge. If they do not, you say no and point at the criterion. That "no" is the point of the demo.

Commands if you apply it locally while talking:

```bash
dotnet test tests/Api.UnitTests/Api.UnitTests.csproj
dotnet run --project src/Api -- --migrate
```

Development will also migrate on startup. Production will not. Say that sentence.

## 0:29–0:30 — Close

One line: the agent typed, the spec decided, a person merged. Offer `docs/interview/qa-drills.md` if they want DI, async, or 401 versus 403 again.

## Fallback when the network fails

Stay offline.

- Do not `dotnet restore`, `npm install`, or pull images.
- The bad PR is already on the machine: branch `demo/ai-first-draft-quote-search`. Review that diff. It needs no packages beyond what is already built.
- Spec 0002's code change uses only packages already in the repo (EF Core, the existing API). If `dotnet ef` was restored before the interview (`dotnet tool restore`), the migration command works offline. If it was not, walk the insertion point in `Quote.Approve` and the spec, and do not pretend you generated a migration.
- Tests you already ran are the evidence. You do not need to re-hit NuGet to talk about them.
- Skip Scalar and the live UI if the API is not already running. The code walk still carries the half hour.
