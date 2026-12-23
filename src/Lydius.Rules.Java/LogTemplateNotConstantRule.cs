using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Logger calls with <c>+</c> or <c>String.format</c> in the message.
/// </summary>
[LydiusRule(
    "java/log-template-not-constant",
    FindingKind.Sast,
    "Log message built before it is needed",
    Severity.Low,
    "Logger calls with + or String.format in the message.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2629",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LogTemplateNotConstantRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "trace" or "debug" or "info" && J.Receiver(node)?.Text.ToUpperInvariant() is "LOG" or "LOGGER" && J.Arg(node, 0) is { } message && (message.Kind == "binary_expression" && !Strings.IsConstant(message) || J.IsStaticCall(message, "java.lang.String", "format")) ? At(message, "This is built even when the level is off. Use {} and arguments.") : null;
}
