# 0033 — Dismissals cover the whole project and do not count

Status: accepted. Amends ADR 0032 (dismissing issues) and ADR 0005 (issue counts and the gate).

## Context

ADR 0032 kept issues per branch (ADR 0005): a dismissal changed the issue of one branch, new issues on other branches inherited it, but issues that already existed elsewhere did not. The same code therefore showed as dismissed in one scan and as open in another, for example on main after it was dismissed on a pull request opened earlier, or on a pull request after it was dismissed on main. Dismissed issues also kept counting: the stored new and existing counts, the gate of earlier analyses, the severity facets, the overview's open findings and the branch charts all included them, so dismissing a false positive changed little of what people look at.

## Decision

- **One dismissal per fingerprint and project.** Dismissing or reopening a finding changes the issues of every branch of its project with the same fingerprint, in one transaction that takes the per-branch upload locks of the project's branches, so no upload counts or inherits a dismissal halfway. Reopening sets each branch's issue to open or fixed from that branch's latest analysis. New issues still take the dismissal of their fingerprint (ADR 0032), which is now the same on every branch. Fingerprints leave out line numbers (and, for SCA, the package version), so "the same code" survives moves and upgrades.
- **Dismissed issues do not count.** `NewIssues` and `ExistingIssues` leave them out; a new column `analyses.DismissedIssues` counts them; the gate ignores them. The upload computes these, and dismissing or reopening counts again, and evaluates the gate again, for every analysis of the project that reports the fingerprint (`IssueCounts`), so history follows the current dismissals. Fixed counts are unchanged.
- **Everywhere counts follow.** The findings facets (severities, rules, new) leave dismissed findings out (`total` still counts them; `dismissedCount` counts them); the overview's open findings by severity and kind, and the branch trend, leave them out. The analysis page shows a Dismissed count next to New, Existing and Fixed.
- **Pull requests.** The upload response's `NewFingerprints` leaves dismissed issues out, so the CLI adds no annotations or line threads for them and resolves its threads for them as "no longer new"; the summary no longer lists them and says how many are dismissed (`DismissedIssues` in the response, absent from older servers).
- **Migration.** Existing dismissals spread to every issue of their fingerprint in the project (the latest one wins), and analyses that report a dismissed issue are counted and gated again.

## Consequences

- An analysis's gate in the dashboard can change after the scan: it shows what the gate would say with today's dismissals. Check runs, commit statuses and summary comments already posted keep the result of the scan until the next one.
- Dismissing in a busy project touches many analyses; it reads the findings of every analysis that reports the fingerprint. That is fine at the scale of a self-hosted server; a counter table can replace it if it is not.
- Anyone who reopens an issue reopens it on every branch; a dismissal for only one branch is no longer possible.
