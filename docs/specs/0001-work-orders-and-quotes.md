# 0001 — Work orders and quotes

Status: implemented by the foundation.

## Problem

A coordinator opens a work order against equipment at a fictional theater and drafts a quote. A manager approves the draft before anyone sends it. A technician updates the work assigned to them.

## Roles

| Role | Work orders | Quotes |
| --- | --- | --- |
| Technician | List and update only the orders assigned to them. Cannot create, assign, or cancel. | No access. |
| Coordinator | Create, assign, list all, transition (including cancel). | Create and edit drafts. Cannot approve, send, accept, or reject. |
| Manager | Everything a coordinator can do. | Everything a coordinator can do, plus approve, send, accept, and reject. |

Policies on the controllers: `CoordinatorOrManager` and `ManagerOnly`. The "assigned to me" rule is a check in `WorkOrderService`, because the role policy cannot see the row.

Authentication is a JWT from `POST /api/v1/auth/demo-token`. That endpoint is demo-only. It checks one of three seeded users. The signing key comes from configuration.

## Work orders

Status graph, in `WorkOrderWorkflow`:

- Open → Scheduled or Cancelled
- Scheduled → InProgress or Cancelled
- InProgress → Completed or Cancelled
- Completed and Cancelled are terminal

Open → Scheduled also requires an assigned technician. If not, **409**. A technician who tries to cancel gets **403**.

| Method | Route | Who | Success |
| --- | --- | --- | --- |
| GET | `/api/v1/work-orders` | Any signed-in user. Technicians are filtered to their assignments. | 200, paged |
| GET | `/api/v1/work-orders/{id}` | Signed-in. Technician must be the assignee. | 200 or 403 or 404 |
| POST | `/api/v1/work-orders` | Coordinator or Manager | 201 and `Location` |
| POST | `/api/v1/work-orders/{id}/assignment` | Coordinator or Manager | 200 |
| POST | `/api/v1/work-orders/{id}/transitions` | Signed-in, with the rules above | 200 or 409 or 403 |

A blank title is **400**. An unknown id is **404**. No token is **401**.

## Quotes

Status graph, methods on `Quote`:

- Draft → Approved (`Approve`)
- Approved → Sent (`Send`)
- Sent → Accepted (`Accept`) or Rejected (`Reject`)

Nothing moves backward. `Status` has a private setter. An illegal call throws `InvalidQuoteTransitionException`, which becomes **409** ProblemDetails. Approving with no lines is also 409. Editing lines after the quote leaves Draft is 409.

Only a **Manager** may approve, send, accept, or reject. That is `Policies.ManagerOnly` on:

- `POST /api/v1/quotes/{id}/approve`
- `POST /api/v1/quotes/{id}/send`
- `POST /api/v1/quotes/{id}/accept`
- `POST /api/v1/quotes/{id}/reject`

A coordinator who calls approve gets **403** even though they may `POST /api/v1/quotes` and `PUT /api/v1/quotes/{id}`.

Each mutating call sends the `rowVersion` from the last read. A stale token is **409** from EF's concurrency check.

Line total is `decimal`, rounded half away from zero to two places, persisted on the line. The quote total is the sum. The client preview is not the authority.

## Sites and staff

`GET /api/v1/sites` and `GET /api/v1/sites/{id}/equipment` are available to any signed-in user. The catalog is seeded. This spec does not add theaters.

`GET /api/v1/staff` is coordinator or manager, so the assign form can list technicians. The projection does not include the password hash.

## Other acceptance criteria

- `GET /health` does not touch the database. `GET /health/ready` fails when SQL Server is down.
- Enums are JSON strings.
- Lists are paged and projected. Work orders are indexed on `(SiteId, Status)` and on `AssignedTechnicianId`.
- Migrations are committed. Production startup does not apply them. `dotnet run --project src/Api -- --migrate` and `docker run IMAGE --migrate` do.
- Development may apply them when `Database:ApplyMigrationsOnStartup` is true.
- Demo data is fictional and inserted only when the site table is empty.

## Out of scope

Quote expiration. That is [0002](0002-quote-expiration.md). Do not add `ExpiresOn` as part of 0001.
