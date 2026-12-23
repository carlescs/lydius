using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Properties whose accessors only read and write a private field.
/// </summary>
[LydiusRule(
    "csharp/trivial-property",
    FindingKind.Sast,
    "Property that could be auto-implemented",
    Severity.Low,
    "Properties whose accessors only read and write a private field.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2292",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TrivialPropertyRule : CSharpNodeRule<PropertyDeclarationSyntax>
{
    protected override RuleMatch? Check(PropertyDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.AccessorList?.Accessors is not [var get, var set] || Body(get) is not IdentifierNameSyntax field || node.Parent is not TypeDeclarationSyntax type)
        {
            return null;
        }

        return Body(set) is AssignmentExpressionSyntax { Left: IdentifierNameSyntax written, Right: IdentifierNameSyntax { Identifier.ValueText: "value" } } && written.Identifier.ValueText == field.Identifier.ValueText
            && type.Members.OfType<FieldDeclarationSyntax>().Any(f => Facts.IsPrivate(f) && f.AttributeLists.Count == 0 && f.Declaration.Variables.Any(v => v.Identifier.ValueText == field.Identifier.ValueText))
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} only wraps {field.Identifier.ValueText}. Write {{ get; set; }} and remove the field.")
            : null;
    }

    private static ExpressionSyntax? Body(AccessorDeclarationSyntax accessor) => accessor.ExpressionBody?.Expression ?? accessor.Body?.Statements switch
    {
        [ReturnStatementSyntax { Expression: { } returned }] => returned,
        [ExpressionStatementSyntax statement] => statement.Expression,
        _ => null,
    };
}
