using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@SessionAttributes</c> controllers that never call <c>setComplete()</c>: the attributes stay in the session.
/// </summary>
[LydiusRule(
    "java/lost-session-attributes",
    FindingKind.Sast,
    "@SessionAttributes never cleared",
    Severity.Low,
    "@SessionAttributes controllers that never call setComplete(): the attributes stay in the session.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3753",
    Group = "Spring")]
public sealed class LostSessionAttributesRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "SessionAttributes") is { } annotation && !node.Descendants("method_invocation").Any(c => J.Name(c) == "setComplete") ? At(annotation, "The attributes stay in the session for good. Call status.setComplete() when done.") : null;
}
