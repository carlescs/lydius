using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Iterator methods that check their arguments: with <c>yield</c>, nothing runs until the caller iterates, so the
/// exception comes from somewhere else.
/// </summary>
[LydiusRule(
    "csharp/late-iterator-check",
    FindingKind.Sast,
    "Argument check that runs late",
    Severity.Low,
    "Iterator methods that check their arguments: with yield, nothing runs until the caller iterates, so the exception comes from somewhere else.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4456",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LateIteratorCheckRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Body is { } body && Facts.OwnNodes(body).Any(n => n is YieldStatementSyntax) && !node.Has(SyntaxKind.AsyncKeyword) && !Facts.IsPrivate(node)
            && body.Statements.Select(ArgumentChecks.In).FirstOrDefault(c => c is not null) is { } check
            ? At(check, "This runs when the caller iterates, not when it calls. Check the arguments here, and move the yield part to a local function.")
            : null;
}
