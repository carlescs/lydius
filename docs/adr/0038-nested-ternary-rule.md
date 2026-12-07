# 0038 — Nested ternary rule

Status: accepted (extends ADR 0008 and ADR 0020)

## Context

Nesting conditional (`?:`) expressions — either inside the condition/true branch (`a ? (b ? 1 : 2) : 3`), inside a sub-expression of a branch (`a ? Foo(b ? 1 : 2) : 3`), or chained through the false branch (`a ? 1 : b ? 2 : 3`) — makes control flow harder to scan and reason about than a `switch` expression, `if`/`else` chain or extracted local variable.

## Decision

Add `csharp/nested-ternary` (`Low`), listed in `RuleCatalog` and `src/Lydius.Analyzers.CSharp/README.md`:

- **Reported:** Any `ConditionalExpressionSyntax` (`?:`) that has an enclosing `ConditionalExpressionSyntax` ancestor within the same callable or member expression scope.
  - Covers nesting in the condition (`(a ? b : c) ? 1 : 2`), true branch (`a ? (b ? 1 : 2) : 3`), false branch / chained ternaries (`a ? 1 : b ? 2 : 3`), and nested sub-expressions (`a ? Foo(b ? 1 : 2) : 3`).
  - The finding sits on the inner nested `ConditionalExpressionSyntax`, keeping its fingerprint independent of edits to unrelated branches of the outer expression and letting `// lydius:allow` sit directly on or above the nested expression.
- **Excluded:**
  - Single-level ternaries, sibling ternaries in the same expression (`(a ? 1 : 2) + (b ? 3 : 4)`), and null-coalescing / null-conditional operators (`??`, `?.`).
  - Ternaries inside a nested lambda, anonymous method, local function or LINQ query body (`a ? items.Select(x => x > 0 ? 1 : 0) : []`), since those belong to their own callable scope.
- **Severity:** `Low`, matching `csharp/cyclomatic-complexity` as a code quality check that does not break the default Critical/High quality gate.

## Consequences

- Lydius now ships 27 built-in C# SAST rules.
- Projects that prefer chained `?:` expressions can turn `csharp/nested-ternary` off in project rule settings (ADR 0020) or suppress individual occurrences with `// lydius:allow`.
