using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods called on a local or parameter after it was disposed: <c>x.Dispose();</c> (or <c>await x.DisposeAsync();</c>,
/// <c>x?.Dispose();</c>, or a <c>using (x) { … }</c> statement) followed, later in the same block, by <c>x.Read()</c>.
/// Disposed objects throw <c>ObjectDisposedException</c>, or worse, quietly do nothing.
/// <para>
/// Only the statements after the disposal in the same block are read, so the rule follows no branches. It stops at the
/// first assignment to the variable and at the first use that passes it on (an argument, <c>out</c>, a return), and
/// skips lambdas and local functions, which may run before. Property reads are not reported (some still work), nor
/// are calls that are safe on disposed objects: <c>Dispose</c>/<c>Close</c> again, <c>ToString</c>, <c>GetType</c>,
/// <c>Equals</c>, <c>GetHashCode</c>, and <c>MemoryStream.ToArray</c>/<c>GetBuffer</c>.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/use-after-dispose",
    FindingKind.Sast,
    "Use after dispose",
    Severity.Medium,
    "Methods called on a local or parameter after Dispose, DisposeAsync or a using statement disposed it in the same block.",
    HelpUri = "https://cwe.mitre.org/data/definitions/672.html",
    Group = "Reliability")]
public sealed class UseAfterDisposeRule : ICSharpRule
{
    private static readonly HashSet<string> SafeAfterDispose = new(StringComparer.Ordinal)
    {
        "ToString", "GetType", "Equals", "GetHashCode", "ReferenceEquals",
    };

    private static readonly HashSet<string> SafeOnMemoryStream = new(StringComparer.Ordinal) { "ToArray", "GetBuffer", "TryGetBuffer" };

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var statement in root.DescendantNodes().OfType<StatementSyntax>())
        {
            if (Disposed(statement) is not { } name || Following(statement) is not { } following
                || model.GetSymbolInfo(name, ct).Symbol is not { } symbol || symbol is not (ILocalSymbol or IParameterSymbol))
            {
                continue;
            }

            var how = statement is UsingStatementSyntax ? "the using statement above disposed it" : $"'{statement.ToString().Trim().TrimEnd(';')}' above disposed it";
            if (FirstCallAfterDispose(symbol, following, AsyncCode.EnclosingFunction(statement), model, ct) is { } call)
            {
                yield return new RuleMatch(call,
                    $"'{symbol.Name}' is used here after {how}, so this call throws ObjectDisposedException or works on a released resource (CWE-672). Use it before disposing it, or create a new one.");
            }
        }
    }

    /// <summary>The variable that <c>x.Dispose();</c>, <c>await x.DisposeAsync();</c>, <c>x?.Dispose();</c> or <c>using (x) …</c> disposes.</summary>
    private static IdentifierNameSyntax? Disposed(StatementSyntax statement)
    {
        if (statement is UsingStatementSyntax { Expression: { } used })
        {
            return Disposables.Unwrap(used) as IdentifierNameSyntax;
        }

        if (statement is not ExpressionStatementSyntax { Expression: var expression })
        {
            return null;
        }

        if (expression is AwaitExpressionSyntax awaited)
        {
            expression = awaited.Expression;
        }

        if (expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ConfigureAwait" } configure })
        {
            expression = configure.Expression;
        }

        return expression switch
        {
            InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax name } access, ArgumentList.Arguments.Count: 0 }
                when IsDispose(access.Name.Identifier.ValueText) => name,
            ConditionalAccessExpressionSyntax { Expression: IdentifierNameSyntax name, WhenNotNull: InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax binding, ArgumentList.Arguments.Count: 0 } }
                when IsDispose(binding.Name.Identifier.ValueText) => name,
            _ => null,
        };
    }

    private static bool IsDispose(string name) => name is "Dispose" or "DisposeAsync";

    /// <summary>The statements after <paramref name="statement"/> in its block or switch section.</summary>
    private static IEnumerable<StatementSyntax>? Following(StatementSyntax statement) => statement.Parent switch
    {
        BlockSyntax block => block.Statements.SkipWhile(s => s != statement).Skip(1),
        SwitchSectionSyntax section => section.Statements.SkipWhile(s => s != statement).Skip(1),
        _ => null,
    };

    private static InvocationExpressionSyntax? FirstCallAfterDispose(
        ISymbol symbol, IEnumerable<StatementSyntax> following, SyntaxNode? function, SemanticModel model, CancellationToken ct)
    {
        foreach (var statement in following)
        {
            var references = statement.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
                .Where(reference => Disposables.Names(reference, symbol, model, ct) && AsyncCode.EnclosingFunction(reference) == function);
            foreach (var reference in references)
            {
                switch (Disposables.UseAt(reference))
                {
                    case Disposables.Use.Assigned or Disposables.Use.Escapes:
                        return null;
                    case Disposables.Use.Receiver when Call(reference) is { } call && !SafeCall(call, reference, model, ct):
                        return call.Invocation;
                }
            }
        }

        return null;
    }

    /// <summary>The call made on <paramref name="reference"/> (<c>x.M()</c>, <c>x?.M()</c>), with the method's name; null for property and element reads.</summary>
    private static (InvocationExpressionSyntax Invocation, string Name)? Call(IdentifierNameSyntax reference) => reference.Parent switch
    {
        MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax invocation } access when access.Expression == reference && invocation.Expression == access =>
            (invocation, access.Name.Identifier.ValueText),
        ConditionalAccessExpressionSyntax { WhenNotNull: InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax binding } invocation } conditional
            when conditional.Expression == reference => (invocation, binding.Name.Identifier.ValueText),
        _ => null,
    };

    private static bool SafeCall((InvocationExpressionSyntax Invocation, string Name) call, IdentifierNameSyntax reference, SemanticModel model, CancellationToken ct) =>
        SafeAfterDispose.Contains(call.Name)
        || SafeOnMemoryStream.Contains(call.Name)
        && TypeRef.SelfAndBases(model.GetTypeInfo(reference, ct).Type).Any(t => t.Is("System.IO.MemoryStream"));
}
