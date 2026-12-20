using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods and constructors with too many parameters are hard to call and read, and often signal that related
/// parameters belong in a dedicated parameter object or record.
/// </summary>
[LydiusRule(
    RuleId,
    FindingKind.Sast,
    "Too many parameters",
    Severity.Low,
    "Methods and constructors with more parameters than the project's maximum (7 unless the project sets another).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-107",
    Group = "Maintainability",
    IsCodeSmell = true)]
[RuleParameter(
    MaximumParameter,
    RuleParameterType.Integer,
    "Maximum parameters",
    "Methods and constructors with more parameters than this are reported.",
    Default = DefaultMaximum,
    Minimum = 1,
    Maximum = 50)]
public sealed class TooManyParametersRule(RuleParameters? parameters = null) : ICSharpRule
{
    public const string RuleId = "csharp/too-many-parameters";
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 7;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            if (node is BaseMethodDeclarationSyntax method && method.ParameterList.Parameters.Count > maximum)
            {
                if (IsExcluded(method, model, ct))
                {
                    continue;
                }

                var name = method is MethodDeclarationSyntax m ? m.Identifier.ValueText : "constructor";
                yield return new RuleMatch(
                    method.ParameterList,
                    $"'{name}' has {method.ParameterList.Parameters.Count} parameters, which is more than the {maximum} allowed.");
            }
        }
    }

    private static bool IsExcluded(BaseMethodDeclarationSyntax method, SemanticModel model, CancellationToken ct)
    {
        if (method.Modifiers.Any(m => m.Kind() is SyntaxKind.OverrideKeyword or SyntaxKind.ExternKeyword))
        {
            return true;
        }

        if (method is MethodDeclarationSyntax m && m.ExplicitInterfaceSpecifier is not null)
        {
            return true;
        }

        if (model.GetDeclaredSymbol(method, ct) is IMethodSymbol symbol && ImplementsInterface(symbol))
        {
            return true;
        }

        return false;
    }

    private static bool ImplementsInterface(IMethodSymbol method)
    {
        foreach (var iface in method.ContainingType.AllInterfaces)
        {
            foreach (var member in iface.GetMembers().OfType<IMethodSymbol>())
            {
                if (SymbolEqualityComparer.Default.Equals(method.ContainingType.FindImplementationForInterfaceMember(member), method))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
