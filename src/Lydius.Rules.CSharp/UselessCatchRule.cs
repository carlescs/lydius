using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// A <c>catch</c> clause that only executes <c>throw;</c> without logging, wrapping, or cleaning up does
/// nothing and should be removed.
/// </summary>
[LydiusRule(
    "csharp/useless-catch",
    FindingKind.Sast,
    "Useless catch clause",
    Severity.Low,
    "catch clauses that only rethrow the caught exception with throw;.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2737",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessCatchRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var clause in root.DescendantNodes().OfType<CatchClauseSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (clause.Filter is not null)
            {
                continue;
            }

            if (clause.Block.Statements is [ThrowStatementSyntax { Expression: null }])
            {
                yield return new RuleMatch(
                    clause,
                    "Add handling to this catch clause or remove it; rethrowing immediately with 'throw;' has no effect.");
            }
        }
    }
}
