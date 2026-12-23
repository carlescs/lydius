using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Objects created as a statement of their own and never used, although their type does nothing in its constructor
/// that outlives it.
/// </summary>
[LydiusRule(
    "csharp/dropped-object",
    FindingKind.Sast,
    "Object created and dropped",
    Severity.Low,
    "Objects created as a statement of their own and never used, although their type does nothing in its constructor that outlives it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1848",
    Group = "Reliability")]
public sealed class DroppedObjectRule : CSharpNodeRule<ObjectCreationExpressionSyntax>
{
    protected override RuleMatch? Check(ObjectCreationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Parent is not ExpressionStatementSyntax || model.GetTypeInfo(node, ct).Type is not { TypeKind: TypeKind.Class or TypeKind.Struct } type)
        {
            return null;
        }

        // Constructors of the project's own types may register themselves; exceptions have a rule of their own.
        return type.ContainingAssembly is not null && !type.Locations.Any(l => l.IsInSource) && !Facts.IsOrDerives(type, "System.Exception")
            && !Facts.IsOrDerives(type, "System.IDisposable") && type.ContainingNamespace?.ToDisplayString() is { } ns && ns.StartsWith("System", StringComparison.Ordinal)
            && ns is not ("System.Threading" or "System.Diagnostics")
            ? At(node, $"This {type.Name} is created and dropped at once. Use it, or remove it.")
            : null;
    }
}
