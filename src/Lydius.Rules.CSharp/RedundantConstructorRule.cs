using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A public parameterless constructor that is empty and the only one, and <c>: base()</c> without arguments.
/// </summary>
[LydiusRule(
    "csharp/redundant-constructor",
    FindingKind.Sast,
    "Redundant constructor",
    Severity.Info,
    "A public parameterless constructor that is empty and the only one, and : base() without arguments.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3253",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantConstructorRule : CSharpNodeRule<ConstructorDeclarationSyntax>
{
    protected override RuleMatch? Check(ConstructorDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Initializer is { ThisOrBaseKeyword.RawKind: (int)SyntaxKind.BaseKeyword, ArgumentList.Arguments.Count: 0 } initializer)
        {
            return At(initializer, "The compiler calls base() itself. Leave it out.");
        }

        return node.Has(SyntaxKind.PublicKeyword) && node.ParameterList.Parameters.Count == 0 && node.Body is { Statements.Count: 0 } body && node.AttributeLists.Count == 0 && node.Parent is ClassDeclarationSyntax { ParameterList: null } type
                && type.Members.OfType<ConstructorDeclarationSyntax>().Count(c => !c.Has(SyntaxKind.StaticKeyword)) == 1 && !type.Has(SyntaxKind.AbstractKeyword)
                && !body.DescendantTrivia().Any(t => t.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia) && !Facts.IsPartial(type)
                ? At(node, node.Identifier, "The compiler writes this constructor itself. Remove it.")
                : null;
    }
}
