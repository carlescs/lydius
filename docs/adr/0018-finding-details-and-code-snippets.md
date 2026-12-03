# 0018 — Finding details and code snippets

Status: accepted (amends the "source code never leaves the build" promise in the plan)

## Context

The dashboard lists findings as a message, a rule and a `path:line`. To judge a finding, people want to see the code it points at. The server never sees the repository: analysis runs in the customer's CI and only findings are uploaded (plan, ADR 0005).

## Decision

- **The CLI uploads a few lines around each finding** (`UploadedFinding.Snippet`: a start line and the text), plus the finding's last line when it spans several (`EndLine`). Both are optional, so older CLIs keep working and their findings show no code.
  - Four lines of context before and after the finding's lines, at most 40 lines, lines cut at 300 characters, at most 16,000 characters (`CodeSnippet.MaxLength`; the server rejects longer ones). Findings without a line (dependencies) and files that are missing, binary, over 1 MB or outside the workspace get none.
  - **Secrets are masked before anything leaves the build.** `SecretRedactor` masks every match of every secrets rule in the whole file, without the entropy and placeholder checks (masking a placeholder costs nothing), keeping line breaks so line numbers stay right. Then the string literals on the lines of every secret and hard-coded credential finding in the file are masked, in every snippet of that file: a snippet's context lines can be another finding's lines. If a rule times out, the file gets no snippets.
  - `lydius scan --no-snippets` uploads no code at all, for teams that want only findings to leave the build.
- **Storage:** `findings` gets `EndLine`, `SnippetStartLine` and `Snippet` (text). Snippets are per analysis, like the other finding columns, and go with the analysis.
- **API:** `GET /api/analyses/{id}/findings/{findingId}` returns the finding, its end line, the snippet and the analysis with its project (for breadcrumbs). Same read policy as the other dashboard reads (ADR 0015); a finding of another analysis is a 404.
- **Dashboard:** each finding's message links to `/analyses/:analysisId/findings/:findingId`, which shows the details and the code. Code is shown by `components/code-viewer`, a read-only wrapper around the **Monaco editor**: language from the file name (Monaco's own language list), line numbers from the snippet's start line, the finding's lines highlighted, the light or dark theme following `prefers-color-scheme`, and plain text until Monaco loads (or if it cannot).
  - Monaco is loaded on first use by `MonacoLoaderService`: the editor API and the basic (Monarch) languages only, no language services, as lazy chunks; the finding page is a lazy route too. Monaco's editor worker is bundled by the Angular builder (`monaco.worker.ts`, `tsconfig.worker.json`).
  - The Angular builder drops the CSS files Monaco's modules import, so Monaco's stylesheet is built as its own non-injected bundle (`monaco.css`, from `min/vs/editor/editor.main.css` of the same package) and linked by the loader.
  - Specs replace the loader with a fake (`web/src/app/testing/monaco.ts`): Monaco does not run in jsdom.

## Consequences

- Some source code now reaches the server by default: a few masked lines per finding. The README of a deployment should say so; `--no-snippets` turns it off. Masking is best-effort: a credential that no secrets rule matches and that is not on a finding's line can still appear in context.
- The snippet is what the code looked like at the scan, so it can be shown for any analysis without access to the repository, but it can't show more context than was uploaded.
- Monaco adds about 3 MB (about 600 kB compressed) of lazy JavaScript and a 400 kB stylesheet, downloaded only when someone opens a finding.
