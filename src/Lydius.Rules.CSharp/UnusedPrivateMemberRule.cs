using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Private methods, fields, properties, events, constructors aside, and nested types that nothing in their class
/// names (members with attributes and partial types are left out).
/// </summary>
[LydiusRule(
    "csharp/unused-private-member",
    FindingKind.Sast,
    "Unused private member",
    Severity.Low,
    "Private methods, fields, properties, events, constructors aside, and nested types that nothing in their class names (members with attributes and partial types are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1144",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedPrivateMemberRule : CSharpNodeRule<MemberDeclarationSyntax>
{
    protected override RuleMatch? Check(MemberDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!Facts.IsPrivate(node) || node.AttributeLists.Count > 0 || node.Parent is not TypeDeclarationSyntax type || Facts.IsPartial(type)
            || node.Modifiers.Any(m => m.Kind() is SyntaxKind.OverrideKeyword or SyntaxKind.PartialKeyword or SyntaxKind.ExternKeyword or SyntaxKind.StaticKeyword) && node is MethodDeclarationSyntax { Identifier.ValueText: "Main" })
        {
            return null;
        }

        var name = node switch
        {
            MethodDeclarationSyntax { ExplicitInterfaceSpecifier: null } method => method.Identifier,
            PropertyDeclarationSyntax { ExplicitInterfaceSpecifier: null } property => property.Identifier,
            FieldDeclarationSyntax { Declaration.Variables: [{ } single] } when single.Initializer?.Value is not (ObjectCreationExpressionSyntax or InvocationExpressionSyntax) => single.Identifier,
            TypeDeclarationSyntax nested when !Facts.IsPartial(nested) => nested.Identifier,
            _ => default,
        };
        if (name.ValueText is { Length: > 0 } text && !text.StartsWith("ShouldSerialize", StringComparison.Ordinal)
            && Facts.TimesNamed(type, text) == (node is TypeDeclarationSyntax nestedType ? 1 + nestedType.Members.OfType<ConstructorDeclarationSyntax>().Count() : 1))
        {
            return At(node, name, $"Nothing uses {text}. Remove it.");
        }

        return null;
    }
}
