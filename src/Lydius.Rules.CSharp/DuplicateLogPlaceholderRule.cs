using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Message templates that name the same placeholder twice: structured logs keep only one of the two values.
/// </summary>
[LydiusRule(
    "csharp/duplicate-log-placeholder",
    FindingKind.Sast,
    "Log placeholder used twice",
    Severity.Medium,
    "Message templates that name the same placeholder twice: structured logs keep only one of the two values.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6677",
    Group = "Reliability")]
public sealed class DuplicateLogPlaceholderRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        LogTemplates.Of(node, model, ct) is { } template
            && LogTemplates.Placeholders(template.Text)?.GroupBy(n => n, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1 && !int.TryParse(g.Key, out _)) is { } repeated
            ? At(template.Node, $"{{{repeated.Key}}} appears {repeated.Count()} times in this template, so structured logs lose a value. Give each placeholder its own name.")
            : null;
}
