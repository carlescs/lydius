# 0032 — Dismissing issues

Status: accepted. Settles the triage open question of the plan; amends ADR 0005 (issue statuses), ADR 0030 (open issues) and ADR 0031 (MCP tools are no longer all read-only).

## Context

Issues have had the statuses FalsePositive and WontFix since M2 (ADR 0005): the gate never fails on them and the open issue lists leave them out (ADR 0030), but nothing set them. A false positive on a main branch therefore stayed in every list, and one introduced by a pull request failed its gate until the code changed or the rule was turned off for the whole project (ADR 0020). Users exist (ADR 0012) and every one of them may read every project (ADR 0015); assistants connected over MCP (ADR 0031) fix issues and are the first to notice that a finding is wrong.

## Decision

- **Dismissing** sets the issue of a finding's branch and fingerprint to FalsePositive ("the rule is wrong here") or WontFix ("a real issue we accept"), with an optional comment (at most 1000 characters). The issue records who (`DismissedBy`: the user name, or `admin key`; kept as text, so it survives the user's deletion) and when. **Reopening** clears the dismissal: the issue is Open again if the branch's latest analysis reports it, Fixed by that analysis if not.
- **Who:** any signed-in user, or the admin key, as for reading (ADR 0015). Admin-only triage would need roles per project, which do not exist.
- **Dashboard:** `PUT /api/analyses/{id}/findings/{findingId}/dismissal` (`{ reason: FalsePositive | WontFix, comment? }`) answers the dismissal; `DELETE` on the same path reopens (204). The finding page has **Dismiss** (a dialog with the reason and comment) and, once dismissed, shows reason, comment, who and when with **Reopen**. Findings carry their issue's `dismissal`, the findings list hides dismissed ones by default and marks them when shown, its facets count them, and `?dismissed=true|false` (`show`/`only` in the page's query string) filters them.
- **MCP:** `dismiss_issue(project, id, reason, comment?)` and `reopen_issue(project, id)`, as the token's user, on issues of the named project only. They are annotated as not read-only, not destructive and idempotent. Their descriptions and the server instructions tell assistants to fix issues rather than dismiss them, and to dismiss only with the user's agreement. `get_issue` (and `GET /api/project/issues/{id}`) return the issue's `dismissal`. Project tokens cannot dismiss: CI should not decide that its own findings do not count.
- **Effect:** earlier analyses keep their gate and counts; the branch's next analysis honours the dismissal (no new failure from it, not in open issues).
- **Inheritance:** issues are per branch (ADR 0005). When an upload creates an issue for a fingerprint that is dismissed on another branch of the project, the new issue takes the latest such dismissal. A false positive dismissed on a pull request so stays dismissed on the branch it is merged into, and a dismissal on main covers branches made afterwards. A dismissal is never pushed to issues that already exist on other branches.

## Consequences

- Any user can silence a finding for everyone; the dismissal shows who did it and why, and anyone can reopen it. An audit log of every change is not kept: only the current dismissal.
- An assistant can dismiss what it was asked to fix. Admins decide whether MCP is on at all (ADR 0031); a setting to allow reading but not dismissing over MCP can be added if that proves necessary.
- Inheritance follows fingerprints, which leave out line numbers (and, for SCA, the package version): a dismissed finding stays dismissed when code moves, and a vulnerable package stays dismissed across versions until its advisory changes.
