# Responsible use of AI tools

This demo uses fictional data so the interview can show the rules without touching a customer.

## Secrets

- Do not paste connection strings, signing keys, user-secret files, or Cloud credentials into a prompt.
- The placeholder `DEV-ONLY-NOT-A-SECRET-do-not-use-outside-local` is not a secret. A real `Jwt__SigningKey` is.
- Do not ask an agent to print an environment variable to "check it is set."

## Customer data

- Do not put production database dumps, theater names from a real chain, ticket data, or employee records into this repo or into a prompt.
- Seed data stays fictional: Rivergate, Lakeside, Prairie Lantern, Cedar & Main, and the three demo staff.
- If a prompt would need a real customer's quote to be useful, describe the shape of the data instead of pasting it.

## What may be pasted into an AI tool

- Source from this repository.
- The spec under `docs/specs/`.
- Failing test output and build logs, after you remove connection strings.
- The review checklist.

## What the tool does not own

- An agent may open a pull request. A person compares it to the spec and is accountable for the merge.
- CI, tests, and a human approval are the gate. A green agent run is not approval.
- If the model invents a package, a method, or a status code, the reviewer rejects it. See `docs/ai/review-checklist.md`.

## Prompting

- Point the agent at a spec file. Do not say "build quoting" and hope.
- Ask for the unhappy paths (401, 403, 404, 409) in the same prompt as the happy path.
- Tell the agent which files not to touch (`infra/`, `.github/workflows/`).
