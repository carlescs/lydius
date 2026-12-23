using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Calls that pass two variables named like the parameters of the method, but swapped (<c>Resize(height, width)</c>).
/// </summary>
[LydiusRule(
    "csharp/swapped-arguments",
    FindingKind.Sast,
    "Arguments in another order than the parameters",
    Severity.Medium,
    "Calls that pass two variables named like the parameters of the method, but swapped (Resize(height, width)).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2234",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class SwappedArgumentsRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        var arguments = node.ArgumentList.Arguments;
        if (arguments.Count < 2 || arguments.Any(a => a.NameColon is not null) || Facts.Method(node, model, ct) is not { } method)
        {
            return null;
        }

        var names = arguments.Select(a => (a.Expression as IdentifierNameSyntax)?.Identifier.ValueText).ToList();
        var parameters = method.Parameters;
        for (var i = 0; i < Math.Min(names.Count, parameters.Length); i++)
        {
            var j = names[i] is null ? -1 : parameters.ToList().FindIndex(p => string.Equals(p.Name, names[i], StringComparison.OrdinalIgnoreCase));
            if (j > i && j < names.Count && string.Equals(names[j], parameters[i].Name, StringComparison.OrdinalIgnoreCase) && SymbolEqualityComparer.Default.Equals(parameters[i].Type, parameters[j].Type)
                && node.FirstAncestorOrSelf<MethodDeclarationSyntax>()?.Identifier.ValueText != method.Name)
            {
                return At(node, $"{names[i]} is passed for {parameters[i].Name}, and {names[j]} for {parameters[j].Name}. Swap them, or name the arguments if this is meant.");
            }
        }

        return null;
    }
}
