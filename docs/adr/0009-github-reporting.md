# 0009 — GitHub reporting from the CLI

Status: accepted (M6)

## Context

M6 reports the quality gate to GitHub: a check run with the gate status and a pull request comment summarizing new issues. Either the server reports (as a GitHub App, with an app ID and private key, using installation tokens) or the CLI does (with the token the workflow already has).

## Decision

- **The CLI posts, with `GITHUB_TOKEN`.** In GitHub Actions (`GITHUB_ACTIONS=true`), when the step has `GITHUB_TOKEN` in its environment, `lydius scan` creates the check run and the comment after the upload. The workflow needs `checks: write` and `pull-requests: write`. No GitHub configuration on the server, and nothing to install. `--no-github` turns it off. Errors are warnings: the exit code already carries the gate.
- **The server writes the summary.** The upload response gains `analysisUrl` and `summary`, GitHub-flavored Markdown built by `AnalysisSummary`. The server knows things the CLI doesn't: which baseline issues were fixed, which new issues were triaged as false positive or won't fix, and the dashboard's URL. The summary lists up to 25 new issues (most severe first) and, collapsed, up to 25 fixed ones, and links the analysis. The CLI uses it as the check run summary and the comment body. Other CI integrations can reuse it.
- **Finding text is escaped.** Messages, rule IDs and paths come from the scanned repository. In the summary they cannot render as links, images, HTML or `@`-mentions (a zero-width space after `@`), or break the table.
- **Commit.** On pull request events `GITHUB_SHA` is a merge commit GitHub creates; check runs on it don't show on the pull request. The CLI reads the head commit from the event payload (`GITHUB_EVENT_PATH`) and uses it for the check run and as the analysis's commit (ADR 0005 noted this was needed).
- **Check run.** Name `Lydius`, conclusion `success` or `failure`, `details_url` the analysis in the dashboard, `external_id` the analysis ID. New issues become annotations (Critical/High `failure`, Medium `warning`, others `notice`), most severe first, at most 500, sent 50 per request as GitHub requires. Annotation paths must be relative to the repository root, so the CLI prefixes the scanned directory's path within `GITHUB_WORKSPACE`; findings without a line (lockfiles) are annotated on line 1.
- **One comment per pull request.** The comment starts with the hidden marker `<!-- lydius:summary -->`. A scan updates the latest bot comment with the marker; with none, it comments only when there are new issues or the gate failed, so clean pull requests get no noise (ADR 0029: it now always comments).
- **Dashboard links** use `Lydius:PublicUrl` when set, otherwise the scheme, host and path base the upload came in on.

## Consequences

- Pull requests from forks run with a read-only token and no secrets: no check run, no comment (and no upload). A GitHub App on the server would cover them, and would let teams skip the workflow permissions. It can be added later behind the same summary, since the server already builds the text.
- Check runs created with `GITHUB_TOKEN` belong to the GitHub Actions app's check suite, next to the workflow's own checks; that is where GitHub shows them.
- The summary shows paths relative to the scanned directory, annotations relative to the repository root. They match when the repository root is scanned, the common case.
- Other CI systems (GitLab merge request notes, Azure DevOps) can reuse the summary but need their own posting code. GitLab got it in ADR 0025, Azure DevOps in ADR 0026.
