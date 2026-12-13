# 0067 — Prefer async method rule

Status: accepted (extends ADR 0039, ADR 0040 and ADR 0051)

## Context

`csharp/sync-over-async` (ADR 0039) catches blocking on a `Task` (`.Result`, `.Wait()`, `.GetAwaiter().GetResult()`) and `Thread.Sleep` in async functions, but it does not catch synchronous blocking calls (such as `File.ReadAllText`, `Stream.Read`, `StreamReader.ReadToEnd`, or `SemaphoreSlim.Wait`) made inside an `async` function when an `*Async` counterpart is available.

Like .NET's CA1849, this rule aims to flag synchronous calls that hold a thread while waiting in an already-async context, while avoiding noisy false positives on calls that cannot or should not be awaited.

## Decision

- `csharp/prefer-async` (`Low`, group Reliability, CA1849): reports ordinary method invocations inside an `async` method, local function, or lambda when the containing type (or one of its base types) exposes an accessible `<Name>Async` method with:
  - the same `IsStatic` and generic arity,
  - a compatible `Task`/`Task<T>`/`ValueTask`/`ValueTask<T>` return type (`void` → non-generic, `T` → generic `T`), and
  - identical parameter types (optionally followed by a trailing `CancellationToken`).
- Calls outside `async` functions (including synchronous lambdas inside async functions) and calls inside `lock (...)` statements (where `await` is illegal) are not reported.
- Methods that are already async/awaitable, `Task`/`ValueTask` methods (covered by `csharp/sync-over-async`), `Dispose`, `CancellationTokenSource.Cancel`, in-memory `MemoryStream`/`StringReader`/`StringWriter` operations, and EF Core `Add`/`AddRange` (where Microsoft's guidance recommends the synchronous methods unless using HiLo value generators) are excluded.

## Consequences

- Lydius ships 44 built-in C# rules.
- Extension methods (such as `Enumerable.ToList`) are not matched, avoiding false positives on in-memory LINQ queries.
