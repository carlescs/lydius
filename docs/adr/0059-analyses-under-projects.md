# 0059: Analyses live under their project in the dashboard

Status: accepted. Amended by ADR 0084 (Analyses is a page of its own, apart from the project's Overview).

## Context

An analysis and its findings were at `/analyses/:analysisId/...`, outside `/projects/:projectId`. The project's sidebar menu (ADR 0046) is declared by routes that carry `projectId`, so opening an analysis, a finding or a fixed finding dropped the menu back to the main one, and the page no longer felt part of the project.

## Decision

- The routes are `/projects/:projectId/analyses/:analysisId`, `.../findings/:findingId` and `.../fixed/:findingId`, mounted from `ANALYSES_ROUTES` under the project's routes with the `projectMenu`. The sidebar keeps the project's menu and marks "Analyses" current (`SidebarMenuItem.alsoActiveUnder`).
- Pages that link to an analysis pass the project id (`FindingsTableComponent`, the dependency views take a `projectId` input).
- `/analyses/...` still works: `legacyAnalysisRedirect` looks the analysis up and redirects to the new URL, keeping the query. The API and the CLI keep producing `/analyses/{id}` links (comments, push notifications, MCP), so they are unchanged; an unknown id shows the not-found page.
