using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Logger fields with other modifiers.
/// </summary>
[LydiusRule(
    "java/logger-declaration",
    FindingKind.Sast,
    "Logger that is not private static final",
    Severity.Low,
    "Logger fields with other modifiers.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1312",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LoggerDeclarationRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        IsLogger(node) && !(J.Has(node, "private") && J.Has(node, "static") && J.Has(node, "final")) ? At(node, "One logger per class is enough. Make it private static final.") : null;

    private static bool IsLogger(JavaNode node) => node.Tree.IsAnyType(node.Field("type"), "org.slf4j.Logger", "java.util.logging.Logger", "org.apache.logging.log4j.Logger", "org.apache.commons.logging.Log", "org.apache.log4j.Logger");
}
