# 0042 — Picking the projects in the overview's chart

Status: accepted (M7). Amends ADR 0028. The picker now sits on the overview's projects table (ADR 0078).

## Context

The overview's "open issues by project" chart only charted projects with open issues, so a clean project looked the same as a missing one. With many projects, people also want to leave out the ones they do not care about (archived, experiments, someone else's), on every device they use.

## Decision

- **Every project is charted**, the ones without open issues (or not analyzed yet) after the others: sorted by open issues, then critical and high, then analyzed before not analyzed, then name. At most 20 columns, as before.
- **A project selector** next to the chart's title ("3 of 8" with a filter icon) opens a CDK connected overlay with a checkbox per project (by name), plus **Show all** and **Hide all**. A pick shows at once.
- **The pick belongs to the user and lives on the server**, like the theme (ADR 0027): `users.HiddenOverviewProjectIds` (`uuid[]`, empty by default). We keep the **hidden** projects rather than the shown ones, so a project added later shows until the user hides it.
- `CurrentUser.overview.hiddenProjects` carries it; `PUT /api/auth/preferences` with `{ "overview": { "hiddenProjects": [...] } }` replaces the whole list. The server drops repeats and ids of projects that do not exist, so the list cannot grow past the number of projects. A deleted project's id stays in the list until the next save, which is harmless.
- The page saves picks one after another (the last one wins) and keeps showing the user's pick until the last save answers; if a save fails it says so and goes back to what is saved.
- Only the chart follows the pick: the tiles, severities, kinds, trends and lists still cover every project.

## Consequences

- A user who hides every project sees a hint to use the selector instead of an empty chart.
- Further per-user overview settings can go in the same `overview` object of the preferences body.
