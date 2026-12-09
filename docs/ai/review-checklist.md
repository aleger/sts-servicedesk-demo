# Review checklist

Review against the requirement first. Style is second. A diff can be tidy and still do the wrong thing.

## 1. The requirement

- [ ] The spec's acceptance criteria are all present, including the ones that are easy to skip (status codes, who is forbidden, empty states).
- [ ] Nothing extra was invented that the spec did not ask for (a new status, a new role, a new package).
- [ ] Names match the spec. This codebase uses Coordinator, not Dispatcher. Quote status is Draft → Approved → Sent → Accepted or Rejected.

## 2. Things agents get wrong in this repo

- [ ] **Invented methods or packages.** Every NuGet and npm package resolves. Every API called exists on the version we pinned. No `dotnet add package Some.Package.That.Sounds.Right`.
- [ ] **Missing authorization.** A new endpoint has `[Authorize]` or an explicit `[AllowAnonymous]` with a reason. Manager actions use `Policies.ManagerOnly`. Coordinator actions use `Policies.CoordinatorOrManager`. A technician's "only my work orders" check is in the service, because a policy cannot see the row.
- [ ] **SQL built from strings.** No `FromSqlRaw`, `ExecuteSqlRaw`, or interpolated SQL. Filters are LINQ.
- [ ] **EF N+1.** A loop that queries per row is a bug. Lists are one projection. A single `Include` on one quote is acceptable.
- [ ] **Blocking `.Result` or `.Wait()`.** The method should be `async` and `await`, and it should pass the `CancellationToken`.
- [ ] **Swallowed exceptions.** An empty `catch`, or a `catch` that returns an empty list, hides a failure. Let `ProblemExceptionHandler` map it.
- [ ] **Secrets.** No connection string or signing key beyond the obvious `DEV-ONLY-NOT-A-SECRET` placeholder. Demo passwords are documented because the data is fictional; do not copy that into a real system.
- [ ] **Ignored team patterns.** New code uses the existing service, `TimeProvider`, ProblemDetails, and policies. It does not add a second clock, a second exception format, or minimal-API endpoints for a resource.
- [ ] **Tests that mirror the implementation.** A test that arranges a fake to return X and asserts X did not protect a behavior. Prefer a status transition, a total, or an HTTP status.
- [ ] **DI lifetimes.** DbContext stays scoped. `TimeProvider` stays singleton. Nothing scoped is injected into a singleton.
- [ ] **Wrong status codes.** 401 is not 403. 409 is for an illegal transition or a stale rowversion, not for a missing required field (that is 400). 201 needs `Location`.

## 3. After the requirement is satisfied

- [ ] The human reviewer can explain the diff out loud.
- [ ] Migrations are committed and are not applied on production startup.
