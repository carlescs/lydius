using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Assert.Equal(actual, 3)</c>, <c>Assert.AreEqual(actual, 3)</c>: the constant comes first, or a failure reads
/// the wrong way round.
/// </summary>
[LydiusRule(
    "csharp/swapped-assertion-arguments",
    FindingKind.Sast,
    "Expected and actual value swapped",
    Severity.Low,
    "Assert.Equal(actual, 3), Assert.AreEqual(actual, 3): the constant comes first, or a failure reads the wrong way round.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3415",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SwappedAssertionArgumentsRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.Receiver(node) is IdentifierNameSyntax { Identifier.ValueText: "Assert" or "ClassicAssert" } && Facts.CalledName(node) is "Equal" or "AreEqual" or "NotEqual" or "AreNotEqual" or "Same" or "AreSame" && node.ArgumentList.Arguments.Count >= 2
            && !node.ArgumentList.Arguments.Any(a => a.NameColon is not null) && IsConstant(node.ArgumentList.Arguments[1].Expression) && !IsConstant(node.ArgumentList.Arguments[0].Expression) && !model.GetConstantValue(node.ArgumentList.Arguments[0].Expression, ct).HasValue
            ? At(node, "The expected value comes first; swapped, a failure message reads the wrong way round.")
            : null;

    private static bool IsConstant(ExpressionSyntax expression) => expression is LiteralExpressionSyntax or PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax };
}
