using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private methods that return a value which every call in the class drops.
/// </summary>
[LydiusRule(
    "csharp/unused-return-value",
    FindingKind.Sast,
    "Return value nobody uses",
    Severity.Low,
    "Private methods that return a value which every call in the class drops.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3241",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedReturnValueRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!Facts.IsPrivate(node) || node.Parent is not TypeDeclarationSyntax type || Facts.IsPartial(type) || node.AttributeLists.Count > 0 || node.ReturnType is PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.VoidKeyword }
            || Expressions.NameOf(node.ReturnType) is "Task" or "ValueTask" || node.ExplicitInterfaceSpecifier is not null)
        {
            return null;
        }

        var name = node.Identifier.ValueText;
        var uses = type.DescendantNodes().OfType<SimpleNameSyntax>().Where(n => n.Identifier.ValueText == name).ToList();
        return uses.Count > 0 && uses.All(u => (u.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } self ? self : (SyntaxNode)u).Parent is InvocationExpressionSyntax { Parent: ExpressionStatementSyntax })
            && type.Members.OfType<MethodDeclarationSyntax>().Count(m => m.Identifier.ValueText == name) == 1
            ? At(node, node.Identifier, $"No call uses what {name} returns. Return void, or use the result.")
            : null;
    }
}
