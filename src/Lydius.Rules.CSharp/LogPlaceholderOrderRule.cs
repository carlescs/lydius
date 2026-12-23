using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Arguments passed to a logger in another order than the placeholders that carry their names (<c>"{Id} {Name}",
/// name, id</c>).
/// </summary>
[LydiusRule(
    "csharp/log-placeholder-order",
    FindingKind.Sast,
    "Log arguments in another order than the placeholders",
    Severity.Medium,
    "Arguments passed to a logger in another order than the placeholders that carry their names (\"{Id} {Name}\", name, id).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6673",
    Group = "Reliability")]
public sealed class LogPlaceholderOrderRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (LogTemplates.Of(node, model, ct) is not { } template || LogTemplates.Placeholders(template.Text) is not { Count: > 1 } names)
        {
            return null;
        }

        var arguments = node.ArgumentList.Arguments.SkipWhile(a => a.Expression != template.Node).Skip(1).Select(a => Expressions.NameOf(a.Expression)).ToList();
        for (var i = 0; i < Math.Min(names.Count, arguments.Count); i++)
        {
            var other = arguments[i] is { } name ? names.FindIndex(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) : -1;
            if (other >= 0 && other != i && other < arguments.Count && string.Equals(arguments[other], names[i], StringComparison.OrdinalIgnoreCase))
            {
                return At(node, $"{arguments[i]} is logged as {names[i]}, and {arguments[other]} as {names[other]}. Pass the arguments in the order of the placeholders.");
            }
        }

        return null;
    }
}
