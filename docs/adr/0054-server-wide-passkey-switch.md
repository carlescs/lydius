# 0054 — Server-wide passkey switch

Status: accepted (amends ADR 0017)

## Context

Passkeys (ADR 0017) were always offered. Some teams want people to sign in only through their identity provider (ADR 0053) or with passwords, for example because their policy keeps credentials in one place or their users' devices are not managed.

## Decision

- **Admins turn passkeys on or off in Settings → Sign-in.** The switch is `ServerSettings.PasskeysEnabled`, changed with `PATCH /api/admin/settings` `{ passkeysEnabled }`, like the MCP switch (ADR 0031): it takes effect without a restart. It is **on by default**: the migration adds the column with `true` for servers that already have settings, and a missing row reads as on. Turning it off asks for confirmation, since people who sign in only with passkeys lose their way in.
- **While off, the server refuses passkey sign-in and registration** with 403: `POST /api/auth/passkey/options`, `POST /api/auth/passkey/sign-in` (also for a challenge started before the switch), `POST /api/auth/passkeys/options` and `POST /api/auth/passkeys`.
- **Stored passkeys are kept**, so turning passkeys on again brings them back. Users can still list and remove theirs on their account page.
- **Passkeys do not count as a way to sign in while off**: disconnecting a provider is refused when the user would be left with only passkeys, and removing a passkey is never refused for being the last way in, since it signs nobody in.
- **`GET /api/auth/passkey/status` (open) → `{ enabled }`** tells the sign-in page whether to show the passkey button and ask the browser for passkey autofill, and the account page whether to offer adding one. It is a separate endpoint rather than part of `/api/info`, which needs no database, or of the session, which the dashboard keeps for the whole visit.

## Consequences

- Users who signed in only with passkeys need an admin to set a password for them (Users), or a connected provider, before passkeys are turned off.
- The dashboard reads the switch when a page opens: a sign-in page left open while an admin turns passkeys off still shows the button, and the server refuses the attempt.
