using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods and properties whose name does not start with a capital, or has an underscore in it (tests, overrides and
/// native methods are left out).
/// </summary>
[LydiusRule(
    "csharp/member-naming",
    FindingKind.Sast,
    "Method or property not named in PascalCase",
    Severity.Low,
    "Methods and properties whose name does not start with a capital, or has an underscore in it (tests, overrides and native methods are left out).",
    HelpUri = "https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MemberNamingRule : CSharpNodeRule<MemberDeclarationSyntax>
{
    protected override RuleMatch? Check(MemberDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        var identifier = node switch
        {
            MethodDeclarationSyntax method when !Facts.IsTest(method) && method.ExplicitInterfaceSpecifier is null => method.Identifier,
            PropertyDeclarationSyntax { ExplicitInterfaceSpecifier: null } property => property.Identifier,
            _ => default,
        };
        var name = identifier.ValueText ?? string.Empty;
        return name.Length > 0 && (char.IsLower(name[0]) || name.Contains('_')) && !node.Has(SyntaxKind.OverrideKeyword) && !node.Has(SyntaxKind.ExternKeyword) && node.AttributeLists.Count == 0
            ? At(node, identifier, $"Methods and properties are named in PascalCase: rename {name}.")
            : null;
    }
}
