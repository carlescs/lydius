# 0082 — Page headings, missing pages and unsaved changes

Status: accepted. Refines ADR 0046.

## Context

A review of the whole dashboard found that pages did not say where the user was. Every section of the settings was headed "Settings" and every page of a project was headed with the project's name, so the page itself was only named in the sidebar, which is a closed drawer on phones. "Settings" was also the label of three different places: the server's settings, a project's settings and the user's own account. A link to something deleted offered "Try again" for ever, people without access to the settings landed on the overview without a word, and leaving a form dropped its edits silently.

## Decision

- **A page's `h1` names the page.** What it belongs to is in the breadcrumb above it, as links: "Projects / shop-api", then "Issues"; "Settings / Projects / shop-api", then "Quality gate". Only a project's landing page is headed with the project's name. Sections within the page start at `h2`.
- **"Settings" alone means the server's settings.** A project's are "Project settings", the user's page is "Account".
- **Missing is not failed.** `components/page-error` stands in for a page whose subject could not be loaded. After a 404 it says that it does not exist, why that may be, and links onwards; after any other error it offers to try again.
- **A refused page says so.** `adminGuard` still sends other users to the overview, now with a message.
- **Unsaved changes are asked about.** A form calls `trackUnsavedChanges(dirty)`; routes with forms have `unsavedChangesGuard`, which asks before the user leaves, and closing the tab asks through the browser. It does not ask when the session has ended, as the changes could not be saved anyway.
- The router resolves cancelled navigations as `computed`, so staying on a page after Back keeps the browser's history as it was.

## Consequences

- A new form on a page needs both `trackUnsavedChanges` and the guard on its route.
- Dialogs keep their own rules; their forms are not tracked.
- Changing the query string of the same page does not ask, as the page and its edits stay.
