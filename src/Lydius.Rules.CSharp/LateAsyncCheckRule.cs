using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public <c>async</c> methods that check their arguments: the exception is stored in the task and only seen when
/// someone awaits it.
/// </summary>
[LydiusRule(
    "csharp/late-async-check",
    FindingKind.Sast,
    "Argument check in an async method",
    Severity.Info,
    "Public async methods that check their arguments: the exception is stored in the task and only seen when someone awaits it.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4457",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LateAsyncCheckRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Body is { } body && node.Has(SyntaxKind.AsyncKeyword) && node.Has(SyntaxKind.PublicKeyword) && !Facts.IsTest(node) && body.Statements.Select(ArgumentChecks.In).FirstOrDefault(c => c is not null) is { } check
            ? At(check, "The caller only sees this when it awaits the task. Check here without async, and await in a local function.")
            : null;
}
