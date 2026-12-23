using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Attribute classes that do not say where they may be used.
/// </summary>
[LydiusRule(
    "csharp/attribute-without-usage",
    FindingKind.Sast,
    "Attribute without AttributeUsage",
    Severity.Low,
    "Attribute classes that do not say where they may be used.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3993",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class AttributeWithoutUsageRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        !node.Has(SyntaxKind.AbstractKeyword) && !Facts.HasAttribute(node.AttributeLists, "AttributeUsage") && !Facts.IsPartial(node) && model.GetDeclaredSymbol(node, ct)?.BaseType is { } parent && Facts.Is(parent, "System.Attribute")
            ? At(node, node.Identifier, $"Say what {node.Identifier.ValueText} may be put on, with [AttributeUsage].")
            : null;
}
