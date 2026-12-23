using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods named <c>tostring</c>, <c>hashcode</c> or <c>equal</c>, which override nothing.
/// </summary>
[LydiusRule(
    "java/misspelled-object-method",
    FindingKind.Sast,
    "Misspelled Object method",
    Severity.Medium,
    "Methods named tostring, hashcode or equal, which override nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1221",
    Group = "Reliability")]
public sealed class MisspelledObjectMethodRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && (name.Text is "tostring" or "hashcode" && J.Parameters(node).Count == 0 || name.Text == "equal" && J.Parameters(node) is [{ } only] && J.Simple(only.Field("type")) == "Object") ? At(name, "This overrides nothing. Check the capital letters.") : null;
}
