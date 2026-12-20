using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Loops whose body always leaves the loop at the end of the first pass, with an unconditional <c>break</c>,
/// <c>return</c> or <c>throw</c> as its last statement and no <c>continue</c> (CWE-670): the loop runs at most once,
/// so it is an <c>if</c> in disguise, or the jump was meant to sit inside a condition.
/// </summary>
[LydiusRule(
    "csharp/single-iteration-loop",
    FindingKind.Sast,
    "Loop runs at most once",
    Severity.Medium,
    "Loops whose body always ends with break, return or throw, so they never repeat.",
    HelpUri = "https://cwe.mitre.org/data/definitions/670.html",
    Group = "Reliability")]
public sealed class SingleIterationLoopRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var loop in root.DescendantNodes().OfType<StatementSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var body = loop switch
            {
                ForStatementSyntax f => f.Statement,
                ForEachStatementSyntax f => f.Statement,
                ForEachVariableStatementSyntax f => f.Statement,
                WhileStatementSyntax w => w.Statement,
                DoStatementSyntax d => d.Statement,
                _ => null,
            };
            if (body is null)
            {
                continue;
            }

            var last = body is BlockSyntax block ? block.Statements.LastOrDefault() : body;
            if (last is BreakStatementSyntax or ReturnStatementSyntax or ThrowStatementSyntax && !HasContinue(body))
            {
                var keyword = loop.ChildTokens().First();
                yield return new RuleMatch(
                    last,
                    $"This '{keyword.ValueText}' loop always ends with '{last.ChildTokens().First().ValueText}' on its first pass, so it never repeats (CWE-670). Use an 'if' (or First/FirstOrDefault), or move the jump inside the condition that was meant.");
            }
        }
    }

    /// <summary>A <c>continue</c> for this loop (not for a loop nested in it).</summary>
    private static bool HasContinue(StatementSyntax body) =>
        body.DescendantNodes(n => n is not (ForStatementSyntax or ForEachStatementSyntax or ForEachVariableStatementSyntax
                or WhileStatementSyntax or DoStatementSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .OfType<ContinueStatementSyntax>()
            .Any();
}
