using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// An <c>else if</c> whose condition repeats an earlier condition of the same chain: its branch never runs, because
/// the earlier branch already took every case (CWE-561). Conditions with side effects are left alone. Switch sections
/// with the same label are a compiler error and need no rule.
/// </summary>
[LydiusRule(
    "csharp/duplicate-condition",
    FindingKind.Sast,
    "Duplicate condition",
    Severity.Medium,
    "else if conditions that repeat an earlier condition of the same chain, so their branch never runs.",
    HelpUri = "https://cwe.mitre.org/data/definitions/561.html",
    Group = "Reliability")]
public sealed class DuplicateConditionRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var first in root.DescendantNodes().OfType<IfStatementSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (first.Parent is ElseClauseSyntax)
            {
                continue; // reported from the head of the chain
            }

            var seen = new List<ExpressionSyntax>();
            for (var current = first; current is not null; current = current.Else?.Statement as IfStatementSyntax)
            {
                var condition = current.Condition;
                if (Expressions.IsSideEffectFree(condition) && seen.Find(c => Expressions.AreSame(c, condition)) is { } earlier)
                {
                    var line = earlier.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
                    yield return new RuleMatch(
                        condition,
                        $"This condition repeats the one on line {line} of the same if/else chain, so its branch can never run (CWE-561). Check which condition was meant.");
                }

                seen.Add(condition);
            }
        }
    }
}
