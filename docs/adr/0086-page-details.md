# 0086 — Wide screens, blocking issues on merge requests and ready-made CI configurations

Status: accepted. Amends ADR 0058 (groups), ADR 0070 (blocking issues) and ADR 0080 (overview panels).

## Context

The last notes of the UX review were about single pages: the overview was nine screens long on a phone, content stopped at 1,100 px on any screen, a failed merge request showed only totals, long lists hid their critical issue in a closed group, and a new project explained its first scan with one command.

## Decision

- **Pages use up to 100rem on wide screens** (from Tailwind's `2xl`), so tables and file paths have room. Settings and the account stay at 72rem: they are forms.
- **A failed merge request lists the issues that block it**, up to ten, with a link to the analysis's Blocking tab for all of them and for dismissing.
- **The worst group starts open.** Of six groups or more, the first with a critical issue (or else a high one) opens, besides the first two with new findings.
- **In a narrow panel only failing projects are shown in full** on the overview; the others say on one line how much is open. The vulnerability feed names each project once with its packages, and links to the finding, or to the advisory's page when the project has several.
- **The Projects page keeps to code issues**: open, new, critical and high. The other kinds are on the overview and in the project.
- **A project without analyses offers a configuration to copy** for GitHub Actions, GitLab CI, Azure Pipelines or any other CI, with the server's address and the main branch filled in, and the service picked by the repository's address. The NuGet feed of the CLI stays a placeholder, as the package is not on nuget.org.
- **On phones the dependency list is one column**, with version, type and advisories under the package.

## Consequences

- The configurations repeat the README's Scanning section (`ci-snippets.ts`): change both.
