using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>ICollection&lt;ICollection&lt;int&gt;&gt;</c> in a public method: hard to make and to read.
/// </summary>
[LydiusRule(
    "csharp/nested-generic-parameter",
    FindingKind.Sast,
    "Parameter with nested generics",
    Severity.Info,
    "ICollection<ICollection<int>> in a public method: hard to make and to read.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4017",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NestedGenericParameterRule : CSharpNodeRule<ParameterSyntax>
{
    protected override RuleMatch? Check(ParameterSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Type is GenericNameSyntax generic && generic.TypeArgumentList.Arguments.Any(a => a is GenericNameSyntax) && generic.Identifier.ValueText is not ("Func" or "Action" or "Expression" or "Task" or "IOptions" or "ILogger" or "Lazy") && node.Parent?.Parent is MethodDeclarationSyntax method && method.Has(SyntaxKind.PublicKeyword) && !method.Has(SyntaxKind.OverrideKeyword) ? At(generic, "Give the inner part a type with a name.") : null;
}
