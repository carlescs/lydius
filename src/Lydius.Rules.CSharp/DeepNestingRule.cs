using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>if</c>, loops, <c>switch</c> and <c>try</c> nested deeper than the project's maximum (3 unless the project sets
/// another).
/// </summary>
[LydiusRule(
    "csharp/deep-nesting",
    FindingKind.Sast,
    "Control flow nested too deeply",
    Severity.Low,
    "if, loops, switch and try nested deeper than the project's maximum (3 unless the project sets another).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-134",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
[RuleParameter(MaximumParameter, RuleParameterType.Integer, "Maximum depth", "Statements nested deeper than this are reported.", Default = DefaultMaximum, Minimum = 1, Maximum = 50)]
public sealed class DeepNestingRule(RuleParameters? parameters = null) : CSharpNodeRule<StatementSyntax>
{
    public const string MaximumParameter = "maximum";
    public const int DefaultMaximum = 3;

    private readonly int maximum = parameters?.GetInt32(MaximumParameter, DefaultMaximum) ?? DefaultMaximum;

    protected override RuleMatch? Check(StatementSyntax node, SemanticModel model, CancellationToken ct) =>
        IsControl(node) && node.Ancestors().TakeWhile(a => a is not (MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).Count(IsControl) == maximum
            ? At(node, node.GetFirstToken(), $"This is nested more than {maximum} levels deep. Return early, or move the inner part to a method.")
            : null;

    private static bool IsControl(SyntaxNode node) =>
        node is IfStatementSyntax { Parent: not ElseClauseSyntax } or ForStatementSyntax or CommonForEachStatementSyntax or WhileStatementSyntax or DoStatementSyntax or SwitchStatementSyntax or TryStatementSyntax;
}
