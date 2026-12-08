# 0043 — Replies on the threads a scan resolves or reopens

Status: accepted (M6). Extends ADR 0025 and ADR 0026.

## Context

When a later scan of a pull or merge request no longer reports an issue as new, the CLI resolved that issue's line thread silently (GitLab, Azure DevOps), or on GitHub only edited its own comment, because GitHub's REST API cannot resolve review threads (ADR 0026). People reading the request could not tell from the thread why it was resolved, or that it was resolved at all on GitHub.

## Decision

- **A reply says why.** `IMergeRequestHost` gets `ReplyToThreadAsync`. When the reporter resolves one of its threads it first replies: **Fixed** in `<commit>` when the scan no longer finds the issue at all, or **Resolved** in `<commit>` when it still finds it but no longer counts it as new (dismissed, ADR 0033, or the target branch has it too). When it reopens a thread because the issue is new again, it replies **Reopened** in `<commit>`. Each reply links to the analysis. Threads that are already resolved, by the CLI or by a person, get no reply. The log line counts resolved threads as fixed and no longer new.
- **GitHub resolves the thread for real** over GraphQL (`reviewThreads`, `resolveReviewThread`, `unresolveReviewThread`; `/graphql`, or `/api/graphql` next to a GitHub Enterprise Server `/api/v3`), with the same `GITHUB_TOKEN` and `pull-requests: write`. Threads are matched to the CLI's review comments by their first comment's id, and a thread counts as resolved when GitHub says so or the comment carries the `<!-- lydius:resolved -->` mark, which the CLI still adds and removes. If a GraphQL call fails, the CLI stops using GraphQL for the rest of the scan and the mark alone records the state, as before.
- Replies are a GitLab discussion note, a GitHub review comment reply (`/pulls/{n}/comments/{id}/replies`), and an Azure DevOps text comment under the thread's first comment.

## Consequences

- Each resolution and reopening adds one comment to the thread, so a thread whose issue flips between new and not new collects a reply per flip.
- A GitHub thread that a person reopens while its issue is still not new is resolved again by the next scan only if the CLI's mark is gone; with the mark, it is left as the person set it.
- Where GitHub refuses GraphQL, resolved threads stay open, as before, but now carry the reply.
