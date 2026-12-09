# ADR 0003 — One container on Cloud Run

## Status

Accepted.

## Decision

`src/Api/Dockerfile` builds the React app and the API into one image. The process listens on `PORT` (default 8080). Cloud Run gets one service. The SPA is static files plus a fallback to `index.html`. `/api` and `/health` that miss a route stay JSON.

## Why

A second Cloud Run service for the UI would mean CORS, a second deploy, and a second health check, for a demo that is one product. Serving the built files from `wwwroot` is the boring ASP.NET Core approach.

The container does not redirect HTTP to HTTPS. Cloud Run's proxy terminates TLS and calls the container on HTTP. A redirect would break the platform health check. `UseForwardedHeaders` runs so `Request.Scheme` follows `X-Forwarded-Proto`. Known networks are cleared because Cloud Run is not in Kestrel's default proxy list.

## Consequences

The Vite dev server is only for local UI work. It proxies `/api` to the API. Production does not run Vite.
