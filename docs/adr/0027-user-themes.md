# 0027 — Light, dark and system themes per user

Status: accepted (M7). Amends ADR 0016.

## Context

The dashboard followed the device's `prefers-color-scheme` and nothing else (ADR 0016). Some people want the dark palette on a light desktop, or the other way round, for example on a shared screen or when presenting.

## Decision

- **Three themes:** `system` (follow the device, the default), `light` and `dark`.
- **The choice belongs to the user and lives on the server:** `users.Theme` (a migration adds it with `system` as the default). The session's `CurrentUser` carries it, and `PUT /api/auth/preferences` (`{ "theme": "dark" }`, signed-in users only) changes it and returns the updated user. It follows the user to every browser they sign in on.
- **Picked on the Account page**, in an **Appearance** card: a segmented control of three toggle buttons (`aria-pressed`). The new theme shows at once and goes back if saving fails.
- **`ThemeService`** holds the choice (the signed-in user's, else the last one shown in this browser), resolves `system` with `matchMedia` (following changes live) and writes the resolved scheme to `<html data-theme="light|dark">`. It keeps a copy in `localStorage` (`lydius.theme`), so the sign-in page and the next load start in the right theme.
- **No flash on load:** a small inline script in `index.html` sets `data-theme` from that copy (or the device's scheme) before the first paint.
- **CSS:** the dark tokens in `styles.css` apply under `:root[data-theme='dark']` instead of a `prefers-color-scheme` media query, and `color-scheme` follows, so native controls and scrollbars match. Components still need no `dark:` variants.
- The **Monaco code viewer** follows the resolved scheme (`vs` / `vs-dark`) from `ThemeService` instead of its own media query.

## Consequences

- Anything that needs to know whether the dashboard is dark reads `ThemeService.scheme()`, never `prefers-color-scheme`.
- Further personal preferences (density, default branch filter, ...) can go in the same `PUT /api/auth/preferences` body.
- Signed-out pages use the theme last shown in that browser; a browser that never had a signed-in user follows the device.
