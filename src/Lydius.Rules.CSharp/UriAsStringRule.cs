using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public parameters, return values and properties named <c>…Url</c> or <c>…Uri</c> of the type <c>string</c>.
/// </summary>
[LydiusRule(
    "csharp/uri-as-string",
    FindingKind.Sast,
    "URL kept as a string",
    Severity.Info,
    "Public parameters, return values and properties named …Url or …Uri of the type string.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3994",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class UriAsStringRule : CSharpNodeRule<SyntaxNode>
{
    protected override RuleMatch? Check(SyntaxNode node, SemanticModel model, CancellationToken ct) =>
        node switch
        {
            PropertyDeclarationSyntax property when property.Has(SyntaxKind.PublicKeyword) && IsText(property.Type) && IsUri(property.Identifier.ValueText) => At(property.Type, Message),
            MethodDeclarationSyntax method when method.Has(SyntaxKind.PublicKeyword) && !method.Has(SyntaxKind.OverrideKeyword) && IsText(method.ReturnType) && IsUri(method.Identifier.ValueText) => At(method.ReturnType, Message),
            ParameterSyntax { Type: { } type, Parent.Parent: MethodDeclarationSyntax method } parameter when method.Has(SyntaxKind.PublicKeyword) && !method.Has(SyntaxKind.OverrideKeyword) && IsText(type) && IsUri(parameter.Identifier.ValueText) => At(type, Message),
            _ => null,
        };

    private const string Message = "A Uri is checked once and cannot be confused with other text.";

    private static bool IsText(TypeSyntax type) => type.ToString().TrimEnd('?') == "string";

    private static bool IsUri(string name) => name.EndsWith("url", StringComparison.OrdinalIgnoreCase) || name.EndsWith("uri", StringComparison.OrdinalIgnoreCase);
}
