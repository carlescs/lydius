# 0003 — The API serves the dashboard

- Status: accepted
- Date: 2026-12-02

## Context

The dashboard is a static Angular build that only talks to the Lydius API. A separate nginx container for it meant one more image, a reverse-proxy config, and two moving parts for self-hosters.

## Decision

The API image builds the Angular app and copies it into `wwwroot`. ASP.NET Core serves the static files, and any other path without a file extension falls back to `index.html` for client-side routing. Unknown `/api/*` and `/health/*` paths still return 404, never the SPA page.

In development, `ng serve` (live reload, port 4200) stays the way to work on the UI, proxying `/api` to the API.

## Consequences

- One container and one origin: no CORS, and a single URL to expose.
- UI and API are released together under the same version.
- If the UI ever needs independent scaling or a CDN, the files can be served elsewhere again without code changes (`API_BASE_URL` in the web app).
