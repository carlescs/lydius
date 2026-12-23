using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring refuses to start: scheduled methods take no arguments.
/// </summary>
[LydiusRule(
    "java/scheduled-with-parameters",
    FindingKind.Sast,
    "@Scheduled on a method with parameters",
    Severity.High,
    "Spring refuses to start: scheduled methods take no arguments.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7184",
    Group = "Spring")]
public sealed class ScheduledWithParametersRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Scheduled") is not null && J.Parameters(node).Count > 0 ? At(node.Field("name")!, "Spring calls this without arguments, and refuses to start. Remove the parameters.") : null;
}
