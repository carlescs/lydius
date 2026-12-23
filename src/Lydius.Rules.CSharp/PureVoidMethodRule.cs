using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Methods marked <c>[Pure]</c> that return <c>void</c> (and have no <c>out</c> or <c>ref</c> parameter): without
/// side effects or a result they do nothing.
/// </summary>
[LydiusRule(
    "csharp/pure-void-method",
    FindingKind.Sast,
    "[Pure] method that returns nothing",
    Severity.Low,
    "Methods marked [Pure] that return void (and have no out or ref parameter): without side effects or a result they do nothing.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3603",
    Group = "Reliability")]
public sealed class PureVoidMethodRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.HasAttribute(node.AttributeLists, "Pure") && node.ReturnType.ToString() is "void" or "Task"
            && !node.ParameterList.Parameters.Any(p => p.Modifiers.Any(m => m.Kind() is SyntaxKind.OutKeyword or SyntaxKind.RefKeyword))
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} is [Pure] but returns nothing, so calling it has no effect at all. Remove the attribute, or return the result.")
            : null;
}
