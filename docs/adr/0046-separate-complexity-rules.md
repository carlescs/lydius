# 0046 — Separate cyclomatic and cognitive complexity rules

Status: accepted (M5). Refines ADR 0036 and ADR 0040.

## Context

`csharp/complexity` had two parameters: a `calculation` (`Cyclomatic` or `Cognitive`) and one `max`. A project could run only one of the metrics, and switching metrics kept the same maximum although the two scales differ: a switch with twenty cases is cyclomatic 21 but cognitive 1, while a few nested `if`s score low on paths and high on readability. The two measure different things (how many paths need tests, and how hard the code is to read), so teams want both, each with its own limit.

## Decision

- **Two rules.** `csharp/cyclomatic-complexity` (McCabe, paths through the member) and `csharp/cognitive-complexity` (SonarSource, how hard the control flow is to read). Both are Low, both match on the member's parameter list, and both share the walk over members in the abstract `ComplexityRule`.
- **One parameter each.** Each rule has only `max` (1 to 1000, 15 by default), set on the project's Rules tab. The `calculation` parameter is gone. Breakdowns still carry `Calculation` (`Cyclomatic` or `Cognitive`) so the dashboard and `lydius issues show` label them.
- **New projects run both.** Like every rule, both are on until a project turns them off.
- **Existing projects keep what they ran.** The `SplitComplexityRule` migration moves each project's `csharp/complexity` maximum to the rule of its calculation (cyclomatic unless it chose `Cognitive`) and turns the other rule off, so the next scan reports what the last one did; a project that had turned `csharp/complexity` off gets both off. Stored findings take the rule id that their message names. Downgrading puts back `csharp/complexity` with the calculation of the rule left on (cyclomatic when both are on).

## Consequences

- Fingerprints include the rule id, so the first scan after upgrading reports complexity findings as new and the old `csharp/complexity` issues as fixed, as the rename to `csharp/complexity` did (dismissals of those issues do not carry over).
- A project that wants the second metric turns it on in Settings → Rules.
- A method can now get two findings, one per metric; each has its own breakdown.
