using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Blocks of code in braces inside another block that belong to no statement: usually what is left of a condition, or
/// a method to extract.
/// </summary>
[LydiusRule(
    "csharp/nested-block",
    FindingKind.Sast,
    "Block without a reason",
    Severity.Low,
    "Blocks of code in braces inside another block that belong to no statement: usually what is left of a condition, or a method to extract.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1199",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NestedBlockRule : CSharpNodeRule<BlockSyntax>
{
    protected override RuleMatch? Check(BlockSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is BlockSyntax ? At(node, node.OpenBraceToken, "This block belongs to no statement. Move it to a method, or remove the braces.") : null;
}
