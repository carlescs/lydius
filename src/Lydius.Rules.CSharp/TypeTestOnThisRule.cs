using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>this is Derived</c>: a base class that asks which subclass it is; a virtual member lets each subclass answer.
/// </summary>
[LydiusRule(
    "csharp/type-test-on-this",
    FindingKind.Sast,
    "Type test on this",
    Severity.Medium,
    "this is Derived: a base class that asks which subclass it is; a virtual member lets each subclass answer.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3060",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class TypeTestOnThisRule : CSharpNodeRule<ExpressionSyntax>
{
    protected override RuleMatch? Check(ExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.IsExpression, Left: ThisExpressionSyntax } or IsPatternExpressionSyntax { Expression: ThisExpressionSyntax, Pattern: DeclarationPatternSyntax or ConstantPatternSyntax or TypePatternSyntax }
            ? At(node, "The base class should not know its subclasses. Add a virtual member that each overrides.")
            : null;
}
