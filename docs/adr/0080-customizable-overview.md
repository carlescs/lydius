# 0080 — Each user arranges their overview

Status: accepted (M7). Amends ADR 0078.

## Context

The overview had one order for everyone, but people look for different things: some only follow the vulnerability feed, others the projects table or the trends. Krakarr, a sister project, already lets each user arrange its dashboard on a grid.

## Decision

- **Six panels**: summary, projects, open over time, scans per day, recent analyses and vulnerability feed. **Customize** (a pencil icon in the header) starts edit mode, where each panel can be moved, resized, hidden and shown again; **Save** keeps the changes, **Cancel** drops them and **Reset to default** (after a confirmation) goes back to the order of ADR 0078.
- **The grid** has six units across. A panel is a third, a half, two thirds or all of it wide, and one to four rows tall (10rem each); what does not fit scrolls inside. Panels never overlap and move up to fill gaps.
- **Pointer and keyboard**: a handle moves a panel and its corner resizes it, by dragging or with the arrow keys. We wrote this ourselves, as Krakarr did: the CDK's drag and drop sorts lists, it does not place items on a grid.
- **Below the `xl` breakpoint** the panels stack in one column, in reading order and as tall as their contents. There they can only be hidden or shown.
- **The layout belongs to the user and lives on the server**, like the hidden projects (ADR 0042): `users.OverviewLayout` (`jsonb`, null for the default). `CurrentUser.overview.layout` carries it, and `PUT /api/auth/preferences` with `{ "overview": { "layout": [...] } }` replaces it; an empty list goes back to the default.
- The server checks sizes, places and the number of panels, but not the ids. The dashboard ignores panels it does not know and puts those added since the layout was saved at the bottom.
- The trend range moves to the page's header, as its two charts can now be apart; it is hidden when both are.

## Consequences

- Panels have a fixed height on wide screens, so long lists scroll inside their panel, and a short projects table leaves space under it until the user makes the panel shorter.
- Between the `lg` and `xl` breakpoints the two trend charts are now stacked.
- A panel's id must not change, or it goes back to its default place for everyone who saved a layout.
