using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Arguments passed for <c>[CallerMemberName]</c>, <c>[CallerFilePath]</c> or <c>[CallerLineNumber]</c> parameters:
/// the compiler fills them in with the true values.
/// </summary>
[LydiusRule(
    "csharp/caller-info-argument",
    FindingKind.Sast,
    "Caller information given by hand",
    Severity.Low,
    "Arguments passed for [CallerMemberName], [CallerFilePath] or [CallerLineNumber] parameters: the compiler fills them in with the true values.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3236",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class CallerInfoArgumentRule : CSharpNodeRule<ArgumentSyntax>
{
    protected override RuleMatch? Check(ArgumentSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Expression is LiteralExpressionSyntax && node.Parent?.Parent is InvocationExpressionSyntax call && Facts.Method(call, model, ct) is { } method
            && (node.NameColon is { } named ? method.Parameters.FirstOrDefault(p => p.Name == named.Name.Identifier.ValueText) : method.Parameters.ElementAtOrDefault(call.ArgumentList.Arguments.IndexOf(node))) is { } parameter
            && parameter.GetAttributes().Any(a => a.AttributeClass?.Name is "CallerFilePathAttribute" or "CallerLineNumberAttribute" or "CallerMemberNameAttribute"))
        {
            return At(node, $"The compiler fills in {parameter.Name}. Leave it out, so it stays true when the code moves.");
        }

        return null;
    }
}
