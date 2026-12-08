# 0039 — Async and disposable rules

Status: accepted (extends ADR 0008, ADR 0024 and ADR 0034)

## Context

Rules for bad async usage and bad use of disposable objects were asked for. Like `csharp/null-dereference` (ADR 0024), they find reliability problems rather than exploits: crashes, deadlocks, thread-pool starvation, lost exceptions and leaked handles, sockets and timers. These are what bring down long-running services. They are SAST findings, so a project can turn each one off (ADR 0020).

`csharp/async-void` already exists (ADR 0034), which planned the other async checks as separate rules. These rules do not repeat it: none of them reports an `async void` method or lambda.

The compiler and the .NET analyzers already have some of these checks (CS4014, CA2000, CA2213, VSTHRD…). Most projects leave them off or suppress them because they are noisy. These rules aim for few false positives, and accept that they miss some problems.

## Decision

Four rules, all on resolved types only. An unresolved type (source-only mode, a package that was not restored) is never assumed to be a task or a disposable.

- `csharp/sync-over-async` (Medium in async functions, Low elsewhere, CWE-833): `Task.Result`, `Wait()`, `GetAwaiter().GetResult()` (also after `ConfigureAwait`), `Task.WaitAll`/`WaitAny` on `Task` and `ValueTask`, and `Thread.Sleep` in async functions. Medium where the code could simply await. Low elsewhere, where the fix means making callers async too. A task known to be finished is not reported: one awaited earlier in the function (alone or in `WhenAll`/`WhenAny`), checked earlier with `IsCompleted…` or `Wait(timeout)`, or the parameter of a `ContinueWith` callback. These checks do not follow branches, so the rule leans towards silence.
- `csharp/unobserved-task` (Low, CWE-391): a call returning `Task`, `ValueTask` or a `ConfigureAwait` result that is used as a statement, or as the arrow body of a void method or lambda, so it is neither awaited nor kept. The compiler warns about this only inside async methods (CS4014). `_ = DoAsync();` marks fire-and-forget on purpose and is not reported, nor is a chain ending in `ContinueWith`.
- `csharp/undisposed-local` (Low, CWE-772): a local initialized with `new X(…)` or a `File.Open*`/`Create*` factory, declared without `using`, that is only ever used through its members and never disposed. Also objects used once and dropped: `new StreamReader(p).ReadToEnd()`, `new Timer(…);`. Ownership moves, and the local is not reported, when it is disposed anywhere in the function, returned, passed as an argument, stored, captured by a lambda, reassigned, or asked for another disposable (`handler.CreateClient()`, `new Builder().Build()`).
- `csharp/undisposed-field` (Low, CWE-404): instance fields and auto-properties holding a disposable the class creates itself (initializer or assignment from `new`/a factory). Reported when the class is not `IDisposable`/`IAsyncDisposable`, or when no method whose name contains `Dispose` or `Close` disposes the field. Injected objects, static fields and fields passed on to something else are not reported. Partial classes are read across their files.

Disposable types whose `Dispose` releases nothing are left out of both disposable rules: `MemoryStream`, `StringReader`/`StringWriter`, `DataTable` and the other `MarshalByValueComponent`s, `Task`, `SemaphoreSlim` and `ManualResetEventSlim` (which hold a wait handle only once it is read), `ByteArrayContent` (also `StringContent`), and a `CancellationTokenSource` created without a timeout.

## Consequences

- Fingerprints point at a small node that stays the same while the body changes: the blocking call, the dropped call, the variable declarator.
- On this repository the rules report nothing outside `tests/fixtures`. On krakarr (18 projects) they report the three blocking calls in synchronous code and three test-only `HttpContent` objects. Before the `SemaphoreSlim` exemption and the hand-over check there were 11 more, all noise.
- Ownership is guessed from syntax, not followed between methods. A local passed to a method that does not take ownership (`stream.CopyTo(other)`) is not reported. A field disposed through a helper whose name has neither `Dispose` nor `Close` in it is reported. Dismiss those (ADR 0032), or add `lydius:allow`.
