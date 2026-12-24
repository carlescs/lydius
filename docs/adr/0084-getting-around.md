# 0084 — Getting around: search, project switcher and project overview

Status: accepted. Amends ADR 0046 (page menus in the sidebar) and ADR 0059 (analyses under their project).

## Context

Changing project meant going back to the main menu, opening Projects and finding the other one, then going to the page again. The top bar was empty but for the user's badge. A project's first page was called "Analyses", though it shows how the project is doing and only ends with its history. And a finding opened from a project's Issues was shown under Analyses, with no way back in the breadcrumb.

## Decision

- **A search that goes anywhere.** Ctrl+K (⌘K), which also works from a field, or the button in the top bar opens a dialog that finds the pages of the project the user is in, projects, and the dashboard's pages (the settings for admins only, and only once something is typed). The last entries search for the text itself, in the project's code issues or in the advisories, on the pages that already do that. It matches names in the browser, from the list of projects it already has an endpoint for: there is no search endpoint.
- **The menu's title switches project.** On a project's menu, and on its settings' menu, the project's name is a button that opens the same dialog with only the projects. Choosing one opens the same page of that project (its issues, its quality gate), without the branch or filters, which are the other project's. From an analysis or a merge request it opens the list of them. A route's menu says so with `project`.
- **Overview and Analyses are two pages.** `/projects/<id>` keeps its address and is the Overview, with the five most recent analyses. `/projects/<id>/analyses` lists all of a branch's. Breadcrumbs link a branch to its analyses. A failed analysis in these lists says why, as its columns only count code issues.
- **Findings stay where they were opened.** With `from=issues` (ADR 0083) the menu marks Issues, and the breadcrumb leads there instead of to the analysis.

## Consequences

- The dialog is loaded when it is first opened, so it does not add to the first load.
- A page added to the main menu or the settings has to be added to the dialog's list too.
- With very many projects the dialog still loads all of them, as the Projects page does.
- "Main menu" stays the way out of a project's menu.
