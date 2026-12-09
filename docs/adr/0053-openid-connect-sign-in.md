# 0053 — Sign-in with OpenID Connect providers

Status: accepted (amends ADR 0012 and ADR 0017)

## Context

Teams already sign in to their tools through an identity provider (Keycloak, Microsoft Entra ID, Google, Authentik...). Lydius had only local passwords (ADR 0012) and passkeys (ADR 0017), so every person needed an account that an admin made by hand and a password to remember.

## Decision

- **Admins set up providers in Settings → Sign-in**, not in configuration files, so they come and go without a restart. There can be several. Each provider has a name (shown on its "Sign in with …" button), an issuer URL, a client ID, an optional client secret (none for a public client), scopes (`openid profile email` by default; `openid` is always added), an on/off switch and a switch for **creating users automatically**. Saving checks that the issuer's `/.well-known/openid-configuration` can be read and lists authorization and token endpoints. Issuers must use https, except on loopback hosts (development).
- **Client secrets are encrypted at rest** with Data Protection, whose keys live in PostgreSQL (ADR 0012), and are never sent back: answers say only whether one is set. A `PATCH` without `clientSecret` keeps it, an empty string removes it.
- **The flow is the authorization code flow with PKCE (S256), a `state` and a `nonce`**, written against `Microsoft.IdentityModel` (discovery and keys through `ConfigurationManager`, ID token validation through `JsonWebTokenHandler`), not the ASP.NET Core OpenID Connect handler, whose schemes are fixed at startup. The ID token's issuer, audience, signature, lifetime (2 minutes' skew), nonce and, with several audiences, `azp` are checked. Unknown signing keys trigger one refresh of the provider's keys. The client authenticates with `client_secret_basic`, or with `client_secret_post` when that is the only one the provider lists. Lydius reads `sub`, `email`, `name` and `preferred_username` from the ID token and does not call the userinfo endpoint.
- **The redirect URI is `/api/auth/oidc/callback`** under `Lydius:PublicUrl` when set (behind a reverse proxy), otherwise under the request's origin. The settings page shows it so admins can register it with the provider.
- **Flow state** (provider, state, nonce, PKCE verifier, return URL and, when connecting, the user and their security stamp) is kept in a 10-minute, Data Protection–encrypted, HttpOnly cookie, `lydius.oidc`, on `/api/auth/oidc`. It is `SameSite=Lax`, unlike the session cookie, because the provider sends the browser back with a cross-site GET. It is always `Secure`, so signing in with a provider needs HTTPS, or http on localhost, where browsers accept secure cookies; most providers refuse other http redirect URIs anyway, and passkeys need HTTPS too (ADR 0017). The callback deletes it, so a flow completes once and only in the browser that started it.
- **Users are found by the provider's subject (`sub`), never by name or email.** `user_external_logins` keeps (provider, subject) → user, at most one per provider and user, with the email (or name) from the last sign-in for display. Deleting the user or the provider deletes the connection.
  - Signing in with a connected account signs in as its user.
  - Otherwise, if the provider creates users, the first sign-in creates one: named after `preferred_username`, else the email, else the display name (cut down to the characters Lydius allows in names), with the `name` claim as display name. New users are never admins; admins grant the role in Users. When that name is taken, the sign-in is refused: the person signs in as the existing user another way and connects the provider there. Matching by email would let anyone who controls an email at a provider take over a Lydius account.
  - With automatic creation off, only connected users can sign in with the provider.
- **Existing users connect a provider from their account page** ("Connected accounts"). Connecting starts the same flow, bound to the signed-in user and their security stamp; a password change or sign-out everywhere in between cancels it. An account at the provider that is already connected to another user is refused. Disconnecting ends the user's other sessions, as removing a passkey does.
- **Users created by a provider have no password** (an empty hash) until they set one on their account page, which asks for no current password then. `CurrentUser.hasPassword` tells the dashboard. Nobody can remove their last way to sign in: disconnecting a provider or removing a passkey is refused when the user has no password and nothing else left.
- **Errors come back as codes** (`?oidcError=expired|cancelled|failed|unavailable|not-connected|name-taken|connected-to-other|already-connected`) on `/sign-in` or, when connecting, `/account`; the dashboard turns them into sentences, so a crafted link cannot put arbitrary text on the page. Details go to the server log. The callback redirects only to paths inside the dashboard.
- **Endpoints**
  - `GET /api/auth/oidc/providers` (open): the enabled providers' ids and names, for the sign-in page.
  - `POST /api/auth/oidc/{id}/sign-in` (open, sign-in rate limit): `{ returnUrl }` → `{ authorizationUrl }`.
  - `POST /api/auth/oidc/{id}/connect` (signed-in user, sign-in rate limit) → `{ authorizationUrl }`.
  - `GET /api/auth/oidc/callback` (open, sign-in rate limit): redirects to the dashboard.
  - `GET /api/auth/external-logins`, `DELETE /api/auth/external-logins/{providerId}` (signed-in user).
  - `GET|POST /api/admin/oidc-providers`, `PATCH|DELETE /api/admin/oidc-providers/{id}` (admin).

## Consequences

- Admin rights and group membership are not taken from the provider. Deleting a provider leaves its users without that way in; those without a password or passkey need an admin to set a password.
- A provider that puts no `email` or `preferred_username` in the ID token (some only serve them from userinfo) gives users names from `name`, or `user-…` from the subject.
- API tests use a fake provider (discovery, keys, a token endpoint that checks the secret, the redirect URI and the PKCE verifier, and RS256-signed ID tokens), so the real validation runs without a network.
