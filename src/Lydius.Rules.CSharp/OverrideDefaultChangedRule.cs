using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Overrides and implementations that give an optional parameter another default than the base method: which one is
/// used depends on the type of the variable.
/// </summary>
[LydiusRule(
    "csharp/override-default-changed",
    FindingKind.Sast,
    "Override with another default value",
    Severity.Medium,
    "Overrides and implementations that give an optional parameter another default than the base method: which one is used depends on the type of the variable.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1006",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class OverrideDefaultChangedRule : CSharpNodeRule<ParameterSyntax>
{
    protected override RuleMatch? Check(ParameterSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Default is null || node.Parent?.Parent is not MethodDeclarationSyntax method || model.GetDeclaredSymbol(method, ct) is not { } symbol
            || model.GetDeclaredSymbol(node, ct) is not { HasExplicitDefaultValue: true } parameter)
        {
            return null;
        }

        var parent = symbol.OverriddenMethod ?? symbol.ContainingType.AllInterfaces.SelectMany(i => i.GetMembers(symbol.Name).OfType<IMethodSymbol>())
            .FirstOrDefault(m => SymbolEqualityComparer.Default.Equals(symbol.ContainingType.FindImplementationForInterfaceMember(m), symbol));
        return parent is not null && parent.Parameters[parameter.Ordinal] is { } inherited
            && (!inherited.HasExplicitDefaultValue || !Equals(inherited.ExplicitDefaultValue, parameter.ExplicitDefaultValue))
            ? At(node, $"{node.Identifier.ValueText} has another default than in {parent.ContainingType.Name}, so calls through the base type behave differently. Use the same default.")
            : null;
    }
}
