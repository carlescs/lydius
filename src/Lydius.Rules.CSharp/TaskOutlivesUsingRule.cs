using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Tasks returned, without <c>await</c>, from inside a <c>using</c> whose object the task still needs:
/// <c>using var client = new HttpClient(); return client.GetStringAsync(url);</c>. The method returns as soon as the
/// task starts, the <c>using</c> disposes the object, and the task fails with <c>ObjectDisposedException</c> or a
/// cancelled request, or reads a closed stream. Only functions that are not <c>async</c> are read; awaiting is the fix.
/// <para>
/// The task needs the object when it comes from a call on it (also through members: <c>connection.CreateCommand().ExecuteNonQueryAsync()</c>),
/// from a call taking it, a disposable made from it or a <c>CancellationToken</c> it gives (<c>cts.Token</c>) as an argument, or
/// from a call taking a lambda that uses it. A value read synchronously first is not reported:
/// <c>return Task.FromResult(reader.ReadToEnd());</c> is fine.
/// </para>
/// </summary>
[LydiusRule(
    "csharp/task-outlives-using",
    FindingKind.Sast,
    "Task outlives its using",
    Severity.Medium,
    "Tasks returned without await from inside a using whose object they still use, so the object is disposed while the task runs.",
    HelpUri = "https://cwe.mitre.org/data/definitions/672.html",
    Group = "Reliability")]
public sealed class TaskOutlivesUsingRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var variable in Disposables.UsingVariables(root, model, ct))
        {
            if (AsyncCode.InAsyncFunction(variable.Scope))
            {
                continue;
            }

            foreach (var statement in variable.Scope.DescendantNodesAndSelf().OfType<ReturnStatementSyntax>())
            {
                if (statement.Expression is not { } returned || AsyncCode.EnclosingFunction(statement) != variable.Function
                    || !AsyncCode.IsAwaitable(model.GetTypeInfo(returned, ct).Type))
                {
                    continue;
                }

                var used = returned.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
                    .Any(reference => Disposables.Names(reference, variable.Symbol, model, ct) && FeedsTask(reference, returned, model, ct));
                if (used)
                {
                    yield return new RuleMatch(returned,
                        $"This task still uses '{variable.Symbol.Name}', but the using around it disposes '{variable.Symbol.Name}' as soon as the method returns the unfinished task, so the task fails or reads a disposed object (CWE-672). Make the method async and await the task.");
                }
            }
        }
    }

    /// <summary>Whether the task that <paramref name="returned"/> gives back is made from <paramref name="reference"/>.</summary>
    private static bool FeedsTask(IdentifierNameSyntax reference, ExpressionSyntax returned, SemanticModel model, CancellationToken ct)
    {
        // A lambda that uses the variable carries it into whatever runs the lambda.
        SyntaxNode value = reference.Ancestors().TakeWhile(a => a != returned.Parent).OfType<AnonymousFunctionExpressionSyntax>().LastOrDefault()
            ?? (SyntaxNode)reference;
        var carriesResource = true;
        while (value != returned && value.Parent is { } parent)
        {
            switch (parent)
            {
                case ParenthesizedExpressionSyntax or CastExpressionSyntax or PostfixUnaryExpressionSyntax:
                    value = parent;
                    continue;
                case MemberAccessExpressionSyntax access when access.Expression == value:
                    value = access.Parent is InvocationExpressionSyntax invocation && invocation.Expression == access ? invocation : access;
                    break;
                case ConditionalAccessExpressionSyntax conditional when conditional.Expression == value:
                    value = conditional;
                    break;
                case ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax } arguments }
                    when carriesResource || CarriesResource(model.GetTypeInfo(value, ct).Type):
                    value = arguments.Parent!;
                    break;
                default:
                    return false;
            }

            if (AsyncCode.IsAwaitable(model.GetTypeInfo(value, ct).Type))
            {
                return true;
            }

            carriesResource = false;
        }

        return false;
    }

    /// <summary>A value made from the resource that stops working once it is disposed.</summary>
    private static bool CarriesResource(ITypeSymbol? type) =>
        type is { TypeKind: not TypeKind.Error }
        && (Disposables.IsDisposable(type) || TypeRef.From(type) is { } typeRef && typeRef.Is("System.Threading.CancellationToken"));
}
