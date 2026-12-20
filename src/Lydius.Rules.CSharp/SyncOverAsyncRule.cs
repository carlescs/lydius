using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Blocking on asynchronous work: <c>task.Result</c>, <c>task.Wait()</c>, <c>task.GetAwaiter().GetResult()</c>,
/// <c>Task.WaitAll</c> and <c>Task.WaitAny</c>, and <c>Thread.Sleep</c> in an async function. Blocking holds a thread
/// while it waits, which starves the thread pool under load, and deadlocks where a synchronization context lets
/// only one thread in (UI frameworks, classic ASP.NET).
/// <para>
/// Medium in an async function, which could simply await; Low elsewhere, where making the caller async may be a
/// larger change. A task already finished is not reported: one awaited earlier in the function (alone or in
/// <c>Task.WhenAll</c>/<c>WhenAny</c>), checked with <c>IsCompleted…</c> or <c>Wait(timeout)</c> before, or the
/// parameter of a <c>ContinueWith</c> callback. Any <c>IsCompleted…</c> or <c>Wait(timeout)</c> check earlier in the
/// function counts, without following the branches, so the rule leans towards silence.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/sync-over-async",
    FindingKind.Sast,
    "Blocking on async code",
    Severity.Medium,
    "Task.Result, Wait(), GetAwaiter().GetResult(), Task.WaitAll/WaitAny on unfinished tasks, and Thread.Sleep in async functions (Low outside async functions).",
    HelpUri = "https://cwe.mitre.org/data/definitions/833.html",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class SyncOverAsyncRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            var (blocking, task) = node switch
            {
                MemberAccessExpressionSyntax access => FromResult(access, model, ct),
                InvocationExpressionSyntax invocation => FromCall(invocation, model, ct),
                _ => (null, null),
            };
            if (blocking is null || task is not null && IsFinished(task, node, model, ct))
            {
                continue;
            }

            var inAsync = AsyncCode.InAsyncFunction(node);
            if (blocking == "Thread.Sleep")
            {
                if (inAsync)
                {
                    yield return new RuleMatch(node, "Thread.Sleep blocks a thread in an async function (CWE-833). Use await Task.Delay(…) instead.");
                }

                continue;
            }

            yield return inAsync
                ? new RuleMatch(node, $"{blocking} blocks a thread until the task finishes, in an async function that could await it (CWE-833). Blocking starves the thread pool and can deadlock. Use await instead.")
                : new RuleMatch(node, $"{blocking} blocks a thread until the task finishes (CWE-833). Blocking starves the thread pool and can deadlock; make the caller async and await the task.", Severity.Low);
        }
    }

    /// <summary><c>task.Result</c>.</summary>
    private static (string?, ExpressionSyntax?) FromResult(MemberAccessExpressionSyntax access, SemanticModel model, CancellationToken ct) =>
        access.Name.Identifier.ValueText == "Result"
        && model.GetSymbolInfo(access, ct).Symbol is IPropertySymbol property && AsyncCode.IsTask(property.ContainingType)
            ? (".Result", access.Expression)
            : (null, null);

    private static (string?, ExpressionSyntax?) FromCall(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (model.GetSymbolInfo(invocation, ct).Symbol is not IMethodSymbol method)
        {
            return (null, null);
        }

        var receiver = (invocation.Expression as MemberAccessExpressionSyntax)?.Expression;
        switch (method.Name)
        {
            case "Wait" when !method.IsStatic && AsyncCode.IsTask(method.ContainingType):
                return (".Wait()", receiver);

            case "WaitAll" or "WaitAny" when method.IsStatic && AsyncCode.IsTask(method.ContainingType):
                return ($"Task.{method.Name}", null);

            // task.GetAwaiter().GetResult(), task.ConfigureAwait(false).GetAwaiter().GetResult()
            case "GetResult" when IsTaskAwaiter(method.ContainingType):
                return (".GetAwaiter().GetResult()", AwaitedTask(receiver));

            case "Sleep" when method.IsStatic && TypeRef.From(method.ContainingType) is { } type && type.Is("System.Threading.Thread"):
                return ("Thread.Sleep", null);

            default:
                return (null, null);
        }
    }

    private static bool IsTaskAwaiter(INamedTypeSymbol? type) =>
        type is { Name: "TaskAwaiter" or "ValueTaskAwaiter" or "ConfiguredTaskAwaiter" or "ConfiguredValueTaskAwaiter" }
        && type.ContainingNamespace?.ToDisplayString() == "System.Runtime.CompilerServices";

    /// <summary>The task of <c>task.GetAwaiter()</c> or <c>task.ConfigureAwait(…).GetAwaiter()</c>.</summary>
    private static ExpressionSyntax? AwaitedTask(ExpressionSyntax? getAwaiterCall)
    {
        var task = getAwaiterCall is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "GetAwaiter" } getAwaiter }
            ? getAwaiter.Expression
            : null;
        return task is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ConfigureAwait" } configure }
            ? configure.Expression
            : task;
    }

    /// <summary><c>task.IsCompleted…</c>, or <c>task.Wait(timeout)</c>, whose result says whether the task finished.</summary>
    private static bool IsCompletionCheck(MemberAccessExpressionSyntax access) =>
        access.Name.Identifier.ValueText.StartsWith("IsCompleted", StringComparison.Ordinal)
        || access.Name.Identifier.ValueText == "Wait" && access.Parent is InvocationExpressionSyntax { ArgumentList.Arguments.Count: > 0 };

    /// <summary>The parameter of a <c>ContinueWith</c> callback: <c>t =&gt; t.Result</c>.</summary>
    private static bool IsContinuationParameter(ISymbol symbol, SyntaxNode blocking) =>
        symbol is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } }
        && blocking.Ancestors().OfType<AnonymousFunctionExpressionSyntax>().FirstOrDefault() is { Parent: ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax continuation } }
        && continuation.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ContinueWith" };

    /// <summary>Whether the task is known to have finished where it is blocked on.</summary>
    private static bool IsFinished(ExpressionSyntax task, SyntaxNode blocking, SemanticModel model, CancellationToken ct)
    {
        while (task is ParenthesizedExpressionSyntax p)
        {
            task = p.Expression;
        }

        if (model.GetSymbolInfo(task, ct).Symbol is not { } symbol || symbol is not (ILocalSymbol or IParameterSymbol or IFieldSymbol or IPropertySymbol))
        {
            return false;
        }

        if (IsContinuationParameter(symbol, blocking))
        {
            return true;
        }

        bool Mentions(SyntaxNode n) => n.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Any(id => id.Identifier.ValueText == symbol.Name && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id, ct).Symbol, symbol));

        // await task; … task.Result, await Task.WhenAll(a, b); … a.Result, if (task.IsCompleted) … task.Result,
        // if (!task.Wait(timeout)) return; … task.Result. Anywhere earlier in the function, so it leans towards silence.
        var function = AsyncCode.EnclosingFunction(blocking);
        return function is not null && function.DescendantNodes()
            .TakeWhile(n => n.SpanStart < blocking.SpanStart)
            .Any(n => n.Span.End <= blocking.SpanStart && n switch
            {
                AwaitExpressionSyntax a => Mentions(a.Expression),
                MemberAccessExpressionSyntax m => IsCompletionCheck(m) && Mentions(m.Expression),
                _ => false,
            });
    }
}
