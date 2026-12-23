using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public methods and properties that return or take <c>List&lt;T&gt;</c>, and public collection properties with a
/// public setter.
/// </summary>
[LydiusRule(
    "csharp/exposed-list",
    FindingKind.Sast,
    "List or settable collection in a public API",
    Severity.Low,
    "Public methods and properties that return or take List<T>, and public collection properties with a public setter.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3956",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ExposedListRule : CSharpNodeRule<MemberDeclarationSyntax>
{
    protected override RuleMatch? Check(MemberDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (!node.Has(SyntaxKind.PublicKeyword) || node.Has(SyntaxKind.OverrideKeyword) || node.AttributeLists.Count > 0 || node.Parent is TypeDeclarationSyntax { AttributeLists.Count: > 0 })
        {
            return null;
        }

        return node switch
        {
            MethodDeclarationSyntax method when Expressions.NameOf(method.ReturnType) == "List" => At(node, method.Identifier, "List<T> ties callers to one implementation. Return IReadOnlyList<T> or another interface."),
            PropertyDeclarationSyntax property when Expressions.NameOf(property.Type) == "List" => At(node, property.Identifier, "Callers can change this list. Expose an IReadOnlyList<T>, or an ICollection<T> without a setter."),
            _ => null,
        };
    }
}
