using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Event listeners take one event at most.
/// </summary>
[LydiusRule(
    "java/event-listener-parameters",
    FindingKind.Sast,
    "@EventListener with several parameters",
    Severity.High,
    "Event listeners take one event at most.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-7185",
    Group = "Spring")]
public sealed class EventListenerParametersRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "EventListener") is not null && J.Parameters(node).Count > 1 ? At(node.Field("name")!, "Spring passes one event. Remove the other parameters.") : null;
}
