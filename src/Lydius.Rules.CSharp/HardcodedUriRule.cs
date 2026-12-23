using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// String literals that hold an absolute file path or an <c>http(s)</c> URL with a host other than localhost,
/// assigned to a variable or field named like an address.
/// </summary>
[LydiusRule(
    "csharp/hardcoded-uri",
    FindingKind.Sast,
    "Hard-coded absolute path or URL",
    Severity.Info,
    "String literals that hold an absolute file path or an http(s) URL with a host other than localhost, assigned to a variable or field named like an address.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1075",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class HardcodedUriRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.StringLiteralExpression) && node.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax variable } && Names.Any(n => variable.Identifier.ValueText.EndsWith(n, StringComparison.OrdinalIgnoreCase))
            && (node.Token.ValueText.StartsWith("http://", StringComparison.Ordinal) || node.Token.ValueText.StartsWith("https://", StringComparison.Ordinal) || node.Token.ValueText is [>= 'A' and <= 'Z', ':', '\\', ..] or ['\\', '\\', ..])
            && !node.Token.ValueText.Contains("://localhost", StringComparison.Ordinal)
            ? At(node, "This address differs between environments. Read it from configuration.")
            : null;

    private static readonly string[] Names = ["url", "uri", "path", "file", "folder", "directory", "host", "endpoint", "address"];
}
