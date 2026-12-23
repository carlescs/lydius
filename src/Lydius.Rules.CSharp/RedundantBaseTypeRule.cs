using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes that say they derive from <c>object</c> and enums that say they are <c>int</c>.
/// </summary>
[LydiusRule(
    "csharp/redundant-base-type",
    FindingKind.Sast,
    "Redundant base type",
    Severity.Info,
    "Classes that say they derive from object and enums that say they are int.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1939",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantBaseTypeRule : CSharpNodeRule<BaseListSyntax>
{
    protected override RuleMatch? Check(BaseListSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Types.FirstOrDefault(t => t.Type.ToString() is var name && (node.Parent is EnumDeclarationSyntax ? name is "int" or "System.Int32" : name is "object" or "Object" or "System.Object")) is { } redundant
            ? At(redundant, $"{redundant.Type} is the default. Leave it out.")
            : null;
}
