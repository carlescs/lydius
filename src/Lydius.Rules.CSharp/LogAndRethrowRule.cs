using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>catch</c> blocks that both log an exception and throw it again: every level logs the same error.
/// </summary>
[LydiusRule(
    "csharp/log-and-rethrow",
    FindingKind.Sast,
    "Exception logged and rethrown",
    Severity.Low,
    "catch blocks that both log an exception and throw it again: every level logs the same error.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2139",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LogAndRethrowRule : CSharpNodeRule<CatchClauseSyntax>
{
    protected override RuleMatch? Check(CatchClauseSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Block.Statements.Any(s => s is ThrowStatementSyntax { Expression: null }) && node.Block.DescendantNodes().OfType<InvocationExpressionSyntax>().FirstOrDefault(i => LogTemplates.IsLogger(i, model, ct)) is { } log
            ? At(log, "The exception goes on to a caller, who logs it again. Either handle it here or let it go, not both.")
            : null;
}
