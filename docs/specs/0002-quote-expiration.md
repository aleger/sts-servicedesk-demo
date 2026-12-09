# 0002 — Quote expiration

Status: **approved, not implemented.** This is the live interview change. The foundation deliberately stops short of it.

## Problem

A draft can sit until the price is stale. A manager should not be able to approve it after the validity date. The manager can move that date before approving.

## Rules

- Add nullable `DateOnly? ExpiresOn` on `Quote`. Null means "no expiry". Existing rows stay null, and `Approve` still succeeds for them. That preserves 0001 behavior.
- On create, set `ExpiresOn` to the UTC date of the injected `TimeProvider` instant plus `Quotes:DefaultValidityDays`.
- Configuration:

```json
"Quotes": { "DefaultValidityDays": 30 }
```

Bind it to a small options class. If the value is missing, use 30. Refuse to start if it is outside 1–365.

- In `Quote.Approve(DateTimeOffset utcNow)`, after the status check and the "has lines" check, and **before** `Status` is assigned: if `ExpiresOn` has a value and that date is earlier than `DateOnly.FromDateTime(utcNow.UtcDateTime)`, throw `InvalidQuoteTransitionException` with a message that the quote expired. Status stays Draft. The existing exception handler already returns **409** ProblemDetails. Do not add a second mapper.
- Do not block `Send`, `Accept`, or `Reject` on expiry. The gate is approval.
- Do not call `DateTime.Now`. The service passes `_clock.GetUtcNow()`.

There is a comment in `Quote.Approve` marking this insertion point.

## API

`PATCH /api/v1/quotes/{id}/expiry`

- Auth: `Policies.ManagerOnly`. A coordinator gets **403**.
- Body: `{ "expiresOn": "2026-12-31", "rowVersion": "..." }`. `expiresOn` is required. Any calendar date is allowed, including a past date, so a demo can force the 409.
- Only a Draft may change. Add `Quote.ChangeExpiry(DateOnly expiresOn, DateTimeOffset utcNow)` and throw `InvalidQuoteTransitionException` otherwise (**409**).
- Stale `rowVersion` is **409**, same as the other quote writes.
- Success is **200** with the quote detail, now including `expiresOn`.

`GET /api/v1/quotes/{id}` returns `expiresOn`.

## UI

On the quote detail page, show the date. When the signed-in user is a manager and the status is Draft, show a date field that PATCHes the endpoint and then reloads the quote.

## Migration

```bash
dotnet tool restore
dotnet ef migrations add QuoteExpiration --project src/Infrastructure --output-dir Persistence/Migrations
```

Commit the migration. Do not call `Migrate()` from production startup. Local Development still applies migrations when the existing flag is true.

## Tests

- Unit: approving an expired draft throws, and `Status` is still Draft.
- Unit: approving a draft whose `ExpiresOn` is today or later succeeds.
- Unit: approving a draft with null `ExpiresOn` succeeds.
- Integration: manager PATCH then approve of a past date returns 409; a coordinator PATCH returns 403.

## Out of scope

- No new status.
- No change to who may approve (still Manager only).
- No email when a quote is about to expire.
- Do not expire quotes with a background job.
