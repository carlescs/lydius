# 0015 — Sign-in required to use the dashboard

Status: accepted (amends ADR 0005, 0006 and 0012)

## Context

Users and sign-in arrived with ADR 0012, but the dashboard's read endpoints stayed open: anyone who could reach the server could browse projects, analyses and findings, including file paths and the vulnerable code they point at. That was left as an open question in the plan. Findings are sensitive, and most deployments will not want them readable without an account.

## Decision

- **The read endpoints need a signed-in user or the admin key**: `GET /api/projects`, `/api/projects/{id}`, `/api/branches/{id}/analyses`, `/api/analyses/{id}` and `/api/analyses/{id}/findings` (the `Reader` policy). Any user may read; admins are not required. Without either the answer is 401. The admin key keeps working for automation; project tokens do not read the dashboard, they only upload and query advisories.
- **What stays open**: `/health/*`, `GET /api/info`, `GET /api/auth/session`, `POST /api/auth/sign-in` and `POST /api/setup/admin` (with its setup token, ADR 0013). The dashboard's static files stay open too: they hold no data.
- **The dashboard sends signed-out visitors to `/sign-in`**, with `?returnUrl=` back to the page they asked for (left out for the overview). Every route but `/setup` and `/sign-in` sits under the signed-in guard; a signed-in user who opens `/sign-in` goes to the overview. The header shows navigation only to signed-in users, and signing out ends on the sign-in page.
- **An expired session is noticed on the next API call**: an HTTP interceptor treats a 401 from any endpoint outside `/api/auth/` as the end of the session, forgets the user and sends them to sign in, coming back to the same page.
- **No setting to reopen reads.** A public read-only mode can be added later if someone needs it.

## Consequences

- Every person who looks at results needs an account; admins create them (`/users`). There is still no self-registration or SSO.
- Scripts that read the dashboard API must send the admin key.
