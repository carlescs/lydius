using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>FormattableString.Invariant($"…")</c>, where <c>string.Create(CultureInfo.InvariantCulture, $"…")</c> makes no
/// array.
/// </summary>
[LydiusRule(
    "csharp/formattable-string",
    FindingKind.Sast,
    "FormattableString for a fixed culture",
    Severity.Info,
    "FormattableString.Invariant($\"…\"), where string.Create(CultureInfo.InvariantCulture, $\"…\") makes no array.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6618",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class FormattableStringRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression.ToString() is "FormattableString.Invariant" or "FormattableString.CurrentCulture" ? At(node, "Use string.Create with a culture, which makes no array.") : null;
}
