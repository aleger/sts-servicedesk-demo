# Coding standards

Written so a reviewer can point at a file and say which rule it broke.

## Shape of a change

- A controller action validates input, calls one service method, and returns a status code. It does not query `IAppDbContext`.
- A service method is a single use case. If it needs three screens of private helpers, split the type.
- Constructors assign dependencies to fields. No service locator (`GetRequiredService` inside a use case). `Program.cs` and `DatabaseBootstrap` are the composition root and may resolve from a scope.
- Comments say why: a lifetime, an index, a security choice. Do not comment the assignment on the next line.

## HTTP

| Situation | Status |
| --- | --- |
| Created a work order or quote | 201 and a `Location` header |
| Updated or transitioned | 200 with the new representation |
| Bad JSON or a failed data annotation | 400 |
| Missing or invalid JWT, or unknown demo password | 401 |
| Authenticated, wrong role or wrong assignment | 403 |
| Id does not exist | 404 |
| Illegal status change, stale `rowVersion` | 409 ProblemDetails |
| Unexpected exception | 500 ProblemDetails with no exception text |

Quote transitions that throw `InvalidQuoteTransitionException` are 409. Do not map them to 400. The body was valid; the row's state refused it.

## Dependency injection

| Registration | Lifetime | Why |
| --- | --- | --- |
| `AppDbContext` / `IAppDbContext` | Scoped | One unit of work per request |
| `TimeProvider.System` | Singleton | No per-request state |
| `IDemoTokenIssuer` | Transient | Stateless; depends only on singletons |
| Services and `ICurrentUser` | Scoped | They use the context or the request |

A singleton must not take a scoped service. That is a captive dependency: the first request's context would be reused for every later request.

## Data

- `AsNoTracking()` on queries that do not call `SaveChanges`.
- `Select` into a record for lists and details. The SQL then returns columns, not full entities, and navigation properties do not lazy-load (lazy loading is off).
- Page lists. Page size is 1–100.
- Indexes are declared in `OnModelCreating` with a name and a comment that names the query.
- `Quote.RowVersion` is a SQL Server `rowversion`. The client sends it back. `SetOriginalRowVersion` makes the `UPDATE` match that value.
- Do not store money in `double`.

## Time

`TimeProvider` is the clock. `Quote.Approve` and the other transition methods receive the instant from the service, which read `_clock.GetUtcNow()`. Tests pass a fixed `DateTimeOffset`. A new feature that records "now" follows that path.

## Quotes

The legal graph is Draft → Approved → Sent → Accepted or Rejected. It lives in `Quote`, not in a second helper that can drift. `Status` has a private setter so application code cannot jump the graph. EF Core can still set it when materializing a row.

Approving, sending, accepting, and rejecting require the `ManagerOnly` policy. Creating and editing a draft require `CoordinatorOrManager`.

## Tests

- Unit tests call `QuoteMath` and `Quote.Approve` / `WorkOrderWorkflow`. They do not mock the method under test.
- Integration tests go through HTTP: one happy path, 401, 403, 404, 400, and the 409 for sending a draft.
- React tests use Vitest and Testing Library. `npm test` runs them. Assert what the user can see and do (a manager sees Approve on a draft; a coordinator does not).

## Names

Roles: Technician, Coordinator, Manager. There is no Dispatcher. Demo people are Alex Rivera, Jordan Hale, and Morgan Ellis, on `@demo.servicedesk.test`.
