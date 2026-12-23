using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Fixed paths in folders everyone can write to (<c>/tmp</c>, <c>/var/tmp</c>, <c>/dev/shm</c>,
/// <c>C:\Windows\Temp</c>): other users can read, replace or link the file first.
/// </summary>
[LydiusRule(
    "csharp/public-writable-directory",
    FindingKind.Sast,
    "File in a world-writable folder",
    Severity.Low,
    "Fixed paths in folders everyone can write to (/tmp, /var/tmp, /dev/shm, C:\\Windows\\Temp): other users can read, replace or link the file first.",
    HelpUri = "https://cwe.mitre.org/data/definitions/379.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class PublicWritableDirectoryRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.StringLiteralExpression) && !Facts.IsInTest(node) && Folders.Any(f => node.Token.ValueText.StartsWith(f, StringComparison.OrdinalIgnoreCase))
            ? At(node, "Everyone on the machine can write to this folder. Use a folder only this user can access, or create an unpredictable file with owner-only permissions.")
            : null;

    // lydius:allow csharp/public-writable-directory: the folders this rule looks for; nothing is written there.
    private static readonly string[] Folders = ["/tmp/", "/var/tmp/", "/dev/shm/", @"C:\Windows\Temp\", @"C:\Temp\", @"C:\Tmp\"];
}
