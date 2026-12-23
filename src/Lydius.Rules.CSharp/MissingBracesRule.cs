using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>if</c>, <c>else</c>, <c>for</c>, <c>foreach</c>, <c>while</c> and <c>using</c> whose body is a statement
/// without braces.
/// </summary>
[LydiusRule(
    "csharp/missing-braces",
    FindingKind.Sast,
    "Branch or loop without braces",
    Severity.Low,
    "if, else, for, foreach, while and using whose body is a statement without braces.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-121",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MissingBracesRule : CSharpNodeRule<StatementSyntax>
{
    protected override RuleMatch? Check(StatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent switch
        {
            IfStatementSyntax or ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax => node is not BlockSyntax,
            ElseClauseSyntax => node is not (BlockSyntax or IfStatementSyntax),
            _ => false,
        } ? At(node, "Put this in braces, so a second statement added later belongs to it too.") : null;
}
