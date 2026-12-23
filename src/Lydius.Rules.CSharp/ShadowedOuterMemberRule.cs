using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Members of a nested class named like a <c>static</c> or <c>const</c> member of the class around it.
/// </summary>
[LydiusRule(
    "csharp/shadowed-outer-member",
    FindingKind.Sast,
    "Nested class hides an outer static member",
    Severity.Low,
    "Members of a nested class named like a static or const member of the class around it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3218",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ShadowedOuterMemberRule : CSharpNodeRule<MemberDeclarationSyntax>
{
    protected override RuleMatch? Check(MemberDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Parent is not TypeDeclarationSyntax { Parent: TypeDeclarationSyntax outer } inner || Name(node) is not { ValueText.Length: > 0 } name || node.Has(SyntaxKind.OverrideKeyword))
        {
            return null;
        }

        return outer.Members.Any(m => (m.Has(SyntaxKind.StaticKeyword) || m.Has(SyntaxKind.ConstKeyword)) && m != inner && Name(m).ValueText == name.ValueText)
            ? At(node, name, $"{name.ValueText} hides the member of {outer.Identifier.ValueText} with the same name. Rename one of them.")
            : null;
    }

    private static SyntaxToken Name(MemberDeclarationSyntax member) => member switch
    {
        FieldDeclarationSyntax field => field.Declaration.Variables[0].Identifier,
        PropertyDeclarationSyntax property => property.Identifier,
        MethodDeclarationSyntax method => method.Identifier,
        _ => default,
    };
}
