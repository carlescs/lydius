using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// String and character literals that hold a tab, a non-breaking space, a zero-width or another invisible character
/// as written, not as an escape sequence.
/// </summary>
[LydiusRule(
    "csharp/control-character-in-literal",
    FindingKind.Sast,
    "Invisible character in a string",
    Severity.Low,
    "String and character literals that hold a tab, a non-breaking space, a zero-width or another invisible character as written, not as an escape sequence.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2479",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ControlCharacterInLiteralRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Kind() is SyntaxKind.StringLiteralExpression or SyntaxKind.CharacterLiteralExpression && node.Token.Kind() is SyntaxKind.StringLiteralToken or SyntaxKind.CharacterLiteralToken
            && !node.Token.Text.StartsWith('@') && node.Token.Text.FirstOrDefault(IsInvisible) is var found && found != default
            ? At(node, $"This holds the invisible character U+{(int)found:X4}. Write it as \\u{(int)found:x4}, so readers see it.")
            : null;

    private static bool IsInvisible(char c) =>
        char.IsControl(c) || c is '\u00a0' or '\u200b' or '\u200c' or '\u200d' or '\u2028' or '\u2029' or '\u2060' or '\ufeff' or '\u00ad';
}
