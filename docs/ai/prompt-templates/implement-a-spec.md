# Prompt: implement a spec

```
Implement the spec at docs/specs/NNNN-name.md. Read AGENTS.md and docs/standards/coding-standards.md first.

Rules for this repo:
- Controllers stay thin. Call the existing application service.
- Quote transitions go through Quote methods. Do not assign Status yourself.
- Register no new clock. Use the injected TimeProvider and pass GetUtcNow() into the entity.
- Authorize with Policies.CoordinatorOrManager or Policies.ManagerOnly.
- Reads are AsNoTracking projections. No string SQL. No .Result or .Wait().
- Add an EF migration with dotnet ef if the model changes. Do not call Migrate() on production startup.
- Cover the acceptance criteria with tests: unit tests for domain rules, an integration test
  for the HTTP status codes the spec names.
- Do not edit infra/ or .github/workflows/.
- Do not add a NuGet or npm package without confirming the current version exists.

When you are done, list the acceptance criteria and the test command output. Do not claim a criterion
you did not exercise.
```
