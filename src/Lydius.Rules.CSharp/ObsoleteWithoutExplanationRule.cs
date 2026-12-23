using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[Obsolete]</c> without a message: callers get a warning that does not say what to use instead.
/// </summary>
[LydiusRule(
    "csharp/obsolete-without-explanation",
    FindingKind.Sast,
    "Obsolete without an explanation",
    Severity.Low,
    "[Obsolete] without a message: callers get a warning that does not say what to use instead.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1123",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ObsoleteWithoutExplanationRule : CSharpNodeRule<AttributeSyntax>
{
    protected override RuleMatch? Check(AttributeSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.AttributeName(node) == "Obsolete" && node.ArgumentList is null or { Arguments.Count: 0 }
            ? At(node, "Say what to use instead: [Obsolete(\"Use … instead.\")].")
            : null;
}
