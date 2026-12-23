using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Without fields, a constructor or a method with a body, an interface says the same and can be added to any class.
/// </summary>
[LydiusRule(
    "csharp/abstract-class-as-interface",
    FindingKind.Sast,
    "Abstract class with only abstract members",
    Severity.Info,
    "Without fields, a constructor or a method with a body, an interface says the same and can be added to any class.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1694",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AbstractClassAsInterfaceRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.AbstractKeyword) && node.BaseList is null && !Facts.IsPartial(node) && node.ParameterList is null && node.Members.Count > 0 && node.Members.All(m => m is MethodDeclarationSyntax or PropertyDeclarationSyntax or IndexerDeclarationSyntax && m.Has(SyntaxKind.AbstractKeyword) && m.Has(SyntaxKind.PublicKeyword)) ? At(node, node.Identifier, "Make it an interface.") : null;
}
