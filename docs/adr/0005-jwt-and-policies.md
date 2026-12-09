# ADR 0005 — JWT authentication and policy authorization

## Status

Accepted.

## Decision

Authentication is JWT bearer. The demo issues tokens from `POST /api/v1/auth/demo-token` for three seeded users. The signing key is configuration (`Jwt__SigningKey` or user-secrets). The committed value is an obvious placeholder and is refused when the process is serving HTTP outside Development.

Authorization is policies:

- `CoordinatorOrManager` — create and assign work orders, create and edit quotes, list staff.
- `ManagerOnly` — approve, send, accept, and reject quotes.

Claim type `role` is the enum name (`Technician`, `Coordinator`, `Manager`). `MapInboundClaims` is false so the JWT inbound map cannot rename `role` and fail the policy.

A technician reading someone else's work order is forbidden in `WorkOrderService`. That is resource authorization. The policy only knows the role.

## Why

The interview question is the difference between authentication and authorization. A single `[Authorize]` attribute cannot show it. A login endpoint plus two policies plus one row-level check can.

Passwords are PBKDF2 hashes. The demo password is documented because the users are fictional. The login error does not say whether the email existed.

## Consequences

Scalar is left on in every environment so the interview can call the API. A customer system would not. The comment in `Program.cs` says that.
