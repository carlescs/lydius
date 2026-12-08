# 0026 — Pull request comments on GitHub, GitLab and Azure DevOps

Status: accepted (M6). Extends ADR 0009 and ADR 0025. Resolving and reopening threads: see ADR 0043 (replies, and GitHub threads resolved over GraphQL).

## Context

ADR 0025 gave GitLab merge requests a summary note and a discussion on each new issue, but GitHub pull requests only got a check run and a summary comment, and Azure DevOps pull requests got nothing. We considered keeping a host token and settings per project on the server and letting the server comment after each upload. We dropped that for now: the CI job already holds a token that can comment (`GITHUB_TOKEN`, a GitLab project access token, Azure's `System.AccessToken`), nothing secret has to be stored on the server, and the CLI already decorates GitHub and GitLab.

## Decision

- **The CLI comments on all three hosts, with the CI's token.** Nothing is configured on the server. Each host is an `IMergeRequestHost` (list, create and update comments; read the request's changed lines; list, create and resolve line threads), and one `MergeRequestReporter` does the rest for all of them, with the behaviour ADR 0025 describes for GitLab: one summary comment behind `<!-- lydius:summary -->` (updated by later scans, created only when there are new issues or the gate failed; ADR 0029: now always created), and a thread on each new issue (one per fingerprint, most severe first, at most 50 per scan) on a line the request adds, marked `<!-- lydius:finding:<fingerprint> -->`, reopened when the issue is new again and resolved when it no longer is. Line threads need the scanned commit to be the request's head. Errors are warnings, with a hint about the permission that is missing on 401, 403 and 404; the exit code still reports the gate.
- **GitHub** (`GITHUB_TOKEN`, `permissions: checks: write, pull-requests: write`): the check run stays (ADR 0009), the summary is an issue comment, line threads are review comments on the head commit (`side: RIGHT`), and added lines come from the pull request's files' patches. The REST API cannot resolve review threads, so "resolved" means the CLI edits its comment: it adds `<!-- lydius:resolved -->` and a "Fixed" line, and removes them when the issue is new again. Comments are the CLI's own when their author is the token's user (`/user`), or `github-actions[bot]` for the workflow token, which cannot read `/user`.
- **GitLab**: unchanged from ADR 0025, now on the shared reporter.
- **Azure DevOps** (Azure Pipelines with an Azure Repos Git repository, `BUILD_REPOSITORY_PROVIDER=TfsGit`): the token is `SYSTEM_ACCESSTOKEN`, which a pipeline has to map into the step (`env: SYSTEM_ACCESSTOKEN: $(System.AccessToken)`); the project's build service needs "Contribute to pull requests" on the repository. The CLI sets a `lydius` status (genre `code-analysis`) on the pull request, or on the commit for branch builds; the summary is a thread without a status; line threads are active threads (status `fixed` when resolved) on the right side of the file. Added lines come from the pull request's latest iteration: its changes, then the file diff between the iteration's common base and its source commit. Comments are the CLI's own when their author is the token's identity (`_apis/connectionData`). The commit is `SYSTEM_PULLREQUEST_SOURCECOMMITID` (the build's own commit is a merge commit, as on GitHub). `--no-azure-devops` turns it off.

## Consequences

- Each host's comments look and behave the same, and the reporter's rules are tested once, against a fake host; each client is tested on its HTTP requests.
- Repositories outside the CI's own host (for example a GitHub repository built in Azure Pipelines) get the target-branch baseline but no comments.
- Resolved GitHub comments stay open as review threads; only their text says they are fixed.
- Moving the integration to the server later (per-project tokens, comments without the CLI) means moving `IMergeRequestHost` implementations, not rewriting the reporter.
