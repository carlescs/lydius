using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>http://…</c>, <c>C:\…</c> and <c>/home/…</c> in a text: it differs between computers and environments.
/// </summary>
[LydiusRule(
    "java/hardcoded-uri",
    FindingKind.Sast,
    "Address or path in the code",
    Severity.Info,
    "http://…, C:\\… and /home/… in a text: it differs between computers and environments.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1075",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class HardcodedUriRule() : JavaNodeRule("string_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Text(node) is { Length: > 8 } text && (text.StartsWith("http://", StringComparison.Ordinal) || text.StartsWith("https://", StringComparison.Ordinal) || text.StartsWith("ftp://", StringComparison.Ordinal) || text.StartsWith("/home/", StringComparison.Ordinal) || text.StartsWith("/usr/", StringComparison.Ordinal) || text.StartsWith("/var/", StringComparison.Ordinal) || text is [_, ':', '\\', ..]) && !text.Contains("schema", StringComparison.OrdinalIgnoreCase) && !text.Contains("www.w3.org", StringComparison.Ordinal) && !J.IsInTest(node) && !node.Ancestors().Any(a => a.Kind is "annotation") ? At(node, "It differs between computers and environments. Read it from the configuration.") : null;
}
