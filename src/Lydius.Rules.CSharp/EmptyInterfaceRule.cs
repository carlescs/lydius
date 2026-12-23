using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Interfaces without members that extend at most one other: an attribute marks a type better.
/// </summary>
[LydiusRule(
    "csharp/empty-interface",
    FindingKind.Sast,
    "Empty interface",
    Severity.Low,
    "Interfaces without members that extend at most one other: an attribute marks a type better.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4023",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EmptyInterfaceRule : CSharpNodeRule<InterfaceDeclarationSyntax>
{
    protected override RuleMatch? Check(InterfaceDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Members.Count == 0 && (node.BaseList?.Types.Count ?? 0) < 2 && !Facts.IsPartial(node) ? At(node, node.Identifier, $"{node.Identifier.ValueText} asks nothing of the types that implement it. Add members, or use an attribute.") : null;
}
