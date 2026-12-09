# ADR 0007 — TypeScript 6.0.3 for the web app

## Status

Accepted.

## Decision

`src/web` uses TypeScript 6.0.3 for `tsc` and for ESLint. Build, `typecheck`, and typed lint rules share that one compiler. The app does not use TypeScript 7.0.2.

## Why

A supported toolchain beats the newest compiler the linter cannot load. typescript-eslint 8.75.0 declares a peer dependency of `typescript >=4.8.4 <6.1.0` (https://typescript-eslint.io/users/dependency-versions/). 6.0.3 is the newest release inside that range.

TypeScript 7.0.2's package root exports a version module, not the compiler API `@typescript-eslint/typescript-estree` calls. `npm ci` then fails with ERESOLVE, and installing past the peer check crashes while linting. https://github.com/typescript-eslint/typescript-eslint/issues/12518 was closed as not planned for that reason. https://github.com/typescript-eslint/typescript-eslint/issues/10940 tracks using the TypeScript 7 API once it exists.

## Consequences

`npm run typecheck` and the `tsc --noEmit` step in `build` run TypeScript 6.0.3. `npm run lint` is `eslint .` with `recommendedTypeChecked`, `projectService`, and the React hooks recommended rules.

Revisit this ADR when a typescript-eslint release extends its `typescript` peer range to include 7.x — the work tracked in issue #10940. Until that release is current, do not bump `src/web` to TypeScript 7 to follow the `latest` tag.
