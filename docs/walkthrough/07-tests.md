# Tests

## Unit tests (`tests/Api.UnitTests`)

They reference Domain only. No database, no web host.

- `QuoteMathTests` — multiplication, half-away-from-zero rounding (`1 * 10.005` is `10.01`), and the rejection of a zero quantity or a negative price. Decimal, not double, is why `1.5 * 95` is exactly `142.50`.
- `QuoteTransitionTests` — build a draft with `Quote.CreateDraft`, call `Approve`, `Send`, `Accept`, `Reject`. The illegal call throws `InvalidQuoteTransitionException` and the status does not change. Sending a draft is the case the API later maps to 409.
- `WorkOrderWorkflowTests` — the edges in `WorkOrderWorkflow`, including the ones that are forbidden.

These tests would still pass if someone rewrote the service, as long as the rule stayed on the entity. That is what we want. A test that only mocks `IQuoteService` and asserts the mock returned the arranged object would not catch a broken `Approve`.

## Integration tests (`tests/Api.IntegrationTests`)

`SqlServerFixture` starts `mcr.microsoft.com/mssql/server:2022-latest` with Testcontainers, then `DatabaseBootstrap.ApplyAsync` migrates and seeds. One container for the whole collection, so the tests do not each pay for a boot.

`WebApplicationFactory<Program>` hosts the real pipeline in memory. The fixture sets `ConnectionStrings__Default` and `Jwt__SigningKey` as environment variables **before** the host builds. `CreateBuilder` reads configuration before the factory's `ConfigureAppConfiguration` callback runs, and `appsettings.json` contains an empty connection string. Environment variables override JSON. That is also how Cloud Run will configure the process, so the test is not a back door.

The class `DeskEndpointTests` signs in through `POST /api/v1/auth/demo-token`. It does not forge a JWT.

| Test | What it proves |
| --- | --- |
| Coordinator opens a work order | 201 and a `Location` containing `/api/v1/work-orders/` |
| Manager approves a draft | 200 and status `Approved` |
| Manager sends a draft | 409, detail mentions Draft |
| No token | 401. Uses the factory's client. A `new HttpClient()` would try a real port and miss the test server. |
| Coordinator approves | 403. Authenticated, wrong policy. |
| Random work-order id | 404 |
| Blank title | 400 from the validation filter, before the service |
| Technician lists work orders | Every row is assigned to that technician |

## React (`src/web`)

`npm test` is `vitest run`. `QuoteActions.test.tsx` renders the component and checks the buttons:

- A manager on a Draft can click **Approve quote**, and Send is not offered.
- A coordinator on a Draft sees no Approve button.
- A manager on an Approved quote sees Send, not Approve.

`src/test/setup.ts` calls Testing Library's `cleanup` after each test. Vitest does not do that automatically. Without it, the first test's button is still in the document and the second test fails for a ghost node.

## Likely questions

**Why both unit and integration?** The unit test fails in milliseconds and names the rule. The integration test proves the policy, the status code, and the database agree. You do not need a container to know that Send rejects a Draft. You do need one to know the coordinator cannot call the endpoint.

**Why not the EF InMemory provider?** It does not enforce rowversions, decimal precision, or SQL Server indexes. It would pass tests that fail on the real engine. Testcontainers is slower and honest.
