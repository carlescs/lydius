# 0062 — Rules for correct use of IDisposable

Status: accepted (extends ADR 0039)

## Context

ADR 0039 added `csharp/undisposed-local` and `csharp/undisposed-field`, which find disposables that are never disposed. Rules for the opposite mistakes were asked for: objects that are disposed too early, and `Dispose` implementations that get the pattern wrong. Early disposal is worse than a leak: the code fails at once with `ObjectDisposedException`, or a request is cancelled under it, but often only in production, where the timing differs.

The .NET analyzers have related checks (CA2215, CA1816, CA1063, IDISP0xx in third-party packages). As in ADR 0039, they are often off or noisy; these rules aim for few false positives.

## Decision

Five SAST rules in the `Reliability` group, read from syntax and resolved symbols only, in the function where the `using` or the `Dispose` call is:

- `csharp/disposed-object-returned` (Medium, CWE-672): `return x;` from inside the `using` that disposes `x` (`using var`, `using (var x = …)`, `using (x)`), also in either arm of a conditional, and `return new Wrapper(x);` when the wrapper is disposable (`new StreamReader(stream)`, `new HttpClient(handler)`). Returns from a lambda or local function in the scope are not reported.
- `csharp/task-outlives-using` (Medium, CWE-672): in a function that is not `async`, a returned task made from a `using` variable: a call on it (also through members, `connection.CreateCommand().ExecuteNonQueryAsync()`), a call taking it, a disposable made from it or a `CancellationToken` it gives as an argument, or a call taking a lambda that uses it. A value read synchronously first (`Task.FromResult(reader.ReadToEnd())`) ends the chain.
- `csharp/use-after-dispose` (Medium, CWE-672): a method called on a local or parameter after `x.Dispose();`, `await x.DisposeAsync();`, `x?.Dispose();` or `using (x) { … }`, in a later statement of the same block. The rule follows no branches: it stops at the first assignment to the variable or use that passes it on, skips lambdas and local functions, and ignores property reads and calls that are safe on disposed objects (`Dispose`/`Close` again, `object` members, `MemoryStream.ToArray`/`GetBuffer`). `Close()` is not a disposal: some types reopen (`DbConnection.Open`).
- `csharp/missing-base-dispose` (Low, CWE-404): an override of `Dispose(bool)`, `Dispose`, `DisposeAsync` or `DisposeAsyncCore` that calls no `base.Dispose…`/`base.Close` anywhere in its body. Overrides of abstract methods, and of base methods in the same compilation with an empty body, are not reported.
- `csharp/missing-suppress-finalize` (Low, CWE-675): a non-override `Dispose()` or `DisposeAsync()` of a class that has a finalizer (its own or a base class's, not `object`'s) and does not call `GC.SuppressFinalize`, itself or in a method of the same class it calls (`Dispose() => Dispose(true)`).

## Consequences

- Fingerprints point at the returned expression, the call after disposal, or the overriding method's parameter list, so they survive edits to the body.
- On this repository (in source-only mode, `src` and `tests`) the rules report nothing outside `tests/fixtures`; `tests/fixtures/csharp/vulnerable-app/Async/Disposal.cs` has one case per rule and safe variants.
- Ownership is still guessed from syntax. A returned task that does not really use the object (a method that reads it synchronously before its first `await`) is reported; dismiss it (ADR 0032) or await the task. Disposal in one branch, or in a helper method, is not followed, so some use-after-dispose bugs are missed.
