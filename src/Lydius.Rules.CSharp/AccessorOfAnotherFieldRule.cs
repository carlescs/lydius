using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Getters and setters that only read or write a field named after another property of the class, usually a
/// copy-and-paste mistake.
/// </summary>
[LydiusRule(
    "csharp/accessor-of-another-field",
    FindingKind.Sast,
    "Property that uses another property's field",
    Severity.Medium,
    "Getters and setters that only read or write a field named after another property of the class, usually a copy-and-paste mistake.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4275",
    Group = "Reliability")]
public sealed class AccessorOfAnotherFieldRule : CSharpNodeRule<AccessorDeclarationSyntax>
{
    protected override RuleMatch? Check(AccessorDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Parent?.Parent is not PropertyDeclarationSyntax { Parent: TypeDeclarationSyntax type } property || Field(node) is not { } field)
        {
            return null;
        }

        var own = Key(property.Identifier.ValueText);
        var used = Key(field.Identifier.ValueText);
        var fields = type.Members.OfType<FieldDeclarationSyntax>().SelectMany(f => f.Declaration.Variables).Select(v => Key(v.Identifier.ValueText)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return !string.Equals(own, used, StringComparison.OrdinalIgnoreCase) && fields.Contains(own) && fields.Contains(used)
            && type.Members.OfType<PropertyDeclarationSyntax>().Any(p => string.Equals(Key(p.Identifier.ValueText), used, StringComparison.OrdinalIgnoreCase))
            ? At(field, $"{property.Identifier.ValueText} uses {field.Identifier.ValueText}, the field of another property. Use its own field.")
            : null;
    }

    private static string Key(string name) => name.TrimStart('_');

    private static IdentifierNameSyntax? Field(AccessorDeclarationSyntax accessor)
    {
        var expression = accessor.ExpressionBody?.Expression ?? accessor.Body?.Statements switch
        {
            [ReturnStatementSyntax { Expression: { } returned }] => returned,
            [ExpressionStatementSyntax statement] => statement.Expression,
            _ => null,
        };
        if (accessor.IsKind(SyntaxKind.SetAccessorDeclaration) || accessor.IsKind(SyntaxKind.InitAccessorDeclaration))
        {
            expression = expression is AssignmentExpressionSyntax { Right: IdentifierNameSyntax { Identifier.ValueText: "value" } } set ? set.Left : null;
        }

        return expression switch
        {
            IdentifierNameSyntax name => name,
            MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax, Name: IdentifierNameSyntax name } => name,
            _ => null,
        };
    }
}
