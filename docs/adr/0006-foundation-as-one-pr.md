# ADR 0006 — The foundation is one pull request

## Status

Accepted.

## Decision

The first PR contains the solution, the four layers, the React app, tests, migrations, and the team context files. Later changes stay small and each cite a spec.

## Why

There is no behavior to split until the skeleton exists. A PR that adds an empty Domain project does not give a reviewer a request path. One foundation PR is the exception. Spec 0002 (quote expiration) is the example of a later change: one rule, one endpoint, one migration, reviewed on its own.

The agentic loop the interview shows is: spec, agent, human review against the spec, CI, merge. That loop is pointless on the empty repo and starts with 0002.

## Consequences

Reviewers of the foundation check that the structure matches `AGENTS.md` and that 0001's acceptance criteria hold. They do not expect 0002 to be implemented. `docs/demo/planted-bugs.md` belongs to the presenter; the follow-up draft PR is the review exercise and must not describe its own defects.
