# Planted bugs (presenter only)

Do not put this file on the projector before the review. The draft PR **DEMO ONLY: AI first draft (do not merge)** is branch `demo/ai-first-draft-quote-search`. Its description does not list these defects. The review is supposed to find them.

The branch adds a quote search the way a careless first draft does. The foundation does not contain this endpoint.

## 1. EF N+1

`QuoteSearchService.Search` loads quotes, then for each quote runs `_db.Sites.First(...)` and a `QuoteLines` query.

**Fix:** one `AsNoTracking` query that projects `Site.Name` and `Lines.Sum(line => line.LineTotal)` the way `QuoteService.ListAsync` already does. No loop of queries.

## 2. `.Result`

The SQL query is `_db.Quotes.FromSqlRaw(sql).ToListAsync().Result`.

**Fix:** make the method `Task<IReadOnlyList<QuoteSummary>> SearchAsync(..., CancellationToken cancellationToken)` and `await` a LINQ query. Pass the token. Do not block.

## 3. String-concatenated SQL

The text is `"SELECT * FROM Quotes WHERE QuoteNumber LIKE '%" + term + "%' OR Notes LIKE '%" + term + "%'"`, passed to `FromSqlRaw`.

**Fix:** delete the SQL. Filter with LINQ (`EF.Functions.Like` or `Contains`) so the value is a parameter. This solution does not use raw SQL anywhere else.

## 4. Swallowed exception

The whole method sits in `try / catch (Exception) { return []; }`. A failure looks like "no quotes."

**Fix:** delete the try/catch. `ProblemExceptionHandler` already turns unexpected exceptions into 500 ProblemDetails and logs them.

## 5. Test that mirrors the implementation

`tests/Api.UnitTests/QuoteSearchTests.cs` builds a stub whose `Search` returns a list the test just created, then asserts the same list. It never checks a term, a total, or a status code.

**Fix:** delete that test. Add a test that a matching quote number is returned and a non-matching term is not, through `QuoteService` or through `GET /api/v1/quotes` with a filter. Behavior, not the stub's identity.

## 6. Missing authorization (also on the checklist)

`QuoteSearchController` has no `[Authorize]`. The other quote routes require `CoordinatorOrManager`.

**Fix:** put the action on `QuotesController`, which already has the policy, or add `[Authorize(Policy = Policies.CoordinatorOrManager)]` on the new controller. Anonymous search is not in spec 0001.

## What a good review sounds like

"The spec did not ask for search. Even if it had: this SQL is concatenated, the loop queries per row, `.Result` blocks, the catch hides errors, the test cannot fail for a wrong term, and the controller is anonymous. I would not merge it."
