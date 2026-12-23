using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>ValueTask</c> results read with <c>.Result</c> or <c>.GetAwaiter().GetResult()</c> before they complete, and
/// <c>ValueTask</c> locals awaited twice: the source may have been reused.
/// </summary>
[LydiusRule(
    "csharp/value-task-misuse",
    FindingKind.Sast,
    "ValueTask used more than once",
    Severity.Medium,
    "ValueTask results read with .Result or .GetAwaiter().GetResult() before they complete, and ValueTask locals awaited twice: the source may have been reused.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-5034",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ValueTaskMisuseRule : CSharpNodeRule<ExpressionSyntax>
{
    protected override RuleMatch? Check(ExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node switch
        {
            MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Result" } access when IsValueTask(access.Expression, model, ct) && access.Expression is InvocationExpressionSyntax => At(node, "The operation may not have finished. Await it, or call AsTask() first."),
            AwaitExpressionSyntax { Expression: IdentifierNameSyntax name } wait when IsValueTask(name, model, ct) && model.GetSymbolInfo(name, ct).Symbol is ILocalSymbol && AwaitedBefore(wait, name) => At(node, $"{name} was awaited already, and its result may be gone. Await it once, or keep AsTask()."),
            _ => null,
        };

    private static bool IsValueTask(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) => Facts.TypeOf(expression, model, ct) is { Name: "ValueTask", ContainingNamespace.Name: "Tasks" };

    private static bool AwaitedBefore(AwaitExpressionSyntax wait, IdentifierNameSyntax name) =>
        wait.FirstAncestorOrSelf<StatementSyntax>() is { Parent: BlockSyntax block } statement
        && block.Statements.TakeWhile(s => s != statement).SelectMany(s => s is ExpressionStatementSyntax or LocalDeclarationStatementSyntax ? s.DescendantNodes() : []).OfType<AwaitExpressionSyntax>().Any(a => a.Expression is IdentifierNameSyntax other && other.Identifier.ValueText == name.Identifier.ValueText);
}
