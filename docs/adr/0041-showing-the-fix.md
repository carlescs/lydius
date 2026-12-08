# 0041 — Showing the code that fixed an issue

Status: accepted (extends ADR 0018, ADR 0037 and ADR 0040)

## Context

An analysis's **Fixed** tab listed the baseline's findings that it no longer reports, each linked to the baseline's finding page, which showed the code as it was. People asked to see the fix itself: the original code next to the code that replaced it. The server never sees the repository (ADR 0018), and the fixing scan uploads code only for the findings it still reports, so it has nothing for a finding that is gone. Only the server knows what was fixed: the baseline depends on the branch, the merge request's target and the project's rules (ADR 0020, 0025).

## Decision

- **Two steps.** The upload response (`AnalysisUploadResponse.FixedCode`) lists the fixed findings that have code, with that code as the baseline's scan uploaded it, its rule and its file: at most 200, most severe first. The CLI then posts `POST /api/analyses/{id}/fixes` (project token, own project only) with, for each one, the lines that now stand where that code was, or `fileRemoved` when the file is gone. Older servers send no `FixedCode`, older CLIs post nothing; the page then shows the code as it was, as before.
- **Locating the code** (`FixLocator`): the baseline's snippet has a few lines of context, which usually survive the fix. Its meaningful lines (with letters or digits, ignoring indentation) vote for where the snippet moved; a longest common subsequence of lines near that place gives the first and last surviving lines, and the region between them, extended by the unmatched lines at either end, is the fix, at most 80 lines. When nothing of the snippet is left in the file, nothing is uploaded for that finding.
- **Masking:** the region goes through the same `SecretRedactor` and credential-line masking as other snippets (ADR 0018). A fixed hard-coded credential also gets every string literal in its region masked: renaming a variable can silence the rule while the value stays. **Secrets are never sent back or accepted**: what replaced a secret is not worth the risk of uploading part of it. `--no-snippets` uploads no fix code either. A failed fix upload is a warning, not a failed scan.
- **Storage:** `fix_snippets` (analysis, baseline finding, start line, snippet hash in `content_blobs`, file removed), deleted with either analysis; retention keeps the blobs it uses (ADR 0037). Uploading a finding's fix again replaces it.
- **Dashboard:** `GET /api/analyses/{id}/fixed/{findingId}` returns the finding, both snippets and whether a fix was uploaded. Fixed findings link to `/analyses/:id/fixed/:findingId`, which shows both versions with Monaco's diff editor (`components/code-diff`, side by side, inline on narrow screens), each side numbered from its own first line and the finding's lines marked; otherwise the code as it was, with why there is no fix.

## Consequences

- A fixing scan uploads a few more masked lines per fixed issue, and makes one more request.
- The region is a best guess: when a fix moves code to another file or rewrites everything around it, the page shows no fix, or a region that is not the whole story.
