# Prompt: write tests

```
Add tests for the behavior in docs/specs/NNNN-name.md. Read the spec's acceptance criteria
and the existing tests in tests/Api.UnitTests and tests/Api.IntegrationTests.

Test behavior, not structure:
- A quote total, a legal transition, and an illegal transition (exception message and unchanged status).
- HTTP: the success status the spec names, plus 401, 403, 404, or 409 if the spec names them.
- Do not mock the method under test and assert the mock's return value.
- Integration tests use the WebApplicationFactory and the shared SQL Server fixture. Sign in
  through POST /api/v1/auth/demo-token with DemoAccounts. Do not hardcode a JWT.
- Pass CancellationToken. None. Do not use .Result.

React changes get a Vitest + Testing Library test that clicks or queries a role. `npm test` must pass.

Do not change production code unless a test reveals the spec is unimplemented. If you change it, say why.
```
