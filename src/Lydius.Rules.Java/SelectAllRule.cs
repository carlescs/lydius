using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Constant SQL that asks for all columns.
/// </summary>
[LydiusRule(
    "java/select-all",
    FindingKind.Sast,
    "SELECT *",
    Severity.Info,
    "Constant SQL that asks for all columns.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6905",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class SelectAllRule() : JavaNodeRule("string_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Text(node) is { } text && Regex.IsMatch(text, @"^\s*select\s+\*\s+from\s", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) ? At(node, "Ask for the columns you use: it is less work, and new columns change nothing.") : null;
}
