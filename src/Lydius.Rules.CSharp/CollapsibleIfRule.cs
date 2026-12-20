using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Nested <c>if</c> statements without <c>else</c> clauses can be merged into a single <c>if</c> using
/// <c>&amp;&amp;</c>, reducing nesting and making the combined condition easier to read.
/// </summary>
[LydiusRule(
    "csharp/collapsible-if",
    FindingKind.Sast,
    "Collapsible if statement",
    Severity.Low,
    "Nested if statements without else clauses that can be merged with &&.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1066",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class CollapsibleIfRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var outer in root.DescendantNodes().OfType<IfStatementSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (outer.Else is not null)
            {
                continue;
            }

            if (SingleInnerIf(outer.Statement) is { Else: null } inner)
            {
                yield return new RuleMatch(
                    inner,
                    "Merge this nested if statement with the enclosing if using &&.");
            }
        }
    }

    private static IfStatementSyntax? SingleInnerIf(StatementSyntax statement) => statement switch
    {
        IfStatementSyntax inner => inner,
        BlockSyntax { Statements: [IfStatementSyntax inner] } => inner,
        _ => null,
    };
}
