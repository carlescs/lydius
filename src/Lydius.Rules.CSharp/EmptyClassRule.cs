using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes without members, a base type or attributes.
/// </summary>
[LydiusRule(
    "csharp/empty-class",
    FindingKind.Sast,
    "Empty class",
    Severity.Low,
    "Classes without members, a base type or attributes.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2094",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EmptyClassRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Members.Count == 0 && node.BaseList is null && node.AttributeLists.Count == 0 && node.ParameterList is null && !Facts.IsPartial(node) && node.TypeParameterList is null
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} has nothing in it. Remove it, or make it an interface if it only marks types.")
            : null;
}
