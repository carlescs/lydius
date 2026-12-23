using System.Globalization;
using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// IP addresses in the code, those of the machine itself, documentation ranges and netmasks aside.
/// </summary>
[LydiusRule(
    "java/hardcoded-ip",
    FindingKind.Sast,
    "Fixed IP address",
    Severity.Low,
    "IP addresses in the code, those of the machine itself, documentation ranges and netmasks aside.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1313",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class HardcodedIpRule() : JavaNodeRule("string_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Text(node) is { Length: >= 7 } text && Regex.Match(text, @"^(?:[a-z]+://)?(\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3})(?:[:/].*)?$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) is { Success: true } match && IsAddress(match.Groups[1].Value) && !J.HasTests(node.Tree) ? At(node, "The address differs between environments, and tells attackers about the network. Read it from configuration.") : null;

    private static bool IsAddress(string text)
    {
        var parts = text.Split('.').Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToList();
        return parts.TrueForAll(p => p < 256) && parts[0] is not (0 or 127 or 255 or 2 or 1) && !text.StartsWith("192.0.2.", StringComparison.Ordinal) && !text.StartsWith("198.51.100.", StringComparison.Ordinal) && !text.StartsWith("203.0.113.", StringComparison.Ordinal) && !text.StartsWith("169.254.", StringComparison.Ordinal);
    }
}
