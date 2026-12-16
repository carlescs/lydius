# 0075 — Lock on this rule

Status: accepted (extends ADR 0040 and ADR 0051)

## Context

`lock (this)` locks on an object that any code holding a reference to it can lock too (CWE-412, .NET's guidance for
the `lock` statement). Code outside the class can then block it or deadlock with it, and the class cannot tell. No
Lydius rule caught it.

## Decision

- `csharp/lock-on-this` (`Low`, group Reliability, CWE-412): reports `lock` statements whose expression is `this`,
  seen through parentheses, casts and `as`, and calls to `System.Threading.Monitor.Enter` or `TryEnter` whose first
  argument is `this` (by written name, `Monitor.Enter`, when the call is unresolved). The finding covers the locked
  expression, or the `Monitor` call.
- Members of `this` (`lock (this.gate)`) and `Monitor.Exit(this)` alone are not reported. `lock (typeof(...))` and
  locks on strings have the same problem but are left for another rule.

## Consequences

- Lydius ships 47 built-in C# rules.
