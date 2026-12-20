using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A <c>return;</c> at the end of a <c>void</c> method or local function, or a <c>continue;</c> at the end
/// of a loop body, is redundant because control reaches the end of the block anyway.
/// </summary>
[LydiusRule(
    "csharp/redundant-jump",
    FindingKind.Sast,
    "Redundant jump statement",
    Severity.Low,
    "Redundant return; at the end of a void method or continue; at the end of a loop body.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3626",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantJumpRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            if (node is ReturnStatementSyntax { Expression: null } ret && IsTrailingVoidReturn(ret))
            {
                yield return new RuleMatch(ret, "Remove this redundant 'return;' statement at the end of the method.");
            }
            else if (node is ContinueStatementSyntax cont && IsTrailingContinue(cont))
            {
                yield return new RuleMatch(cont, "Remove this redundant 'continue;' statement at the end of the loop.");
            }
        }
    }

    private static bool IsTrailingVoidReturn(ReturnStatementSyntax ret)
    {
        if (ret.Parent is not BlockSyntax block || block.Statements.LastOrDefault() != ret)
        {
            return false;
        }

        return block.Parent switch
        {
            MethodDeclarationSyntax m => m.ReturnType is PredefinedTypeSyntax p && p.Keyword.IsKind(SyntaxKind.VoidKeyword),
            ConstructorDeclarationSyntax or DestructorDeclarationSyntax => true,
            LocalFunctionStatementSyntax lf => lf.ReturnType is PredefinedTypeSyntax p && p.Keyword.IsKind(SyntaxKind.VoidKeyword),
            _ => false,
        };
    }

    private static bool IsTrailingContinue(ContinueStatementSyntax cont)
    {
        if (cont.Parent is not BlockSyntax block || block.Statements.LastOrDefault() != cont)
        {
            return false;
        }

        return block.Parent is ForStatementSyntax or ForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax;
    }
}
