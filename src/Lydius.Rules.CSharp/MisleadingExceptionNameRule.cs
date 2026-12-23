using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes named <c>…Exception</c> that do not derive from <c>Exception</c>: they cannot be thrown.
/// </summary>
[LydiusRule(
    "csharp/misleading-exception-name",
    FindingKind.Sast,
    "Named like an exception, but not one",
    Severity.Low,
    "Classes named …Exception that do not derive from Exception: they cannot be thrown.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2166",
    Group = "Naming",
    IsCodeSmell = true)]
public sealed class MisleadingExceptionNameRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Identifier.ValueText.EndsWith("Exception", StringComparison.Ordinal) && !Facts.IsPartial(node) && model.GetDeclaredSymbol(node, ct) is { } type
            && !Facts.IsOrDerives(type, "System.Exception") && type.BaseType is { SpecialType: SpecialType.System_Object }
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} is not an exception. Derive it from Exception, or rename it.")
            : null;
}
