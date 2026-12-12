# 0063 — TODO comment and missing namespace rules

Status: accepted (extends ADR 0040 and ADR 0051)

## Context

Two common C# housekeeping checks were missing: comments that mark unfinished work (CWE-546), which are easily
forgotten once merged, and types declared in the global namespace (.NET's CA1050), which can clash with types of the
same name in other assemblies. Neither has a syntax node that fits a finding: a comment is trivia, and a whole type
declaration as the fingerprinted node would change the fingerprint on every edit to the type.

## Decision

- `RuleMatch` gets an optional `Span`. When set, the finding's lines and the text in its fingerprint come from that span
  instead of `Node`, which still gives the enclosing member (the fingerprint's symbol).
- `csharp/todo-comment` (`Info`, group Maintainability): a `//` or `/* */` comment with a line that starts (after its
  slashes and asterisks) with the upper-case tag `TODO`, `FIXME` or `HACK`. Comments that only mention the word,
  lower-case tags, longer words (`TODOS`) and XML documentation comments are left out. The finding covers the comment;
  its fingerprint is the comment's text in its enclosing member.
- `csharp/missing-namespace` (`Low`, group Maintainability): classes, records, structs, interfaces, enums and delegates
  declared directly in the compilation unit. `partial class Program` is left out: it is how a top-level program opens
  itself to `WebApplicationFactory<Program>`. The finding covers the type's name.

## Consequences

- Lydius ships 43 built-in C# rules.
- `RuleTests.Analyze` leaves out `csharp/missing-namespace` findings, since most snippets declare their types globally
  to stay short; `Finds`/`Ignores` run every rule. C# files written by other tests declare a namespace.
- Projects that keep TODOs on purpose can turn `csharp/todo-comment` off in project rule settings (ADR 0020).
