using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Variables, parameters and members called <c>async</c> or <c>await</c>, which read as the keywords.
/// </summary>
[LydiusRule(
    "csharp/keyword-as-name",
    FindingKind.Sast,
    "await or async used as a name",
    Severity.Low,
    "Variables, parameters and members called async or await, which read as the keywords.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2306",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class KeywordAsNameRule : CSharpNodeRule<SyntaxNode>
{
    protected override RuleMatch? Check(SyntaxNode node, SemanticModel model, CancellationToken ct) =>
        node switch
        {
            VariableDeclaratorSyntax { Identifier: { ValueText: "async" or "await" } name } => At(node, name, Message),
            ParameterSyntax { Identifier: { ValueText: "async" or "await" } name } => At(node, name, Message),
            MethodDeclarationSyntax { Identifier: { ValueText: "async" or "await" } name } => At(node, name, Message),
            PropertyDeclarationSyntax { Identifier: { ValueText: "async" or "await" } name } => At(node, name, Message),
            _ => null,
        };

    private const string Message = "It reads as the keyword. Give it another name.";
}
