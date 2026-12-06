# 0036 — Insecure temp file rule and cyclomatic complexity with a per-project maximum

Status: accepted (extends ADR 0008 and ADR 0020)

## Context

`Path.GetTempFileName()` creates an empty file with a predictable name in the shared temp folder. It only has 65,536 names per prefix, fails once they are used up, and leaves the file behind. Other users of the machine can plant or guess it first (CWE-377). `Path.GetRandomFileName()` (inside a private directory) is the safe replacement.

Code quality also depends on how many paths a method has. Teams disagree about the right limit (10, 15 and 25 are all common), so the limit must be set per project, not fixed in the analyzer.

## Decision

Add two C# rules, listed in `RuleCatalog` and `src/Lydius.Analyzers.CSharp/README.md`:

- `csharp/insecure-temp-file` (Medium, CWE-377): calls to `System.IO.Path.GetTempFileName()`, also through `using static`. A user-defined `Path` class is ignored when Roslyn resolves it; in source-only mode the type name decides, like every other rule.
- `csharp/cyclomatic-complexity` (Low): methods, constructors, destructors and operators whose cyclomatic complexity is above the project's maximum.

The calculation is `CyclomaticComplexity.Of(node)` in `Lydius.Analyzers.CSharp`: 1 plus one for each `if`, `while`, `do`, `for`, `foreach`, `case` label, switch expression arm (not the `_` arm), `catch`, `?:`, `&&`, `||`, `??`, `??=` and `and`/`or` pattern. `default` labels, `?.` and `finally` add nothing. Lambdas and local functions count towards the member that contains them.

The finding sits on the member's parameter list, so its fingerprint (rule id, path, enclosing member and that text) does not change when the body is edited, and the finding is not reported as fixed and new again after every change. The message names the complexity and the maximum.

To make the finding reviewable in full without altering its fingerprint:
- `Finding.SnippetLines` carries the full member's start and end lines so `SnippetCollector` extracts the entire method (up to `CodeSnippet.MaxLength`, raised to 64,000 characters) instead of ±4 lines around the parameter list.
- `CyclomaticComplexity.Analyze(node, maximum)` returns a `ComplexityBreakdown(complexity, maximum, points)` listing every decision point's construct `kind`, 1-based `line` and `column` in source order. It travels with the finding (`findings.Complexity` `jsonb`, migration `AddFindingComplexity`), is returned on finding detail and project issue detail, printed by `lydius issues show`, and shown graphically on the dashboard's finding page (`ComplexityBreakdownComponent`: stacked contribution bar vs project maximum, interactive construct filter pills, SVG decision-path flow diagram jumping to lines in Monaco, and `+1` inline badges).

### The per-project maximum

- `projects.MaxCyclomaticComplexity` (`integer`, not null, default 15, migration `AddProjectMaxCyclomaticComplexity`). The default lives in `ComplexityLimits.Default`; valid values are 1 to 1000 (`ComplexityLimits.IsValid`).
- `PATCH /api/admin/projects/{id}` takes `maxCyclomaticComplexity` (left out keeps the value; out of range is a 400 with the `maxCyclomaticComplexity` error). `GET /api/projects/{id}` and the PATCH response return it.
- `GET /api/project/rules` now answers `{ disabledRules, maxCyclomaticComplexity }`. The CLI hands the maximum to `CSharpAnalyzer` (`maxCyclomaticComplexity`), which replaces the default instance of the rule. A server without the endpoint, or one that predates the setting, gives the default of 15 (the response record's default fills a missing field).
- The CLI does the counting, so the maximum applies from the next scan. The server does not recompute complexity: a project that raises its maximum stops getting new findings, and the older ones are fixed by the next scan. Turning the rule off (ADR 0020) drops its findings as for every other rule.
- The dashboard's project **Rules** tab has a number field next to the rule checkboxes; it is saved by the same button.

## Consequences

- Lydius now ships 26 built-in C# SAST rules.
- A repository with long methods gets Low findings on its first scan with this version. Low findings do not fail the quality gate ("no new critical or high issues"), and a project can raise the maximum or turn the rule off.
- Per-project analyzer settings now travel in `ProjectRulesResponse`; further settings can be added there without a new endpoint.
