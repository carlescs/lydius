using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>StartsWith</c>, <c>EndsWith</c>, <c>IndexOf</c>, <c>Compare</c>, <c>ToUpper</c>, <c>ToLower</c>, <c>Parse</c>
/// and <c>ToString(format)</c> calls that leave the culture out, although an overload takes it: the result depends on
/// the machine.
/// </summary>
[LydiusRule(
    "csharp/missing-string-comparison",
    FindingKind.Sast,
    "Culture left to the machine",
    Severity.Low,
    "StartsWith, EndsWith, IndexOf, Compare, ToUpper, ToLower, Parse and ToString(format) calls that leave the culture out, although an overload takes it: the result depends on the machine.",
    HelpUri = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1310",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MissingStringComparisonRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.Method(node, model, ct) is not { } method || method.ContainingNamespace?.ToDisplayString() != "System" || method.Name is not ("StartsWith" or "EndsWith" or "IndexOf" or "LastIndexOf" or "Compare" or "ToUpper" or "ToLower" or "Parse" or "ToString" or "Format"))
        {
            return null;
        }

        if (method.Parameters.Any(p => p.Type.Name is "StringComparison" or "CultureInfo" or "IFormatProvider") || method.ContainingType.SpecialType == SpecialType.System_String && method.Parameters.FirstOrDefault()?.Type.SpecialType == SpecialType.System_Char
            || method.Name is "ToString" && method.Parameters.Length == 0 || method.ContainingType.SpecialType is SpecialType.System_Boolean or SpecialType.System_Char || method.ContainingType.Name is "Guid" or "Enum" or "Version")
        {
            return null;
        }

        return method.ContainingType.GetMembers(method.Name).OfType<IMethodSymbol>().Any(o => o.Parameters.Any(p => p.Type.Name is "StringComparison" or "CultureInfo" or "IFormatProvider"))
            ? At(node, $"{method.Name} uses the culture of the machine. Pass a StringComparison, or CultureInfo.InvariantCulture.")
            : null;
    }
}
