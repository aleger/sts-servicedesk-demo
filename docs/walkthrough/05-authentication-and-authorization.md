# Authentication versus authorization

Authentication answers "who is this?" Authorization answers "what may they do?"

## Authentication

`DemoAuthService.SignInAsync` loads a `StaffMember` by email and checks a PBKDF2 hash (`Pbkdf2PasswordHasher`). The hash is not a secret in source; the salt is stored with the hash. A missing email still runs a verify against a dummy hash so the response time does not reveal which emails exist. The error string is the same either way: "The email or password is not recognized." That is **401**, via `UnauthorizedAppException`.

`JwtDemoTokenIssuer.Issue` builds a JWT. Claims are the short names `sub`, `email`, `name`, and `role`. `role` is `Technician`, `Coordinator`, or `Manager`. Expiry is `_clock.GetUtcNow()` plus `Jwt:LifetimeMinutes` (eight hours, so a 30-minute demo does not expire).

`AddJwtBearer` in `Program.cs` validates issuer, audience, lifetime, and signature. `MapInboundClaims = false` is the line to linger on. The default JWT handler renames inbound claims to long SOAP-era URIs. If we looked for a claim named `role` and the handler had renamed it, `RequireRole` would not see it and a good token would get **403**. Turning the map off means the name we wrote is the name we read. `RoleClaimType = "role"` matches.

`HttpCurrentUser` reads those claims when a property is used, not in the constructor. The demo login action sits on a controller that also exposes `GET /api/v1/me`. Constructing that controller for an anonymous login must not throw just because no one is signed in yet.

The placeholder key is in `appsettings.json` and in `DevJwt.PlaceholderSigningKey`. Development may serve with it. Any other environment that is actually listening may not. Production sets `Jwt__SigningKey`.

## Authorization

Policies are named in `src/Api/Auth/Policies.cs` and registered next to `AddAuthorization`:

- `CoordinatorOrManager` requires role Coordinator or Manager.
- `ManagerOnly` requires Manager.

`[Authorize]` with no policy means "any valid token." Work-order reads use that. Quote writes that move money use `ManagerOnly`.

Resource check, separate from the policy: `WorkOrderService.EnsureVisible`. A technician with a valid token who asks for someone else's order gets **403** from `ForbiddenException`. The policy could not do that; it never loads the row.

The React app hides Approve from non-managers (`QuoteActions`). That is a convenience. The API still enforces it. Hiding a button is not authorization. The integration test signs in as Jordan Hale and posts approve, and expects 403.

## Likely questions

**Why not ASP.NET Identity?** Three demo users do not need the Identity schema, cookies, and UI. A staff table, a hash, and a JWT are small enough to read in the interview. The walkthrough can say Identity is what you would use with real account recovery.

**Where does 401 come from if our handler is not involved?** The JWT middleware challenges before the action. It does not throw `UnauthorizedAppException`. Wrong password does throw, and the handler maps it. Both are 401. 403 is reserved for "we know who you are, and the answer is no."

**Why is the demo login always available?** The React app and Scalar need it, including in the container. It is named `demo-token` and the XML comment says not to copy it. The users are seeded fiction.
