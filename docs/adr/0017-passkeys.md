# 0017 — Passkeys for dashboard sign-in

Status: accepted (amends ADR 0012)

## Context

Dashboard users sign in with a user name and password (ADR 0012). Passwords can be phished, reused and guessed. Browsers, operating systems and password managers now support passkeys (WebAuthn discoverable credentials): a key pair whose private half never leaves the user's device and only works on the site that created it.

## Decision

- **Users add passkeys from their account page** and then sign in with "Sign in with a passkey", or by picking the passkey from the user name field's autofill suggestions (conditional mediation). No user name is needed: passkeys are discoverable credentials. Passwords stay. Every account still has one, and the setup assistant still creates the first admin with a password.
- **Verification uses ASP.NET Core Identity's `PasskeyHandler<User>`**, which is part of the shared framework, so there is no third-party WebAuthn library. As with password hashing, Lydius does not take on the rest of Identity. `PasskeyUserStore` is a read-only `IUserPasskeyStore<User>` over Lydius's own tables, and the endpoints write users and passkeys themselves, so Identity cannot change a user behind `UserAccounts`' rules.
- **Passkeys live in PostgreSQL** (`user_passkeys`): the credential id (primary key, unique across users), user, name, COSE public key, sign count, transports, flags (user verified, backup eligible, backed up), the registration's attestation object and client data, and the created and last-used times. They are deleted along with their user.
- **Options**: user verification and resident keys are *required*, since a passkey replaces the password; attestation is `none`, because Lydius does not restrict authenticator models. ES256, RS256 and the handler's other default algorithms are accepted.
- **Relying party**: the RP ID is the host of `Lydius:PublicUrl` when set, otherwise the request's host. The only accepted origin is that URL's scheme and authority (or the request's), never a cross-origin frame. Behind a TLS-terminating reverse proxy, set `Lydius:PublicUrl`: otherwise the API sees `http` and refuses the browser's `https` origin. A passkey only works for the host it was created on, so changing the public host makes existing passkeys unusable. Both options endpoints compare the page's `Origin` header, which browsers send with every POST, with the origin passkeys are made for. On a mismatch they answer 409, naming the value `Lydius:PublicUrl` needs, and log a warning. A proxy that does not pass on the public host would otherwise make the browser refuse the passkey with only a vague error. Requests without an `Origin` header (scripts, tests) are not checked.
- **Ceremony state** (the challenge) is kept between the options call and the browser's answer in a short-lived (5 minutes), Data Protection–encrypted, HttpOnly `SameSite=Strict` cookie, `lydius.passkey`, on `/api/auth`. Each answer takes the state and deletes the cookie, so a challenge works once and only in the browser that asked for it. Registration state is also bound to the user who requested it.
- **Endpoints**
  - `POST /api/auth/passkey/options` (open): request options for a discoverable credential.
  - `POST /api/auth/passkey/sign-in` (open, sign-in rate limit): the credential's `toJSON()`. On success the user gets the usual session cookie; the passkey's sign count, backup state and last-used time are updated.
  - `GET /api/auth/passkeys`, `POST /api/auth/passkeys/options`, `POST /api/auth/passkeys` (`{ name, credential }`, sign-in rate limit), `DELETE /api/auth/passkeys/{id}` (base64url credential id): the signed-in user's own passkeys. An account has at most 20.
- **The options endpoints are not rate limited.** They check nothing, and the sign-in page asks for options on every visit to offer passkeys in autofill. Counting them would use up the sign-in budget.
- **Removing a passkey ends the user's other sessions** (a new security stamp), as a password change does, because a removed passkey may be on a lost device. The current session gets a fresh cookie.
- **The dashboard** uses the browser's JSON helpers (`PublicKeyCredential.parseRequestOptionsFromJSON`, `parseCreationOptionsFromJSON`, `toJSON()`) behind `WebAuthnService`. Browsers without them are not offered passkeys and keep signing in with passwords. A cancelled browser prompt is not an error. Browsers refuse passkeys on IP addresses and on pages that are not secure (anything but HTTPS or localhost). The dashboard checks this first and says what to open instead, for example `http://localhost:5080` rather than `http://127.0.0.1:5080`. When the browser refuses anyway, the page shows its reason, not a generic error. Background autofill requests show an error only when the server refuses a passkey the user picked.
- **The sign-in and setup pages** get a split layout on wide screens: a brand panel on the left and the page centred on the right. Phones keep a brand bar above the page.

## Consequences

- Admins cannot see or remove other users' passkeys. Deleting a user removes theirs, and an admin who resets a password does not remove passkeys.
- Passkey-only accounts (no password) and passkeys for the first admin in the setup assistant are not supported yet.
- API tests use an in-memory software authenticator (P-256, `none` attestation) so that the real verification runs without a browser.
