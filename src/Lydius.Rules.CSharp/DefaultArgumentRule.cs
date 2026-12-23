using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Arguments that repeat the default value of the last optional parameters.
/// </summary>
[LydiusRule(
    "csharp/default-argument",
    FindingKind.Sast,
    "Argument equal to the default",
    Severity.Info,
    "Arguments that repeat the default value of the last optional parameters.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3254",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class DefaultArgumentRule : CSharpNodeRule<ArgumentSyntax>
{
    protected override RuleMatch? Check(ArgumentSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression is LiteralExpressionSyntax && node.Parent is ArgumentListSyntax { Parent: InvocationExpressionSyntax call } list && list.Arguments.Last() == node && node.NameColon is null
            && Facts.Method(call, model, ct) is { } method && method.Parameters.ElementAtOrDefault(list.Arguments.Count - 1) is { HasExplicitDefaultValue: true, IsParams: false } parameter
            && model.GetConstantValue(node.Expression, ct) is { HasValue: true, Value: var value } && Equals(value, parameter.ExplicitDefaultValue)
            ? At(node, $"{parameter.Name} is {node.Expression} anyway. Leave it out.")
            : null;
}
