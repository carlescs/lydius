using System.Text.RegularExpressions;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>date.ToString("dd/MM/yyyy")</c>: the order of day and month depends on the reader. ISO formats are left out.
/// </summary>
[LydiusRule(
    "csharp/hardcoded-date-format",
    FindingKind.Sast,
    "Date shown in a fixed format",
    Severity.Info,
    "date.ToString(\"dd/MM/yyyy\"): the order of day and month depends on the reader. ISO formats are left out.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6585",
    Group = "Dates",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed partial class HardcodedDateFormatRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) == "ToString" && node.ArgumentList.Arguments is [{ Expression: LiteralExpressionSyntax { Token.ValueText: var format } }, ..] && Fixed().IsMatch(format) ? At(node, "Use a standard format such as \"d\", which follows the reader's culture.") : null;

    [GeneratedRegex(@"^(?:d{1,2}|M{1,4})[/.\- ](?:d{1,2}|M{1,4})[/.\- ]y{2,4}", RegexOptions.CultureInvariant)]
    private static partial Regex Fixed();
}
