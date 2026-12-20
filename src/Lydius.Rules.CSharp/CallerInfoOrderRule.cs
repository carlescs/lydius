using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Caller information parameters (<c>[CallerMemberName]</c>, <c>[CallerFilePath]</c>, <c>[CallerLineNumber]</c>,
/// <c>[CallerArgumentExpression]</c>) followed by an optional parameter that is not one (CWE-628): to pass that later
/// argument by position, callers must pass the caller information too, and then it is no longer filled in.
/// </summary>
[LydiusRule(
    "csharp/caller-info-order",
    FindingKind.Sast,
    "Caller information parameter not last",
    Severity.Low,
    "[CallerMemberName] and similar parameters followed by ordinary optional parameters.",
    HelpUri = "https://cwe.mitre.org/data/definitions/628.html",
    Group = "Reliability")]
public sealed class CallerInfoOrderRule : ICSharpRule
{
    private static readonly HashSet<string> CallerAttributes =
    [
        "CallerMemberName", "CallerMemberNameAttribute", "CallerFilePath", "CallerFilePathAttribute", "CallerLineNumber",
        "CallerLineNumberAttribute", "CallerArgumentExpression", "CallerArgumentExpressionAttribute",
    ];

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var list in root.DescendantNodes().OfType<ParameterListSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var parameters = list.Parameters;
            for (var i = 0; i < parameters.Count; i++)
            {
                if (!IsCallerInfo(parameters[i]))
                {
                    continue;
                }

                var later = parameters.Skip(i + 1).FirstOrDefault(p => !IsCallerInfo(p) && p.Default is not null);
                if (later is not null)
                {
                    yield return new RuleMatch(
                        parameters[i],
                        $"'{parameters[i].Identifier.ValueText}' takes caller information but comes before optional parameter '{later.Identifier.ValueText}', so callers who pass that argument by position overwrite the caller information (CWE-628). Move caller information parameters to the end.");
                }
            }
        }
    }

    private static bool IsCallerInfo(ParameterSyntax parameter) =>
        parameter.AttributeLists.SelectMany(l => l.Attributes).Any(a => Expressions.NameOf(a.Name) is { } name && CallerAttributes.Contains(name));
}
