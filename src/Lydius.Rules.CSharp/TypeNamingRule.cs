using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Types whose name does not start with a capital, or has an underscore in it (test classes are left out).
/// </summary>
[LydiusRule(
    "csharp/type-naming",
    FindingKind.Sast,
    "Type not named in PascalCase",
    Severity.Low,
    "Types whose name does not start with a capital, or has an underscore in it (test classes are left out).",
    HelpUri = "https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TypeNamingRule : CSharpNodeRule<BaseTypeDeclarationSyntax>
{
    protected override RuleMatch? Check(BaseTypeDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Identifier.ValueText is { Length: > 0 } name && (char.IsLower(name[0]) || name.Contains('_')) && !node.DescendantNodes().OfType<MethodDeclarationSyntax>().Any(Facts.IsTest)
            ? At(node, node.Identifier, $"Types are named in PascalCase: rename {name}.")
            : null;
}
