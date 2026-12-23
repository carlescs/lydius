using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Local <c>StringBuilder</c>s that are filled but whose text is never used.
/// </summary>
[LydiusRule(
    "csharp/unused-stringbuilder",
    FindingKind.Sast,
    "StringBuilder never read",
    Severity.Low,
    "Local StringBuilders that are filled but whose text is never used.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3063",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedStringbuilderRule : CSharpNodeRule<VariableDeclaratorSyntax>
{
    protected override RuleMatch? Check(VariableDeclaratorSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Initializer?.Value is not BaseObjectCreationExpressionSyntax creation || !Facts.Is(model.GetTypeInfo(creation, ct).Type, "System.Text.StringBuilder") || node.FirstAncestorOrSelf<MemberDeclarationSyntax>() is not { } member || node.Parent?.Parent is not LocalDeclarationStatementSyntax)
        {
            return null;
        }

        var uses = member.DescendantNodes().OfType<IdentifierNameSyntax>().Where(i => i.Identifier.ValueText == node.Identifier.ValueText).ToList();
        return uses.Count > 0 && uses.All(IsOnlyFilled) ? At(node, node.Identifier, $"{node.Identifier.ValueText} is filled, but its text is never used. Remove it, or use the result.") : null;
    }

    /// <summary>The start of a chain of appends that is a statement of its own.</summary>
    private static bool IsOnlyFilled(IdentifierNameSyntax use)
    {
        ExpressionSyntax current = use;
        while (current.Parent is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Append" or "AppendLine" or "AppendFormat" or "AppendJoin" or "Insert" or "Clear" or "Replace" or "Remove" } access && access.Expression == current && access.Parent is InvocationExpressionSyntax call)
        {
            current = call;
        }

        return current != use && current.Parent is ExpressionStatementSyntax;
    }
}
