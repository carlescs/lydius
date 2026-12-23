using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>new { Name = user.Name }</c>, where <c>new { user.Name }</c> gives the same.
/// </summary>
[LydiusRule(
    "csharp/redundant-property-name",
    FindingKind.Sast,
    "Name repeated in an anonymous object",
    Severity.Info,
    "new { Name = user.Name }, where new { user.Name } gives the same.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3441",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantPropertyNameRule : CSharpNodeRule<AnonymousObjectMemberDeclaratorSyntax>
{
    protected override RuleMatch? Check(AnonymousObjectMemberDeclaratorSyntax node, SemanticModel model, CancellationToken ct) =>
        node.NameEquals is { } name && node.Expression is IdentifierNameSyntax or MemberAccessExpressionSyntax && Expressions.NameOf(node.Expression) == name.Name.Identifier.ValueText ? At(node, $"Write only {node.Expression}.") : null;
}
