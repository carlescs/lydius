using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>if … else if</c> chains that end without an <c>else</c>: nothing says what happens when no condition holds.
/// </summary>
[LydiusRule(
    "csharp/else-if-without-else",
    FindingKind.Sast,
    "else if chain without else",
    Severity.Info,
    "if … else if chains that end without an else: nothing says what happens when no condition holds.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-126",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ElseIfWithoutElseRule : CSharpNodeRule<IfStatementSyntax>
{
    protected override RuleMatch? Check(IfStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node is { Else: null, Parent: ElseClauseSyntax } ? At(node, node.IfKeyword, "Add an else for when no condition holds, if only to say nothing is to be done.") : null;
}
