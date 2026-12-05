# 0034 — Async void rule

Status: accepted (extends ADR 0008)

## Context

`async void` methods, local functions and lambdas converted to void-returning delegates (such as `Action` in `List<T>.ForEach`) cannot be awaited, and any unhandled exception they throw bypasses the caller's `try`/`catch` and terminates the process. Unlike possible null dereferences (CS8602), the C# compiler does not emit a warning for `async void`.

Async correctness covers several distinct patterns (`async void`, sync-over-async blocking, unawaited tasks, etc.). Putting each check in its own rule lets projects enable or disable them individually in `RuleCatalog` (ADR 0020).

## Decision

Add `csharp/async-void` (Medium, CWE-248), listed in `RuleCatalog` and `src/Lydius.Analyzers.CSharp/README.md`:

- **Reported:**
  - `async void` methods and local functions. The finding points at the `void` return type syntax node so the fingerprint stays stable when the body changes, and `lydius:allow` works on or directly above the method signature line.
  - `async` lambdas and anonymous methods converted to a resolved delegate type whose `Invoke` method returns `void` (e.g. `Action`, `Action<T>`, `ThreadStart`, `TimerCallback`), or declaring an explicit `void` return type (`async void () => …`). Lambdas whose target delegate is unresolved in source-only mode are not reported, because overload resolution may have picked `Func<Task>` over `Action`.
- **Excluded (event handlers):**
  - Methods and local functions with the standard `(object, EventArgs)` signature, including subclasses of `System.EventArgs` and unresolved or struct `*EventArgs` types (e.g. `RoutedEventArgs`, `DependencyPropertyChangedEventArgs`).
  - `override` methods with a single `*EventArgs` parameter (WinForms/WPF `On*` event overrides such as `OnStartup(StartupEventArgs e)`).
  - Methods, local functions and lambdas subscribed to an `event` via `+=` or `-=` in the same file.
  - Lambdas and anonymous methods converted to a `*EventHandler` delegate or a delegate whose `Invoke` method has the standard `(object, *EventArgs)` signature.
- **Severity:** Medium. Unhandled exceptions in `async void` crash the entire process (stronger than a single-request `NullReferenceException`), while leaving the default Critical/High quality gate unbroken on existing codebases.

## Consequences

- Event handlers wired up in XAML or in a different file still pass when they use the standard `(object, *EventArgs)` signature; custom non-standard event handlers wired up in another file can use `// lydius:allow` or turn the rule off for the project.
- Future async rules (such as sync-over-async blocking or unawaited tasks) will be added as separate `csharp/*` rules rather than folded into this one.
