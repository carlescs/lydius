using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Exception classes that are not <c>public</c>, deriving straight from <c>Exception</c>, in a public class or
/// namespace of a library: callers can only catch the base type.
/// </summary>
[LydiusRule(
    "csharp/hidden-exception-type",
    FindingKind.Sast,
    "Exception type others cannot catch",
    Severity.Low,
    "Exception classes that are not public, deriving straight from Exception, in a public class or namespace of a library: callers can only catch the base type.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3871",
    Group = "Design",
    IsCodeSmell = true)]
public sealed class HiddenExceptionTypeRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Parent is not TypeDeclarationSyntax && !node.Has(SyntaxKind.PublicKeyword) && !node.Has(SyntaxKind.AbstractKeyword) && !Facts.IsPartial(node) && model.GetDeclaredSymbol(node, ct)?.BaseType is { } parent
            && (Facts.Is(parent, "System.Exception") || Facts.Is(parent, "System.SystemException") || Facts.Is(parent, "System.ApplicationException"))
            && model.Compilation.Options.OutputKind is OutputKind.DynamicallyLinkedLibrary
            ? At(node, node.Identifier, $"Code outside this assembly cannot catch {node.Identifier.ValueText}. Make it public.")
            : null;
}
