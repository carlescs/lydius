using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>toLowerCase()</c> and <c>toUpperCase()</c> without a <c>Locale</c>: in Turkish, <c>I</c> becomes <c>ı</c>.
/// </summary>
[LydiusRule(
    "java/locale-dependent-case",
    FindingKind.Sast,
    "Case changed with the locale of the machine",
    Severity.Low,
    "toLowerCase() and toUpperCase() without a Locale: in Turkish, I becomes ı.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1449",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LocaleDependentCaseRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "toLowerCase" or "toUpperCase" && J.Args(node).Count == 0 && J.Receiver(node) is { } receiver && (J.TypeOf(receiver) is null || J.IsString(receiver)) && J.Receiver(node)?.Text != "Character" ? At(node, "The result depends on the machine. Pass Locale.ROOT.") : null;
}
