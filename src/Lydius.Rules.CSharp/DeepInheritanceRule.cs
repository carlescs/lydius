using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes with more base classes from the same assembly than the project's maximum (5 unless the project sets
/// another).
/// </summary>
[LydiusRule(
    "csharp/deep-inheritance",
    FindingKind.Sast,
    "Inheritance tree too deep",
    Severity.Low,
    "Classes with more base classes from the same assembly than the project's maximum (5 unless the project sets another).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-110",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum base classes", "Classes with more base classes than this are reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 50)]
public sealed class DeepInheritanceRule(RuleParameters? parameters = null) : CSharpNodeRule<ClassDeclarationSyntax>
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 5;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        var depth = 0;
        var type = model.GetDeclaredSymbol(node, ct);
        for (var parent = type?.BaseType; parent is not null && SymbolEqualityComparer.Default.Equals(parent.ContainingAssembly, type!.ContainingAssembly); parent = parent.BaseType)
        {
            depth++;
        }

        return depth > maximum ? At(node, node.Identifier, $"{node.Identifier.ValueText} has {depth} base classes, more than the {maximum} allowed. Prefer composition.") : null;
    }
}
