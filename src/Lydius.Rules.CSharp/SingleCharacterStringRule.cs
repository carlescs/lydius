using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>s.StartsWith("a")</c>: the overload that takes a <c>char</c> is faster and does not depend on the culture.
/// </summary>
[LydiusRule(
    "csharp/single-character-string",
    FindingKind.Sast,
    "StartsWith or EndsWith with a one-character string",
    Severity.Info,
    "s.StartsWith(\"a\"): the overload that takes a char is faster and does not depend on the culture.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1866",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class SingleCharacterStringRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) is "StartsWith" or "EndsWith" && node.ArgumentList.Arguments is [{ Expression: LiteralExpressionSyntax { Token.ValueText.Length: 1, RawKind: (int)SyntaxKind.StringLiteralExpression } text }]
            && Facts.Method(node, model, ct)?.ContainingType.SpecialType == SpecialType.System_String
            ? At(text, "Pass a char, which compares one character without the culture's rules.")
            : null;
}
