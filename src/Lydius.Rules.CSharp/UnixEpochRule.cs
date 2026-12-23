using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>new DateTime(1970, 1, 1…)</c> instead of <c>DateTime.UnixEpoch</c>.
/// </summary>
[LydiusRule(
    "csharp/unix-epoch",
    FindingKind.Sast,
    "Unix epoch written by hand",
    Severity.Info,
    "new DateTime(1970, 1, 1…) instead of DateTime.UnixEpoch.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6588",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UnixEpochRule : CSharpNodeRule<BaseObjectCreationExpressionSyntax>
{
    protected override RuleMatch? Check(BaseObjectCreationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.ArgumentList?.Arguments is { Count: >= 3 } arguments && arguments[0].Expression.ToString() == "1970" && arguments[1].Expression.ToString() == "1" && arguments[2].Expression.ToString() == "1"
            && Facts.TypeOf(node, model, ct)?.Name is "DateTime" or "DateTimeOffset"
            ? At(node, "Use the UnixEpoch field.")
            : null;
}
