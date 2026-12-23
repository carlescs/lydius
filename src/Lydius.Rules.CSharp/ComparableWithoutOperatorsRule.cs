using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes and structs that implement <c>IComparable&lt;T&gt;</c> but do not override <c>Equals</c> or overload
/// <c>&lt;</c> and <c>&gt;</c>.
/// </summary>
[LydiusRule(
    "csharp/comparable-without-operators",
    FindingKind.Sast,
    "IComparable without Equals or operators",
    Severity.Low,
    "Classes and structs that implement IComparable<T> but do not override Equals or overload < and >.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1210",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ComparableWithoutOperatorsRule : CSharpNodeRule<TypeDeclarationSyntax>
{
    protected override RuleMatch? Check(TypeDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node is ClassDeclarationSyntax or StructDeclarationSyntax && node.BaseList?.Types.Any(t => Expressions.NameOf(t.Type) == "IComparable") == true && !Facts.IsPartial(node)
            && (!node.Members.OfType<MethodDeclarationSyntax>().Any(m => m.Identifier.ValueText == "Equals") || !node.Members.OfType<OperatorDeclarationSyntax>().Any(o => o.OperatorToken.IsKind(SyntaxKind.LessThanToken)))
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} can be ordered, but not compared with Equals, < and > in the same way. Add them.")
            : null;
}
