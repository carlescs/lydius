using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// String literals that are an IPv4 address, other than loopback, unspecified, documentation and netmask addresses.
/// </summary>
[LydiusRule(
    "typescript/hardcoded-ip",
    FindingKind.Sast,
    "Hard-coded IP address",
    Severity.Low,
    "String literals that are an IPv4 address, other than loopback, unspecified, documentation and netmask addresses.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1313",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class HardcodedIpRule() : TypeScriptNodeRule("string")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        TsSyntaxTree.StringValue(node) is { Length: >= 7 and <= 21 } text && System.Net.IPAddress.TryParse(text.Split(':')[0], out var address) && text.Split(':')[0].Split('.') is { Length: 4 } parts && address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
            && parts[0] is not ("0" or "127" or "255") && !text.StartsWith("192.0.2.", StringComparison.Ordinal) && !text.StartsWith("198.51.100.", StringComparison.Ordinal) && !text.StartsWith("203.0.113.", StringComparison.Ordinal) && !text.StartsWith("2.5.", StringComparison.Ordinal) && !Ts.IsInTest(node)
            && !(node.Parent is { Kind: "pair" } pair && pair.Field("key") is { } key && Calls.Name(key) is "version" or "Version")
            ? At(node, "Addresses change, and this one tells how the network is laid out. Read it from configuration.")
            : null;
}
