using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>throw ex;</c> in the <c>catch</c> that caught it: the stack trace starts again here. <c>throw;</c> keeps it.
/// </summary>
[LydiusRule(
    "csharp/rethrow-loses-stack",
    FindingKind.Sast,
    "Rethrow that loses the stack trace",
    Severity.Medium,
    "throw ex; in the catch that caught it: the stack trace starts again here. throw; keeps it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3445",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class RethrowLosesStackRule : CSharpNodeRule<ThrowStatementSyntax>
{
    protected override RuleMatch? Check(ThrowStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression is IdentifierNameSyntax thrown && node.Ancestors().OfType<CatchClauseSyntax>().FirstOrDefault() is { Declaration.Identifier.ValueText: { } caught } clause && caught == thrown.Identifier.ValueText
            && !clause.Block.DescendantNodes().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.ValueText == caught && Facts.IsWritten(i))
            ? At(node, "This drops the stack trace of the original error. Write throw; alone.")
            : null;
}
