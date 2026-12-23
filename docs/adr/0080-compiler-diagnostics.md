# 0080 — Compiler errors and warnings

Status: accepted (extends ADR 0008 and ADR 0058)

## Context

A build prints the compiler's warnings and forgets them: nobody sees which ones are new, and projects that do not treat
warnings as errors collect them. Teams want them tracked like other issues. Lydius already compiles C# with Roslyn to
run its rules (ADR 0008), so it holds what the compiler has to say.

## Decision

- **Ask the compilation, don't read a log.** `CSharpAnalyzer` takes the diagnostics of the compilation it already has.
  This needs no report and no change to the build, unlike ESLint (ADR 0064), which Lydius cannot run. Compared with
  `dotnet build` on two repositories (60 projects), the result was the same: no warnings in one, the same two in the other.
- **Mapping.** Each error or warning becomes a code issue (`FindingKind.Sast`):
  - rule id `compiler/` + the compiler's id (`compiler/CS0168`, `compiler/SYSLIB0011`), listed in the group "Compiler";
  - errors, and warnings the project treats as errors, are `Medium`, warnings `Low`, so the default gate (no new critical
    or high issues) does not fail on them;
  - the fingerprint is the rule id, the path, the containing member, the reported code and its line's text, never line
    numbers;
  - `NoWarn`, `WarningsAsErrors`, `.editorconfig` and `#pragma warning` apply, and so does `lydius:allow`.
- **Only complete compilations.** Without its packages, a project it references or its source generators, a compilation
  has errors the build does not have. Projects that are not restored, or where one of these could not be loaded, get no
  compiler issues, and the CLI warns why. Files compiled source-only get none either.
- **One problem, one issue.** Some of Lydius's rules report what a compiler warning reports (`csharp/unused-local` and
  CS0168, `csharp/null-dereference` and CS8602, ...; `CompilerFindings.SameProblem`). Where both do, Lydius's finding
  stays: it explains more, and issues already tracked keep their fingerprint. Where the rule is off, the compiler's shows.
- **On by default**, off with `lydius scan --no-compiler`.

## Consequences

- The first scan with this version adds the compiler's warnings as new issues. A gate stricter than the default one (no
  new issues at all) can fail on it once.
- The compiler is the Roslyn version Lydius ships, not the project's SDK: warnings only a newer compiler has are missed,
  and a language feature newer than it shows as an error.
- Scans take a little longer: the compiler now checks every method body (well under a minute for 40 projects).
- As with ESLint, these rules are not in the rule catalog, so Settings → Rules does not list them; the project's own
  configuration turns them off. A rule id the project turns off through the API is honored.
- Code analyzers (`CA`, `IDE` and those from packages) do not run, and errors without a place in the source are left out.
  A file that several target frameworks compile gets the diagnostics of the first one.
- TypeScript and Java are not covered: Lydius parses them (tree-sitter) but has no compiler for them. Reading `tsc` and
  `javac` output would follow ESLint's path.
