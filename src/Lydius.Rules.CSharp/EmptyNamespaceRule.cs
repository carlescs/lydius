using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Namespaces with nothing in them.
/// </summary>
[LydiusRule(
    "csharp/empty-namespace",
    FindingKind.Sast,
    "Empty namespace",
    Severity.Info,
    "Namespaces with nothing in them.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3261",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class EmptyNamespaceRule : CSharpNodeRule<BaseNamespaceDeclarationSyntax>
{
    protected override RuleMatch? Check(BaseNamespaceDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Members.Count == 0 && !node.ContainsDirectives ? At(node.Name, "This namespace is empty. Remove it.") : null;
}
