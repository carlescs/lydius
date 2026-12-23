using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Where(…).Any()</c>, <c>Where(…).First()</c> and the like, whose condition the last method takes itself.
/// </summary>
[LydiusRule(
    "csharp/roundabout-linq",
    FindingKind.Sast,
    "LINQ with a needless step",
    Severity.Low,
    "Where(…).Any(), Where(…).First() and the like, whose condition the last method takes itself.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2971",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class RoundaboutLinqRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.Previous(node) is not { } previous || !Facts.IsMethodOf(Facts.Method(node, model, ct), "System.Linq.Enumerable") || !Facts.IsMethodOf(Facts.Method(previous, model, ct), "System.Linq.Enumerable"))
        {
            return null;
        }

        var (name, before) = (Facts.CalledName(node), Facts.CalledName(previous));
        return before == "Where" && node.ArgumentList.Arguments.Count == 0 && name is "Any" or "First" or "FirstOrDefault" or "Last" or "LastOrDefault" or "Single" or "SingleOrDefault" or "Count" or "LongCount"
                && previous.ArgumentList.Arguments[0].Expression is not (ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 2 })
            ? At(((MemberAccessExpressionSyntax)node.Expression).Name, $"{name} takes the condition itself: {name}(x => …).")
            : null;
    }
}
