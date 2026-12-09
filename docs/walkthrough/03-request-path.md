# A request: controller, service, entity, EF

Follow a manager approving a quote. The UI posts:

`POST /api/v1/quotes/{id}/approve` with `{ "rowVersion": "..." }` and `Authorization: Bearer ...`.

## 1. Routing and authorization

`QuotesController` is `[Route("api/v{version:apiVersion}/quotes")]` and `[ApiVersion("1.0")]`. The URL segment selects v1. The class has `[Authorize(Policy = Policies.CoordinatorOrManager)]`. The `Approve` action adds `[Authorize(Policy = Policies.ManagerOnly)]`. Both must pass. A coordinator is authenticated and may use the controller, and still gets **403** on this action. A missing token gets **401** from the JWT middleware and never enters the action.

The action is a few lines: call `IQuoteService.ApproveAsync` and return `Ok`. It does not know the status graph.

## 2. The service

`QuoteService.ApproveAsync` calls `TransitionAsync`, which:

1. Loads the quote with `Include(q => q.Lines)`. That is one SQL statement with a join. `Approve` reads `Lines.Count`, so the lines have to be in memory. This is not N+1. N+1 would be a query per quote inside a loop.
2. Copies the caller's `rowVersion` onto the EF original value (`SetOriginalRowVersion`). The `UPDATE` will require that version.
3. Calls `quote.Approve(_clock.GetUtcNow())`.
4. `SaveChangesAsync`.
5. Re-reads through `GetAsync`, which is `AsNoTracking` and projects into `QuoteDetail`. The response is not the entity. The password hash cannot leak from a quote query because the query never selects `StaffMember.PasswordHash`.

## 3. The entity

`Quote.Approve` in `src/Domain/Entities/Quote.cs`:

- If the status is not Draft, throw `InvalidQuoteTransitionException`.
- If there are no lines, throw the same.
- The comment under those checks is where spec 0002 will look at `ExpiresOn`. It is not implemented.
- Only then assign `Status = Approved` and `ApprovedAt`.

`Status` has a private setter. The service cannot write `quote.Status = QuoteStatus.Sent` and skip approval. EF can still set the property when it reads a row; that is materialization, not a business decision.

## 4. The status code

`ProblemExceptionHandler` maps `InvalidQuoteTransitionException` to **409** with a ProblemDetails body. The domain exception does not mention HTTP. The host does. A stale `rowVersion` throws `DbUpdateConcurrencyException` during `SaveChanges` and is also 409, with a fixed message that does not include SQL.

Sending a draft fails the same way: `Send` only allows Approved → Sent. The integration test `Sending_a_draft_is_a_conflict` covers that.

## Work orders are slightly different

`WorkOrderWorkflow.CanTransition` is a pure function of two statuses. `WorkOrderService.TransitionAsync` throws `ConflictException` (also 409) when the edge is illegal, and `ForbiddenException` (403) when a technician cancels. There is no extra precondition coming in a follow-up spec, so the rule did not need to move onto the entity. If an interviewer asks why the two features differ, that is the answer.

## Likely questions

**Why return the detail after save instead of mapping the tracked entity?** One mapping (`GetAsync`) is used for reads and writes, so the JSON shape cannot drift. The extra `SELECT` is cheap next to the bug of two mappers.

**Why 409 and not 400 for a bad transition?** 400 means the request was nonsense (blank title). 409 means the request was well formed and the resource is in a state that refuses it. The client reloads; it does not fix a typo.
