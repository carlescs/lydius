using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods that take <c>__arglist</c> instead of <c>params</c>.
/// </summary>
[LydiusRule(
    "csharp/varargs",
    FindingKind.Sast,
    "__arglist",
    Severity.Info,
    "Methods that take __arglist instead of params.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4061",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class VarargsRule : CSharpNodeRule<ParameterSyntax>
{
    protected override RuleMatch? Check(ParameterSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Identifier.IsKind(SyntaxKind.ArgListKeyword) ? At(node, "Other languages cannot call this. Use params.") : null;
}
