# Prompt: write a spec

Use this when the behavior is not written down yet. The agent writes a spec. It does not write the code in the same turn.

```
You are writing a spec for STS ServiceDesk. Read AGENTS.md, docs/standards/coding-standards.md,
and docs/specs/0001-work-orders-and-quotes.md so the new spec uses the same words.

Write docs/specs/NNNN-short-name.md. Do not change application code.

Include:
- The problem in a few sentences.
- Who can do it (Technician, Coordinator, Manager) and which existing policy enforces it.
- The API: method, route under /api/v1, request, response, and status codes
  (201, 200, 400, 401, 403, 404, 409 as applicable).
- Domain rules. Quote status changes belong on Quote, and invalid ones throw
  InvalidQuoteTransitionException (HTTP 409).
- Data changes and whether a migration is required.
- Acceptance criteria a reviewer can tick off, including one negative case.
- What is explicitly out of scope.

Use fictional examples only. Do not invent roles or statuses that 0001 does not already have
unless this spec adds them on purpose and says so.
```
