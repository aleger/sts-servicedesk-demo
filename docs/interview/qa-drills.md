# Interview Q&A, grounded in this repo

Short answers you can say out loud. Each one points at a file so you can open it if they ask to see it.

## How an agentic pod works

A pod here is a small team with a shared context, not a pile of chat windows. The context is `AGENTS.md`, `docs/standards/coding-standards.md`, the spec under `docs/specs/`, and the review checklist. An agent implements the spec. A person reviews the diff **against the spec** and owns the merge. CI runs `dotnet test` and the image build. Nothing merges because the model said it was done.

The foundation is one large PR because there was no behavior to split (ADR 0006). The next change, spec 0002, is the small loop: spec already approved, agent or you type the change, review, merge.

## How you evaluate AI-generated code

Start with the requirement, not the style. `docs/ai/review-checklist.md` is the list. The defects we care about in this codebase are: a package or method that does not exist, a missing policy, SQL built from a string, an N+1 loop, `.Result`, a swallowed exception, a test that asserts a fake, a captive dependency, and a wrong status code. The draft PR `demo/ai-first-draft-quote-search` is the practice diff. The answer key is `docs/demo/planted-bugs.md`. Do not open that file on the projector before the review.

## How agentic work changes roles

The engineer spends less time typing a CRUD controller and more time writing the spec, the context files, and the review. The tech lead's job is the boundaries: what the agent must not touch (`infra/`, workflows), what "done" means, and who is allowed to merge. Juniors learn faster if the standards are in the repo instead of in one person's head, because the agent and the human read the same file. The lead still coaches: a green build is not understanding. The Rider walkthrough is that coaching, done in public.

## Coaching prompting and responsible AI

A useful prompt names the spec file, the unhappy status codes, and the files not to edit. `docs/ai/prompt-templates/` are the four we actually use: write a spec, implement a spec, write tests, review a PR. Responsible use is `docs/ai/responsible-ai.md`: no secrets, no real customer data, a human owns the merge. This repo can be pasted into a tool because the theaters are fictional. A production quoting database cannot.

## DI lifetimes

Scoped: `AppDbContext` and every service that takes it. One per request. Singleton: `TimeProvider.System`. Transient: `JwtDemoTokenIssuer`, because it holds no state and does not take the context. Captive dependency: registering `DemoAuthService` as a singleton would pin the first request's DbContext. Show `Program.cs` around the three comments.

## Middleware pipeline

Outermost is the exception handler, then forwarded headers (Cloud Run's proxy), then static files, routing, CORS only in Development, authentication, authorization, then endpoints. Authentication before authorization. No HTTPS redirect inside the container. `docs/walkthrough/01-program-and-middleware.md` has the line numbers.

## Async and await

`await` returns the thread until SQL responds. It is not a new thread. Pass the request `CancellationToken` into EF so a cancelled request aborts the command. `.Result` blocks a thread and wraps exceptions. We do not use `ConfigureAwait(false)` in this app; ASP.NET Core has no sync context. Domain methods like `Quote.Approve` stay synchronous because they do not do I/O.

## EF migrations and change tracking

`dotnet ef migrations add` diffs the entity model against `AppDbContextModelSnapshot` and writes a migration. We commit it. Production does not call `Migrate()` on startup; `docker run IMAGE --migrate` does. `AsNoTracking` means "do not snapshot these rows." The approve path does not use it, so `SaveChanges` can build an `UPDATE`. `rowVersion` on `Quote` is the concurrency token: the second writer gets 409.

## SQL Server indexes

`IX_WorkOrders_SiteId_Status` matches the dispatch filter (site, then status). `IX_WorkOrders_AssignedTechnicianId` matches the technician list. They are declared in `OnModelCreating` with a comment, and they show up in the `InitialCreate` migration. An index the query does not match is just write cost.

## REST status codes and versioning

201 with `Location` when a work order or quote is created. 200 when a transition returns the new body. 400 validation. 401 unknown token or bad password. 403 known user, wrong role or wrong assignment. 404 missing id. 409 illegal quote or work-order transition, or a stale rowversion. Versioning is the URL: `/api/v1/...`, package `Asp.Versioning.Mvc`. A v2 controller can sit beside v1. We do not version with a custom header in this demo.

## Authentication versus authorization

The JWT answers who. The policy answers which role. `EnsureVisible` answers whether this technician owns the row. Hiding the Approve button in React is not authorization; `Policies.ManagerOnly` on the action is. Jordan Hale (coordinator) gets 403 on approve. A request with no token gets 401. `docs/walkthrough/05-authentication-and-authorization.md`.
