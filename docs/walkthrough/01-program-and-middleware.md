# Program.cs and the middleware order

Open `src/Api/Program.cs`. It is the story of the process, top to bottom. There is no `Startup` class. .NET 6 and later use this file so a reader does not jump between two types.

## The host

Lines 22–31 read `PORT`. Cloud Run sets that variable to the port it will call. If we listened on 8080 while Cloud Run called 8081, every health check would fail and the revision would never go live. `UseUrls($"http://+:{port}")` binds all interfaces. The `+` matters inside a container; `localhost` would not accept the proxy's connection.

Lines 33–42 switch logging. In Development you get the normal console so Rider is readable. Everywhere else, including Testing and Production, each log line is one JSON object. Cloud Logging splits JSON fields. Plain text would be one blob.

Lines 44–67 refuse to boot without a connection string, and refuse to **serve HTTP** with the placeholder signing key unless the environment is Development. `--migrate` is allowed to use the placeholder, because that path exits before it listens. A migrate job should not need the JWT secret.

## Services, then the pipeline

Everything before `builder.Build()` (line 165) is registration. Nothing is handling a request yet. The pipeline is the `app.Use...` and `app.Map...` calls after that. Order is the order of the `Use` calls. The first `Use` is the outermost wrapper.

| Order | Call | Why it is here |
| --- | --- | --- |
| 1 | `UseExceptionHandler` (189) | So a throw further down still becomes ProblemDetails. If this were last, it would not see the exception. |
| 2 | `UseForwardedHeaders` (193) | Cloud Run terminates TLS. `X-Forwarded-Proto` tells us the public scheme was https. Location headers and OpenAPI URLs would otherwise say http. We do **not** call `UseHttpsRedirection`. The container port is HTTP on purpose; a redirect breaks the platform's health check. |
| 3 | `UseDefaultFiles` / `UseStaticFiles` (196–197) | The React build is files. They are served **before** authentication so the login page does not require a token. |
| 4 | `UseRouting` (199) | Chooses the endpoint. CORS, auth, and the fallback need that decision. |
| 5 | `UseCors` (201–204) | Only in Development. The Vite proxy makes it unnecessary most days. It sits before auth so a browser preflight (OPTIONS) is not rejected as anonymous. |
| 6 | `UseAuthentication` (207) | Turns the `Authorization: Bearer` header into a `ClaimsPrincipal`. |
| 7 | `UseAuthorization` (208) | Reads that principal and the `[Authorize]` policies. Swapping these two is a classic bug: authorization runs with an empty user and everything is 401. |
| 8 | `MapControllers`, OpenAPI, Scalar, health, fallback | Endpoints. Mapping them **after** `UseAuthorization` means the auth middleware actually wraps them. |

Health (`/health`, `/health/ready`) is not a controller. It is infrastructure. Liveness uses a predicate that selects no checks, so it does not open SQL Server. Readiness includes the check tagged `ready`, which is `AddDbContextCheck<AppDbContext>`.

The fallback (234) sends `index.html` for client routes like `/quotes/123`. If the path starts with `/api`, `/health`, `/openapi`, or `/scalar`, it returns JSON 404 instead of the HTML shell. Otherwise a typo in an API path looks like the React app loaded.

## Likely questions

**Why is there no `UseDeveloperExceptionPage`?** The interview should see the same ProblemDetails Cloud Run returns. The developer page would hide that. The handler logs the exception, so the stack is in the console, not in the HTTP body.

**Why is Scalar mapped in Production?** This image is a demo. The comment at line 212 says a customer API would limit it to Development. Leaving it on lets you show Scalar without a rebuild.

**What is `public partial class Program` at the bottom?** The integration tests use `WebApplicationFactory<Program>`. Top-level statements generate an internal `Program` class. The partial declaration makes it public so the test project can name it.
