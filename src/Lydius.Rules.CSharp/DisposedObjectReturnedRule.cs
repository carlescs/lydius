using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Objects returned from inside the <c>using</c> that disposes them: <c>using var s = File.OpenRead(p); return s;</c>, or
/// wrapped in a new disposable (<c>return new StreamReader(s);</c>, <c>return new HttpClient(handler);</c>). The
/// <c>using</c> disposes the object as the method returns, so the caller gets a dead object and the first call on it
/// throws <c>ObjectDisposedException</c>.
/// <para>
/// Both arms of a conditional (<c>return ok ? s : null;</c>) count. Returns from a lambda or local function inside the
/// scope are not reported: they run later, maybe while the object is still alive. To hand the object over, drop the
/// <c>using</c> and let the caller dispose it.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/disposed-object-returned",
    FindingKind.Sast,
    "Disposed object returned",
    Severity.Medium,
    "Objects returned, alone or wrapped in a new disposable, from inside the using that disposes them, so the caller gets a disposed object.",
    HelpUri = "https://cwe.mitre.org/data/definitions/672.html",
    Group = "Reliability")]
public sealed class DisposedObjectReturnedRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct) =>
        Disposables.UsingVariables(root, model, ct).SelectMany(variable => ReturnedValues(variable)
            .Select(value => Match(value, variable.Symbol, model, ct)).OfType<RuleMatch>());

    /// <summary>What the function returns while <paramref name="variable"/> is alive.</summary>
    private static IEnumerable<ExpressionSyntax> ReturnedValues(Disposables.UsingVariable variable) =>
        variable.Scope.DescendantNodesAndSelf().OfType<ReturnStatementSyntax>()
            .Where(statement => statement.Expression is not null && AsyncCode.EnclosingFunction(statement) == variable.Function)
            .SelectMany(statement => Values(statement.Expression!));

    private static RuleMatch? Match(ExpressionSyntax value, ISymbol symbol, SemanticModel model, CancellationToken ct)
    {
        if (Disposables.Names(value, symbol, model, ct))
        {
            return new RuleMatch(value,
                $"'{symbol.Name}' is returned from inside the using that disposes it, so the caller gets a disposed object and its first use throws ObjectDisposedException (CWE-672). Drop the using and let the caller dispose it.");
        }

        if (value is BaseObjectCreationExpressionSyntax { ArgumentList: { } arguments } creation
            && arguments.Arguments.Any(a => Disposables.Names(Disposables.Unwrap(a.Expression), symbol, model, ct))
            && model.GetTypeInfo(creation, ct).Type is { TypeKind: not TypeKind.Error } wrapper && Disposables.IsDisposable(wrapper))
        {
            return new RuleMatch(creation,
                $"This {Disposables.Display(wrapper)} wraps '{symbol.Name}', which the using around it disposes as the method returns, so the caller gets an object built on a disposed one (CWE-672). Drop the using and let the wrapper own it.");
        }

        return null;
    }

    /// <summary>What a return statement may give back: the expression, or both arms of a conditional.</summary>
    private static IEnumerable<ExpressionSyntax> Values(ExpressionSyntax expression)
    {
        expression = Disposables.Unwrap(expression);
        if (expression is ConditionalExpressionSyntax conditional)
        {
            return Values(conditional.WhenTrue).Concat(Values(conditional.WhenFalse));
        }

        return [expression];
    }
}
