using System.Globalization;
using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// IP addresses written in the code: they cannot differ between environments and reveal the network. Loopback,
/// documentation, broadcast addresses and version numbers are left out.
/// </summary>
[LydiusRule(
    "csharp/hardcoded-ip",
    FindingKind.Sast,
    "Hard-coded IP address",
    Severity.Low,
    "IP addresses written in the code: they cannot differ between environments and reveal the network. Loopback, documentation, broadcast addresses and version numbers are left out.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1051.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class HardcodedIpRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.StringLiteralExpression) && !Facts.IsInTest(node) && IsAddress(node.Token.ValueText)
            && !node.Ancestors().OfType<VariableDeclaratorSyntax>().Any(v => v.Identifier.ValueText.Contains("version", StringComparison.OrdinalIgnoreCase))
            ? At(node, $"The address {node.Token.ValueText} is fixed in the code. Read it from configuration.")
            : null;

    private static bool IsAddress(string text)
    {
        var parts = text.Split('.');
        return parts.Length == 4 && parts.All(p => p.Length is > 0 and < 4 && p.All(char.IsAsciiDigit) && int.Parse(p, CultureInfo.InvariantCulture) < 256)
            && parts[0] is not ("0" or "127" or "255" or "1" or "2") && text is not ("8.8.8.8" or "8.8.4.4" or "169.254.169.254")
            && !text.StartsWith("192.0.2.", StringComparison.Ordinal) && !text.StartsWith("198.51.100.", StringComparison.Ordinal) && !text.StartsWith("203.0.113.", StringComparison.Ordinal);
    }
}
