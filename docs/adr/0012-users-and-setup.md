# 0012 — Users, sign-in and the setup assistant

Status: accepted; the setup assistant now needs a setup token (ADR 0013)

## Context

Until now the server knew no people: an admin key from configuration managed projects, CI tokens uploaded analyses and the dashboard was read-only and open (ADR 0005). Triage and managing projects from the dashboard need to know who is acting, and a fresh installation needs a way to get its first administrator without editing configuration.

## Decision

- **Users live in PostgreSQL** (`users`): user name (unique ignoring case, letters, digits and `. _ - @`), optional display name, password hash, admin flag, security stamp, created and last sign-in times. Passwords (8–256 characters) are hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2), without taking on the rest of Identity.
- **Sign-in uses a session cookie** (`lydius.session`): HttpOnly, `SameSite=Strict`, 7 days sliding. The dashboard is served from the API's origin (ADR 0003) and `ng serve` proxies `/api`, so the cookie is always first-party. `SameSite=Strict` plus JSON request bodies is the CSRF protection; there is no antiforgery token. The cookie handler answers 401/403 instead of redirecting.
- **Every request with a session re-reads the user.** A deleted user, a new password (which changes the security stamp) or a removed admin role takes effect at once. Changing your own password keeps the current session and ends the others.
- **Data Protection keys are stored in PostgreSQL** (`data_protection_keys`), so cookies survive restarts and every API replica accepts them.
- **The setup assistant.** While the `users` table is empty, `GET /api/auth/session` reports `setupRequired: true` and the dashboard sends every page to `/setup`: a welcome, the first admin account, then next steps. `POST /api/setup/admin` creates that admin and signs them in; it runs under a PostgreSQL advisory lock, so two browsers racing through it create one admin, and it answers 409 once any user exists. ~~The assistant is open to anyone who reaches the server until it is completed.~~ Superseded by ADR 0013: it asks for a setup token from the API's log or configuration.
- **Endpoints**
  - `GET /api/auth/session` (open): `{ user, setupRequired }`.
  - `POST /api/auth/sign-in`, `POST /api/auth/sign-out`, `POST /api/auth/password` (signed in; needs the current password).
  - `POST /api/setup/admin` (while there are no users, with the setup token; ADR 0013).
  - `/api/admin/users`: list, create, `PATCH` (display name, admin), reset password, delete.
- **`/api/admin/*` accepts the admin key or a signed-in admin.** The key stays for automation and recovery; signed-in users who are not admins get 403.
- **Guard rails**: the last admin cannot be demoted or deleted, and admins cannot demote or delete themselves. These checks share the setup's advisory lock, so concurrent changes cannot leave no admin.
- **Sign-in and setup are rate limited** per client address (`Lydius:SignInAttemptsPerMinute`, default 10). Unknown user names are hashed against a dummy hash so they take as long as wrong passwords.

## Consequences

- Read endpoints are still open (ADR 0005, 0006); users only gate admin actions for now. Requiring sign-in to read is a later decision (open question in the plan).
- Behind a reverse proxy every client shares one rate-limit partition unless forwarded headers are configured.
- A lost last admin password is recovered with the admin key: `POST /api/admin/users/{id}/password`.
- There is no self-registration, SSO or password reset by email.
