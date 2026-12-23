using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>throw</c> in a <c>finally</c> block: it replaces the exception that was on its way.
/// </summary>
[LydiusRule(
    "csharp/throw-in-finally",
    FindingKind.Sast,
    "Exception thrown in finally",
    Severity.Medium,
    "throw in a finally block: it replaces the exception that was on its way.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1163",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ThrowInFinallyRule : CSharpNodeRule<ThrowStatementSyntax>
{
    protected override RuleMatch? Check(ThrowStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Ancestors().TakeWhile(a => a is not (MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or TryStatementSyntax)).Any(a => a is FinallyClauseSyntax)
            ? At(node, "This replaces any exception already on its way, so its cause is lost. Do not throw from finally.")
            : null;
}
