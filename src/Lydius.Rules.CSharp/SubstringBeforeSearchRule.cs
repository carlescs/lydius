using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>s.Substring(n).IndexOf(…)</c>: the overload with a start index searches without copying.
/// </summary>
[LydiusRule(
    "csharp/substring-before-search",
    FindingKind.Sast,
    "Substring only to search in it",
    Severity.Info,
    "s.Substring(n).IndexOf(…): the overload with a start index searches without copying.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4635",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class SubstringBeforeSearchRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) is "IndexOf" or "IndexOfAny" or "LastIndexOf" && Facts.Previous(node) is { ArgumentList.Arguments.Count: 1 } previous && Facts.CalledName(previous) == "Substring"
            && Facts.Method(previous, model, ct)?.ContainingType.SpecialType == SpecialType.System_String
            ? At(node, "This copies the string to search in it. Pass the start index to the search.")
            : null;
}
