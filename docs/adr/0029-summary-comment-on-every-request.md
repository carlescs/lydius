# 0029 — A summary comment on every pull and merge request

Status: accepted. Amends ADR 0009, ADR 0025 and ADR 0026.

## Context

The CLI created the summary comment only when a scan found new issues or the gate failed, to keep clean pull requests quiet. In practice a missing comment was ambiguous: it looked the same as a scan that did not run, a missing token or a missing permission, and people had to open the check run or the CI log to see that the gate had passed.

## Decision

- **The first scan of a pull or merge request always posts the summary comment** (behind `<!-- lydius:summary -->`), whatever the gate and the number of new issues. Later scans update it as before, so a request still has one summary comment.
- Line threads are unchanged: they are only started on new issues on added lines.

## Consequences

- Every request that Lydius scanned with a token that can comment shows its gate in the conversation, including clean ones ("Baseline established", "no new issues").
- One comment more per clean request. Teams that do not want it pass `--no-github` / `--no-gitlab` (no check run or status either) or leave the comment permission out of the workflow.
