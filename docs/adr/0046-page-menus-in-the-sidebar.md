# 0046 — Page menus in the sidebar

Status: accepted. Refines ADR 0016.

## Context

A project's pages (analyses, issues, merge requests, dependencies) were tabs under the project's header, and the settings' sections (projects, users, rules, quality gate, server) tabs under the settings heading. The tabs took a row of every project page, scrolled sideways on phones, and repeated in each page what is really navigation.

## Decision

- **A page can give the sidebar its own menu.** `SidebarService.setMenu()` takes a `SidebarMenu`: a title, an icon, its entries (route, query parameters, how the route counts as active) and a `scope`, the URL path it belongs to (`/projects/<id>`). The project header sets it, so every project page has it, and so does the settings layout (scope `/settings`); their tabs are gone.
- **It replaces the main menu with a slide.** While a page menu is shown the main menu slides out to the left and the page menu in from the right; the hidden one is `inert`. Reduced motion turns the slide off.
- **Both are one click from each other.** The page menu starts with "Main menu"; the main menu then ends with an entry named after the page menu (the project's name) that brings it back. The choice lasts while the URL stays within the scope, so changing the branch or moving between the project's pages keeps it.
- **Leaving the scope drops the menu.** After a navigation outside the scope the sidebar shows the main menu again; a page menu of another scope is shown at once.

## Consequences

- The branch picker stays in the project header; the menu's branch-scoped entries keep the selected branch, as the tabs did.
- On phones the project's pages are in the drawer, opened from the top bar.
- The sidebar's own Settings link, clicked from the main menu while in the settings, brings the settings menu back.
- Pages with tabs inside a section (a project's settings, an analysis's findings) keep them for now; they can move to a page menu the same way.
