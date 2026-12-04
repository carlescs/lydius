# 0023 — Merge request analysis and GitLab decoration

Status: accepted (M6)

## Context

A pull or merge request should answer for everything it introduces. Until now an analysis knew only its branch: the first scan of a branch was compared with the main branch, later scans with the branch's own previous scan (ADR 0005). On a merge request, a second push that changes nothing compared with the first therefore passed the gate even though the request still adds a critical issue, and a request into a branch other than main was compared with main. Reporting back to the request existed only for GitHub (ADR 0009); ADR 0009 left GitLab merge requests to "their own posting code".

## Decision

- **The upload names the merge request.** `AnalysisUploadRequest.MergeRequest` (optional, so older CLIs keep working) carries the request's number on its host and its target branch (`MergeRequestRef`). The server stores both on the analysis (`analyses.MergeRequestId`, `analyses.TargetBranch`) and the dashboard shows them in the history ("MR 12 → develop") and on the analysis page. A request whose target is the scanned branch is rejected.
- **Baseline: the target branch.** An analysis for a merge request is compared with the latest analysis of the request's target branch, on every push. New = not on the target; fixed = on the target, gone in the request. The "still open, so not new" rule (for rules turned back on) uses the target's open issues, not the request branch's, so earlier scans of the request cannot hide what it introduces. If the target has no analysis yet, the usual baseline applies (the branch's previous analysis, else main). Issues are still tracked on the request's branch (ADR 0005), unchanged.
- **The CLI finds the merge request** in `--merge-request`/`--target-branch`, then `LYDIUS_MERGE_REQUEST`/`LYDIUS_TARGET_BRANCH`, then the CI: GitLab (`CI_MERGE_REQUEST_IID`, `CI_MERGE_REQUEST_TARGET_BRANCH_NAME`), GitHub Actions (the event's pull request number, `GITHUB_BASE_REF`) and Azure Pipelines (`SYSTEM_PULLREQUEST_*`). Half a request given explicitly is an error (exit 2). In GitLab merge request pipelines the branch is `CI_MERGE_REQUEST_SOURCE_BRANCH_NAME`, and in merged results pipelines the commit is `CI_MERGE_REQUEST_SOURCE_BRANCH_SHA` (`CI_COMMIT_SHA` is a merge commit there, as `GITHUB_SHA` is on GitHub).
- **GitLab decoration from the CLI**, like GitHub's (ADR 0009): in GitLab CI (`GITLAB_CI=true`) with `LYDIUS_GITLAB_TOKEN` (or `GITLAB_TOKEN`), a project access token with the `api` scope and the Developer role. The job's `CI_JOB_TOKEN` cannot write notes, and nothing is configured on the server. `--no-gitlab` turns it off; errors are warnings.
  - **Commit status** `Lydius` on the scanned commit (`success`/`failed`, linked to the analysis), attached to the running pipeline (`CI_PIPELINE_ID`), so it shows in the merge request's pipeline widget.
  - **One summary note** per merge request: the server's summary (ADR 0009) behind the hidden marker `<!-- lydius:summary -->`. A scan updates the token user's latest note with the marker; with none, it comments only when there are new issues or the gate failed.
  - **A discussion per new issue on an added line.** The CLI reads the request's diff (`/merge_requests/:iid/diffs`), and each new issue (one per fingerprint, most severe first) whose lines include one the request adds gets a diff discussion there, at most 50 per scan; the rest are only in the summary. Each discussion starts with `<!-- lydius:finding:<fingerprint> -->`, so later scans skip issues that already have one, reopen a resolved one whose issue is new again, and resolve the token user's discussions whose issue is no longer new. Only added lines are commented: positions on unchanged lines need both old and new line numbers, and an issue there was not introduced by the line anyway. Finding text is escaped as in the summary (`Markdown` in Core, now shared by the server and the CLI).
  - Discussions need the scanned commit to be the request's head (`diff_refs.head_sha`); when the request has moved on, the CLI says so and leaves the diff alone.

## Consequences

- Each push of a merge request fails the gate as long as it adds a critical or high issue; fixing it, or triaging it, is the only way through.
- A request's analyses no longer chain through each other, so the branch history shows the same new issues on each push; that is the point.
- In merged results pipelines the checkout is the merge result, so line numbers can differ from the request's head where the target changed the same file. Discussions then land on the wrong line or are rejected (a warning). Branch pipelines for merge requests do not have this problem.
- GitHub already shows check run annotations on the pull request's diff, so GitHub gets no extra inline comments.
- Azure DevOps pull requests get the target-branch baseline but no decoration yet.
