using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>ILogger&lt;Other&gt;</c> injected in a constructor, or <c>LogManager.GetLogger(typeof(Other))</c>: messages
/// show up under the wrong class.
/// </summary>
[LydiusRule(
    "csharp/logger-of-another-class",
    FindingKind.Sast,
    "Logger named after another class",
    Severity.Low,
    "ILogger<Other> injected in a constructor, or LogManager.GetLogger(typeof(Other)): messages show up under the wrong class.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3416",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class LoggerOfAnotherClassRule : CSharpNodeRule<TypeSyntax>
{
    protected override RuleMatch? Check(TypeSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node is not GenericNameSyntax { Identifier.ValueText: "ILogger", TypeArgumentList.Arguments: [IdentifierNameSyntax named] } || node.Parent is not ParameterSyntax { Parent.Parent: ConstructorDeclarationSyntax or ClassDeclarationSyntax }
            || node.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } type || type.TypeParameterList?.Parameters.Any(p => p.Identifier.ValueText == named.Identifier.ValueText) == true)
        {
            return null;
        }

        return !type.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().Any(t => t.Identifier.ValueText == named.Identifier.ValueText) && !(type.BaseList?.Types.Any(t => t.Type.ToString().Contains(named.Identifier.ValueText, StringComparison.Ordinal)) ?? false)
            ? At(node, $"Messages of {type.Identifier.ValueText} would be logged as {named}. Use ILogger<{type.Identifier.ValueText}>.")
            : null;
    }
}
