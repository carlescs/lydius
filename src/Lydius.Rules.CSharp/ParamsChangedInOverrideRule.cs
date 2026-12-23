using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Overrides that add or drop <c>params</c>: the compiler keeps the base method's, so what this one says is not true.
/// </summary>
[LydiusRule(
    "csharp/params-changed-in-override",
    FindingKind.Sast,
    "params differs from the base method",
    Severity.Low,
    "Overrides that add or drop params: the compiler keeps the base method's, so what this one says is not true.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3262",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class ParamsChangedInOverrideRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Has(SyntaxKind.OverrideKeyword) && node.ParameterList.Parameters.LastOrDefault() is { } last && model.GetDeclaredSymbol(node, ct)?.OverriddenMethod is { Parameters: [.., var inherited] }
            && inherited.IsParams != last.Modifiers.Any(SyntaxKind.ParamsKeyword))
        {
            return At(last, $"The base method {(inherited.IsParams ? "has" : "does not have")} params here, and that is what callers get. Write the same.");
        }

        return null;
    }
}
