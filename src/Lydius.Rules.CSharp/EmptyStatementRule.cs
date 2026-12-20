using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Empty statements (<c>;</c>) do nothing and are often the result of a stray semicolon after an <c>if</c>,
/// <c>for</c> or <c>while</c> header, where the following block then runs unconditionally.
/// </summary>
[LydiusRule(
    "csharp/empty-statement",
    FindingKind.Sast,
    "Empty statement",
    Severity.Low,
    "Empty statements (;) that do nothing, often left by a stray semicolon.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1116",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class EmptyStatementRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var empty in root.DescendantNodes().OfType<EmptyStatementSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            yield return new RuleMatch(
                empty,
                "Remove this empty statement; a stray semicolon after a control-flow header can make the following block run unconditionally.");
        }
    }
}
