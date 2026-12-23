using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>typeof(T).IsAssignableFrom(x.GetType())</c>, <c>typeof(T).IsInstanceOfType(x)</c> and <c>GetType()</c> called
/// on a <c>Type</c>.
/// </summary>
[LydiusRule(
    "csharp/roundabout-type-check",
    FindingKind.Sast,
    "Roundabout type check",
    Severity.Low,
    "typeof(T).IsAssignableFrom(x.GetType()), typeof(T).IsInstanceOfType(x) and GetType() called on a Type.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2219",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RoundaboutTypeCheckRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) switch
        {
            "IsInstanceOfType" when Facts.Receiver(node) is TypeOfExpressionSyntax type => At(node, $"Write this as: is {type.Type}."),
            "IsAssignableFrom" when Facts.Receiver(node) is TypeOfExpressionSyntax type && node.ArgumentList.Arguments is [{ Expression: InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0 } inner }] && Facts.CalledName(inner) == "GetType"
                => At(node, $"Write this as: is {type.Type}."),
            "GetType" when node.ArgumentList.Arguments.Count == 0 && Facts.Receiver(node) is { } receiver && Facts.Is(Facts.TypeOf(receiver, model, ct), "System.Type")
                => At(node, "This gives the type of a Type object, which is always RuntimeType. Use the Type itself."),
            _ => null,
        };
}
