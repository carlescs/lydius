using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public exceptions without <c>(string message)</c> and <c>(string message, Exception innerException)</c>.
/// </summary>
[LydiusRule(
    "csharp/exception-constructors",
    FindingKind.Sast,
    "Exception without the usual constructors",
    Severity.Info,
    "Public exceptions without (string message) and (string message, Exception innerException).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4027",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ExceptionConstructorsRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.PublicKeyword) && !node.Has(SyntaxKind.AbstractKeyword) && !Facts.IsPartial(node) && node.BaseList?.Types.FirstOrDefault()?.Type.ToString() is "Exception" or "System.Exception" && node.Members.OfType<ConstructorDeclarationSyntax>().Concat<BaseMethodDeclarationSyntax>([]).Select(c => c.ParameterList).Append(node.ParameterList).OfType<ParameterListSyntax>().ToList() is var lists
            && !(lists.Exists(l => l.Parameters is [{ Type: { } a }] && a.ToString().TrimEnd('?') == "string") && lists.Exists(l => l.Parameters is [_, { Type: { } b }] && b.ToString().TrimEnd('?').EndsWith("Exception", StringComparison.Ordinal))) ? At(node, node.Identifier, "Others cannot give it a message, or keep the exception that caused it. Add both constructors.") : null;
}
