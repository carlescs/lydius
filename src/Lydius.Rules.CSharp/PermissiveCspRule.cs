using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Content-Security-Policy</c> headers whose scripts may come from anywhere: <c>'unsafe-inline'</c>,
/// <c>'unsafe-eval'</c> or <c>*</c> in <c>script-src</c> or <c>default-src</c>.
/// </summary>
[LydiusRule(
    "csharp/permissive-csp",
    FindingKind.Sast,
    "Permissive Content Security Policy",
    Severity.Medium,
    "Content-Security-Policy headers whose scripts may come from anywhere: 'unsafe-inline', 'unsafe-eval' or * in script-src or default-src.",
    HelpUri = "https://cwe.mitre.org/data/definitions/693.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class PermissiveCspRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!node.IsKind(SyntaxKind.StringLiteralExpression) || Facts.IsInTest(node))
        {
            return null;
        }

        foreach (var directive in node.Token.ValueText.Split(';'))
        {
            var parts = directive.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts is ["script-src" or "default-src", ..] && !parts.Any(p => p.StartsWith("'nonce-", StringComparison.Ordinal) || p.StartsWith("'sha", StringComparison.Ordinal))
                && parts.Skip(1).FirstOrDefault(p => p is "'unsafe-inline'" or "'unsafe-eval'" or "*" or "http:" or "https:") is { } source)
            {
                return At(node, $"{parts[0]} allows {source}, so an injected script can run. List the hosts you trust and use nonces or hashes for inline scripts.");
            }
        }

        return null;
    }
}
