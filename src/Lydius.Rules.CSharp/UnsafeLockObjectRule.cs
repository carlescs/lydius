using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>lock</c> statements on an object that does not keep the lock to one class and one critical section
/// (CWE-667): <c>typeof(…)</c> and other <c>Type</c> objects and strings (shared across the process, so unrelated code
/// can take the same lock), a field that is not <c>readonly</c> (assigning it swaps the lock while threads hold the old
/// one), and a local created in the method (every call locks its own object, so nothing is excluded). <c>this</c> is
/// <c>csharp/lock-on-this</c>.
/// </summary>
[LydiusRule(
    "csharp/unsafe-lock-object",
    FindingKind.Sast,
    "Unsafe lock object",
    Severity.Medium,
    "lock on Type objects, strings, non-readonly fields or objects created for the call, which do not exclude other threads reliably.",
    HelpUri = "https://cwe.mitre.org/data/definitions/667.html",
    Group = "Reliability")]
public sealed class UnsafeLockObjectRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var statement in root.DescendantNodes().OfType<LockStatementSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (Problem(Expressions.Unwrap(statement.Expression), model, ct) is { } problem)
            {
                yield return new RuleMatch(statement.Expression, $"Locking on {problem} (CWE-667). Lock on a private readonly object or System.Threading.Lock field of this class instead.");
            }
        }
    }

    private static string? Problem(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        if (expression is TypeOfExpressionSyntax)
        {
            return "a Type object shares the lock with any code in the process that locks the same type";
        }

        var type = model.GetTypeInfo(expression, ct).Type;
        if (type?.SpecialType == SpecialType.System_String)
        {
            return "a string shares the lock with any code that locks an equal interned string";
        }

        if (TypeRef.From(type) is { IsResolved: true } typeRef && typeRef.Is("System.Type"))
        {
            return "a Type object shares the lock with any code in the process that locks the same type";
        }

        switch (model.GetSymbolInfo(expression, ct).Symbol)
        {
            case IFieldSymbol { IsReadOnly: false, IsConst: false } field:
                return $"field '{field.Name}', which is not readonly, lets an assignment swap the lock while other threads hold the old object";
            case ILocalSymbol local when CreatedHere(local, ct):
                return $"'{local.Name}', created in this method, gives every call its own lock, so the lock excludes nothing";
            default:
                return expression is BaseObjectCreationExpressionSyntax
                    ? "a new object gives every call its own lock, so the lock excludes nothing"
                    : null;
        }
    }

    private static bool CreatedHere(ILocalSymbol local, CancellationToken ct) =>
        local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(ct) is VariableDeclaratorSyntax { Initializer.Value: var value }
        && Expressions.Unwrap(value) is BaseObjectCreationExpressionSyntax;
}
