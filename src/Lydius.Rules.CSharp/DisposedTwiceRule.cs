using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Dispose</c> in a <c>using</c> that calls it at its end.
/// </summary>
[LydiusRule(
    "csharp/disposed-twice",
    FindingKind.Sast,
    "Object disposed twice",
    Severity.Low,
    "Dispose in a using that calls it at its end.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3966",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class DisposedTwiceRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Dispose", Expression: IdentifierNameSyntax { Identifier.ValueText: var name } } && node.ArgumentList.Arguments.Count == 0 && node.Parent is ExpressionStatementSyntax statement
            && (statement.Ancestors().OfType<UsingStatementSyntax>().Any(u => u.Declaration?.Variables.Any(v => v.Identifier.ValueText == name) == true) || statement.Parent is BlockSyntax block && block.Statements.Any(s => s is LocalDeclarationStatementSyntax { UsingKeyword.RawKind: (int)SyntaxKind.UsingKeyword } local && local.Declaration.Variables.Any(v => v.Identifier.ValueText == name))) ? At(node, $"The using disposes {name} already. Remove this.") : null;
}
