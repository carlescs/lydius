# 0018 — Settings menu for project and user management

Status: accepted (amends ADR 0014 and ADR 0016)

## Context

Admins managed users from a **Users** entry in the sidebar, added projects from the **Projects** list that everyone browses, and reached a project's settings from a button on its page (`/projects/{id}/settings`). Management was spread over pages meant for reading results, and every new admin area would have needed another sidebar entry.

## Decision

- **One admin-only Settings area**, `/settings`, reached from a **Settings** entry in the sidebar that replaces **Users** and is shown to admins only. Its layout (`features/settings`) shows the heading and one tab per section; `/settings` opens the first one. The `adminGuard` sits on the layout, so each section is admin-only without its own guard.
- **Sections**
  - `/settings/projects`: every project with its main branch and creation date, **Add project** (the token is still shown once), and a link to each project's settings.
  - `/settings/projects/{id}`: the project's settings, new CI token and deletion, as before; deleting returns to `/settings/projects`.
  - `/settings/users`: user management, as before.
  - `/settings/rules`: the rule catalog; a project's settings page has General and Rules tabs (ADR 0020).
- **Components stay in their features.** The projects and users features export the routes (`PROJECT_SETTINGS_ROUTES`, `USERS_ROUTES`) that the settings routes load; the settings feature only holds the layout.
- **The Projects list is for reading.** Admins see a **Manage projects** link there instead of **Add project**, and the project page's **Settings** button opens the project in the settings.
- **Old URLs redirect**: `/users` to `/settings/users`, `/projects/{id}/settings` to `/settings/projects/{id}`, so bookmarks keep working.

## Consequences

- Further admin pages (for example quality gate defaults or integrations) become another tab rather than another sidebar entry.
- The API is unchanged: management still goes through `/api/admin/*` (ADR 0014), and hiding the menu from other users is only for clarity.
