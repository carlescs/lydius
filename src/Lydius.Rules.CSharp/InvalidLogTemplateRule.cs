using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Message templates passed to loggers with an unclosed <c>{</c> or an empty or invalid placeholder: the value is not
/// logged, or logging throws.
/// </summary>
[LydiusRule(
    "csharp/invalid-log-template",
    FindingKind.Sast,
    "Malformed log message template",
    Severity.Medium,
    "Message templates passed to loggers with an unclosed { or an empty or invalid placeholder: the value is not logged, or logging throws.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6674",
    Group = "Reliability")]
public sealed class InvalidLogTemplateRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        LogTemplates.Of(node, model, ct) is { } template && LogTemplates.Placeholders(template.Text) is null
            ? At(template.Node, "This message template is malformed, so its values are not logged as meant. Write placeholders as {Name}, and literal braces as {{ and }}.")
            : null;
}
