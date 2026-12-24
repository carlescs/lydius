# 0046 — Page menus in the sidebar

Status: accepted. Refines ADR 0016. Amended by ADR 0084 (project switcher, Overview).

## Context

A project's pages (analyses, issues, merge requests, dependencies) were tabs under the project's header, and the settings' sections (projects, users, rules, quality gate, server) tabs under the settings heading. The tabs took a row of every project page, scrolled sideways on phones, and repeated in each page what is really navigation.

## Decision

- **Routes declare their menus.** A route puts a `SidebarMenuFactory` in its `data` under `sidebarMenu` (`SIDEBAR_MENU`); after each navigation `SidebarService` builds, from the route's snapshot, a `SidebarMenu` for each route of the URL that declares one: an icon, its entries (route, query parameters, how the route counts as active), a placeholder title and a `scope`, the URL path it belongs to (`/projects/<id>`). The project pages (`projectMenu`), the settings (`settingsMenu`, scope `/settings`) and a project's settings (`projectSettingsMenu`, scope `/settings/projects/<id>`) declare one; their tabs are gone. Pages only name their menu once their data has loaded (`setTitle()`: the project's name).
- **Opening a page shows its menu.** Because the menu comes from the URL, not from the page's data, a page opened directly (a link, a reload) shows its menu from the start, and the menus do not slide until that first page has been shown.
- **It replaces the main menu with a slide.** While a page menu is shown the main menu slides out to the left and the page menu in from the right; the hidden one is `inert`. Reduced motion turns the slide off.
- **Both are one click from each other.** The page menu starts with "Main menu"; the main menu then ends with an entry named after the page menu (the project's name) that brings it back. The choice lasts while the URL stays within the scope, so changing the branch or moving between the project's pages keeps it.
- **Menus nest.** A menu whose scope lies within another's (a project's settings within the settings) slides in over that one: its back button is named after the outer menu and goes back to it, and the outer menu ends with an entry that leads forward again. The sidebar keeps the menus as a stack (`SidebarService.menus`) and which of them is shown (`shownLevel`, -1 for the main menu).
- **A project's settings sections are routes.** `/settings/projects/<id>` (General), `…/rules` and `…/quality-gate` replace the `?tab=` query parameter; the section comes from the route's data.
- **Leaving the scope drops the menu.** After a navigation outside the scope the sidebar shows the menu around it, or the main menu; a page menu of another scope is shown at once.

## Consequences

- The branch picker stays in the project header; the menu's branch-scoped entries keep the branch in the URL, as the tabs did.
- Until a project has loaded its menu is titled "Project".
- On phones the project's pages are in the drawer, opened from the top bar.
- The sidebar's own Settings link, clicked from the main menu while in the settings, brings the settings menu back.
- Old `?tab=rules` and `?tab=quality-gate` links to a project's settings now open General.
- An analysis's findings keep their tabs for now; they can move to a page menu the same way.
