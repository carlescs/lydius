using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>void Name(string name)</c>: the call reads twice.
/// </summary>
[LydiusRule(
    "csharp/parameter-named-like-method",
    FindingKind.Sast,
    "Parameter named like its method",
    Severity.Info,
    "void Name(string name): the call reads twice.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3872",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ParameterNamedLikeMethodRule : CSharpNodeRule<ParameterSyntax>
{
    protected override RuleMatch? Check(ParameterSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent?.Parent is MethodDeclarationSyntax method && string.Equals(node.Identifier.ValueText, method.Identifier.ValueText, StringComparison.OrdinalIgnoreCase) ? At(node, node.Identifier, "Say what the parameter is, not what the method is called.") : null;
}
