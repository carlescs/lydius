using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>string.Format("text")</c> and <c>$"text"</c> without a placeholder.
/// </summary>
[LydiusRule(
    "csharp/format-without-arguments",
    FindingKind.Sast,
    "Format without anything to fill in",
    Severity.Info,
    "string.Format(\"text\") and $\"text\" without a placeholder.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3457",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class FormatWithoutArgumentsRule : CSharpNodeRule<SyntaxNode>
{
    protected override RuleMatch? Check(SyntaxNode node, SemanticModel model, CancellationToken ct) =>
        node switch
        {
            InvocationExpressionSyntax { ArgumentList.Arguments: [{ Expression: LiteralExpressionSyntax }] } call when call.Expression.ToString() is "string.Format" or "String.Format" => At(node, "There is nothing to fill in. Use the text itself."),
            InterpolatedStringExpressionSyntax text when !text.Contents.Any(c => c is InterpolationSyntax) && text.Parent is not (BinaryExpressionSyntax or ParenthesizedExpressionSyntax) && !text.Contents.ToString().Contains("{{", StringComparison.Ordinal) && !(text.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax outer } && Facts.CalledName(outer)?.Contains("Sql", StringComparison.Ordinal) == true) && model.GetTypeInfo(text, ct).ConvertedType?.Name is not ("FormattableString" or "IFormattable") => At(node, "There is nothing to fill in. Leave out the $."),
            _ => null,
        };
}
