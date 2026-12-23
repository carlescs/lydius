using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>logger.LogInformation("{userId}", id)</c>: searches in the log are by name, so all should be written alike.
/// </summary>
[LydiusRule(
    "csharp/log-placeholder-naming",
    FindingKind.Sast,
    "Log placeholder not in PascalCase",
    Severity.Info,
    "logger.LogInformation(\"{userId}\", id): searches in the log are by name, so all should be written alike.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6678",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LogPlaceholderNamingRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        LogTemplates.Of(node, model, ct) is { } template && LogTemplates.Placeholders(template.Text)?.Find(p => p.Length > 0 && char.IsLower(p[0])) is { } name ? At(template.Node, $"Write {{{char.ToUpperInvariant(name[0])}{name[1..]}}}.") : null;
}
