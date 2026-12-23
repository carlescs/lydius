using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>BindingFlags.NonPublic</c>: it goes around a class's access rules, and breaks when a private name changes.
/// </summary>
[LydiusRule(
    "csharp/reflection-of-private-members",
    FindingKind.Sast,
    "Private member reached by reflection",
    Severity.Low,
    "BindingFlags.NonPublic: it goes around a class's access rules, and breaks when a private name changes.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3011",
    Group = "Security",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ReflectionOfPrivateMembersRule : CSharpNodeRule<MemberAccessExpressionSyntax>
{
    protected override RuleMatch? Check(MemberAccessExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node is { Name.Identifier.ValueText: "NonPublic" } && Expressions.NameOf(node.Expression) == "BindingFlags" ? At(node, "Private members can change without notice. Use a public member, or add one.") : null;
}
