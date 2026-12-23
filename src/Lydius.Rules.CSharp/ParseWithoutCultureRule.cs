using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>DateTime.Parse</c>, <c>TryParse</c> and their <c>DateOnly</c>, <c>TimeOnly</c>, <c>DateTimeOffset</c> and
/// <c>TimeSpan</c> counterparts without a format provider: 03/04 is March on one server and April on another.
/// </summary>
[LydiusRule(
    "csharp/parse-without-culture",
    FindingKind.Sast,
    "Date parsed with the machine's culture",
    Severity.Low,
    "DateTime.Parse, TryParse and their DateOnly, TimeOnly, DateTimeOffset and TimeSpan counterparts without a format provider: 03/04 is March on one server and April on another.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6580",
    Group = "Reliability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ParseWithoutCultureRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) is "Parse" or "TryParse" or "ParseExact" or "TryParseExact" && Facts.Method(node, model, ct) is { ContainingType.Name: "DateTime" or "DateTimeOffset" or "DateOnly" or "TimeOnly" or "TimeSpan" } method
            && (method.Parameters.FirstOrDefault(p => p.Type.Name == "IFormatProvider") is not { } provider || node.ArgumentList.Arguments.Count <= provider.Ordinal)
            ? At(node, "The machine's culture decides how this is read. Pass CultureInfo.InvariantCulture.")
            : null;
}
