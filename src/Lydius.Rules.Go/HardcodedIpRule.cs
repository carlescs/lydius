using System.Globalization;
using System.Text.RegularExpressions;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// IP addresses written in the code.
/// </summary>
[LydiusRule(
    "go/hardcoded-ip",
    FindingKind.Sast,
    "Hard-coded IP address",
    Severity.Low,
    "IP addresses written in the code.",
    HelpUri = "https://cwe.mitre.org/data/definitions/547.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed partial class HardcodedIpRule() : GoNodeRule("interpreted_string_literal", "raw_string_literal")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node) =>
        GoSyntaxTree.StringValue(node) is { Length: >= 7 } text && Address().Match(text) is { Success: true } match && IsAddress(match.Groups[1].Value)
            ? At(node, "The address differs between environments, and tells attackers about the network. Read it from configuration.") : null;

    /// <summary>Not loopback, broadcast, link-local, documentation, a version such as 1.2.3.4, or a network (<c>10.0.0.0/8</c>).</summary>
    private static bool IsAddress(string text)
    {
        var parts = text.Split('.').Select(p => int.Parse(p, CultureInfo.InvariantCulture)).ToList();
        return parts.TrueForAll(p => p < 256) && parts[0] is not (0 or 127 or 255 or 2 or 1) && parts[3] != 0 && !Reserved.Any(r => text.StartsWith(r, StringComparison.Ordinal));
    }

    private static readonly string[] Reserved = ["192.0.2.", "198.51.100.", "203.0.113.", "169.254."];

    [GeneratedRegex(@"^(?:[a-z]+://)?(\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3})(?::\d+)?(?:/(?!\d+$).*)?$", RegexOptions.CultureInvariant)]
    private static partial Regex Address();
}
