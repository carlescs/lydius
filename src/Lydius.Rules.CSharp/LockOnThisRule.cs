using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>lock (this)</c>, and <c>Monitor.Enter(this)</c>/<c>Monitor.TryEnter(this)</c>, which lock on an object that
/// every caller holding a reference can lock too (CWE-412): code outside the class can take the same lock, blocking
/// it or deadlocking with it. A private <c>readonly object</c> (or <c>System.Threading.Lock</c>) keeps the lock to
/// the class. Casts and parentheses around <c>this</c> are seen through; members of <c>this</c>
/// (<c>lock (this.gate)</c>) are not reported.
/// </summary>
[LydiusRule(
    "csharp/lock-on-this",
    FindingKind.Sast,
    "Lock on this",
    Severity.Low,
    "lock (this) and Monitor.Enter/TryEnter(this), which let code outside the class take the same lock.",
    HelpUri = "https://cwe.mitre.org/data/definitions/412.html",
    Group = "Reliability")]
public sealed class LockOnThisRule : ICSharpRule
{
    private const string Message =
        "Locking on 'this' lets any code holding a reference to this object take the same lock, so it can block this class or deadlock with it (CWE-412). Lock on a private readonly object or a System.Threading.Lock field instead.";

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            switch (node)
            {
                case LockStatementSyntax statement when IsThis(statement.Expression):
                    yield return new RuleMatch(statement.Expression, Message);
                    break;

                case InvocationExpressionSyntax { ArgumentList.Arguments: [var first, ..] } invocation
                    when IsThis(first.Expression) && IsMonitorEnter(invocation, model, ct):
                    yield return new RuleMatch(invocation, Message);
                    break;
            }
        }
    }

    private static bool IsThis(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    break;
                case CastExpressionSyntax cast:
                    expression = cast.Expression;
                    break;
                case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.AsExpression):
                    expression = binary.Left;
                    break;
                default:
                    return expression is ThisExpressionSyntax;
            }
        }
    }

    private static bool IsMonitorEnter(InvocationExpressionSyntax invocation, SemanticModel model, CancellationToken ct)
    {
        if (model.GetSymbolInfo(invocation, ct) is { Symbol: IMethodSymbol method })
        {
            return method.Name is "Enter" or "TryEnter"
                && TypeRef.From(method.ContainingType)?.Is("System.Threading.Monitor") == true;
        }

        // Unresolved (source-only mode or a broken build): go by the written name.
        return invocation.Expression is MemberAccessExpressionSyntax
        {
            Name.Identifier.ValueText: "Enter" or "TryEnter",
            Expression: var receiver,
        } && receiver switch
        {
            IdentifierNameSyntax id => id.Identifier.ValueText == "Monitor",
            QualifiedNameSyntax or MemberAccessExpressionSyntax => receiver.ToString().EndsWith(".Monitor", StringComparison.Ordinal),
            _ => false,
        };
    }
}
