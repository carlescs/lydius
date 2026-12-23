using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Interpolated or concatenated messages passed to loggers: every message is a new template, its values are not
/// searchable, and it is built even when the level is off.
/// </summary>
[LydiusRule(
    "csharp/log-template-not-constant",
    FindingKind.Sast,
    "Log message built at run time",
    Severity.Low,
    "Interpolated or concatenated messages passed to loggers: every message is a new template, its values are not searchable, and it is built even when the level is off.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2629",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class LogTemplateNotConstantRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        LogTemplates.Argument(node, model, ct) is { } argument && !model.GetConstantValue(argument, ct).HasValue
            && (Expressions.Unwrap(argument) is InterpolatedStringExpressionSyntax || Expressions.Unwrap(argument).IsKind(SyntaxKind.AddExpression)
                || Expressions.Unwrap(argument) is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Format" } })
            ? At(argument, "Use a constant template with named placeholders and pass the values as arguments: logger.LogInformation(\"Order {Id}\", id).")
            : null;
}
