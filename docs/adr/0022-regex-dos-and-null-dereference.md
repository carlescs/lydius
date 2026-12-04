# 0022 — Regular expression DoS and possible null dereferences

Status: accepted (extends ADR 0008)

## Context

Two more C# rules were asked for: insecure regular expressions and possible `NullReferenceException`s. The first is a security problem (a request that pins a CPU for minutes). The second is a reliability one: a crash rather than an exploit. Both are reported as SAST findings, so they can be turned off per project like any other rule (ADR 0020).

## Decision

- `csharp/regex-dos` (Medium, CWE-1333). `new Regex(…)`, the static `Regex.IsMatch/Match/Matches/Replace/Split/Count/EnumerateMatches` and `[GeneratedRegex]`, when they run **without a match timeout** and without `RegexOptions.NonBacktracking`, and the pattern is either:
  - built from runtime values (`StringFlow`, as for SQL injection) and not passed through `Regex.Escape`; or
  - a constant with a nested quantifier. `RegexPattern` reads enough .NET regex syntax (groups, classes, escapes, lookarounds, `{n,m}`) to find a group repeated without bound whose body also repeats without bound and has no required plain atom between repetitions: `(a+)+` and `^(\w+\s?)*$` are reported, `([a-z]+\.)+` is not (the dot splits the input one way only). Overlapping alternations such as `(a|aa)+` are not detected.
- `csharp/null-dereference` (Low, CWE-476). It uses the compiler's nullable flow analysis instead of writing another one: the rule asks for warning CS8602 ("dereference of a possibly null reference"), first making a copy of the compilation with nullable analysis turned on when the project has it off (once per compilation; C# 8 or later). This finds dereferences after `as`, a null check that does not return, `FirstOrDefault()`, `TryGetValue`'s out value, an assignment of null, and so on, using the framework's nullable annotations.
  - Only locals, parameters and expressions are reported. Fields and properties are not: lazy initialization (`if (_cache == null) Load(); _cache.Get()`) sets them in another method, which the analysis does not follow, and in projects without annotations that pattern is everywhere.
  - `#nullable disable` regions and a project that suppresses CS8602 are respected.
  - Low, because it is a crash, and because projects with nullable analysis on already see the same warning from the compiler.
  - The finding points at the dereference (`customer.Email`), not the variable, so two dereferences in one member get different fingerprints.

## Consequences

- A project with nullable analysis on and warnings as errors gets no `null-dereference` findings: the compiler already stopped them. The rule is mostly useful for projects that have nullable analysis off.
- Turning nullable analysis on in a copy of the compilation costs extra binding, roughly one more compile of each project's method bodies. This repository's own scan (16 projects) takes about 16 seconds.
- `regex-dos` trusts any timeout argument. It cannot see a process-wide default (`REGEX_DEFAULT_MATCH_TIMEOUT` set on the AppDomain), so a project that relies on one should turn the rule off.
