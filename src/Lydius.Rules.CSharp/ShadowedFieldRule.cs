using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Local variables with the same name as a field or property of their class: the two are easily confused.
/// </summary>
[LydiusRule(
    "csharp/shadowed-field",
    FindingKind.Sast,
    "Local variable hides a field",
    Severity.Low,
    "Local variables with the same name as a field or property of their class: the two are easily confused.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1117",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ShadowedFieldRule : CSharpNodeRule<VariableDeclaratorSyntax>
{
    protected override RuleMatch? Check(VariableDeclaratorSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Parent?.Parent is not LocalDeclarationStatementSyntax || node.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } type)
        {
            return null;
        }

        var name = node.Identifier.ValueText;
        var isStatic = node.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault(m => m is not TypeDeclarationSyntax)?.Has(SyntaxKind.StaticKeyword) == true;
        var hidden = type.Members.Any(m => (!isStatic || m.Has(SyntaxKind.StaticKeyword) || m.Has(SyntaxKind.ConstKeyword)) && m switch
        {
            FieldDeclarationSyntax field => field.Declaration.Variables.Any(v => v.Identifier.ValueText == name),
            PropertyDeclarationSyntax property => property.Identifier.ValueText == name,
            _ => false,
        });
        return hidden ? At(node, node.Identifier, $"{name} hides the member of the same name in {type.Identifier.ValueText}. Rename one of them.") : null;
    }
}
