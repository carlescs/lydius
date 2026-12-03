# 0013 — Setup token for the first-run assistant

Status: accepted (amends ADR 0012)

## Context

ADR 0012 left the setup assistant open to anyone who could reach the server until the first admin existed. A server exposed before someone finished setup could be claimed by a stranger.

## Decision

- **`POST /api/setup/admin` requires a setup token.** Without it, or with a wrong one, the answer is 403 and nothing is created. Proving you can read the server's log or configuration is proving you operate it.
- **The token comes from `Lydius:SetupToken` when set** (for automated deployments). Its value is never logged; the log only says to use that setting.
- **Otherwise the API generates one**: 20 characters from an alphabet without look-alikes (`0/O`, `1/I/L`), in groups of four (`XXXX-XXXX-XXXX-XXXX-XXXX`, about 99 bits). It is compared ignoring case, spaces and dashes, in constant time.
- **It is stored in PostgreSQL** (`setup_tokens`, at most one row), created with `INSERT … ON CONFLICT DO NOTHING`. Every API replica therefore logs and accepts the same token, and a restart keeps it.
- **It is logged as a warning**, `Lydius has no users yet. Open the dashboard and enter this setup token …`:
  - at every startup while there are no users (a background service, after migrations);
  - when `GET /api/auth/session` has to generate it, for example because the database was not ready at startup.
- **It is deleted** in the same transaction that creates the first admin, so it never works again. Sign-in and setup share the rate limit from ADR 0012, so it cannot be guessed.

## Consequences

- Anyone with access to the API's logs during setup can create the first admin. Logs are usually less exposed than the dashboard, but log shipping to a shared system makes them less private; use `Lydius:SetupToken` there.
- The dashboard's welcome step explains where to find the token (`docker compose logs api | grep "setup token"`).
- If the token is lost from the logs, restarting the API logs it again.
