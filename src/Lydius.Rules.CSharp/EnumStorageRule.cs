using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>enum Color : byte</c>: it saves nothing outside large arrays and native structures.
/// </summary>
[LydiusRule(
    "csharp/enum-storage",
    FindingKind.Sast,
    "Enum that is not an int",
    Severity.Info,
    "enum Color : byte: it saves nothing outside large arrays and native structures.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4022",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EnumStorageRule : CSharpNodeRule<EnumDeclarationSyntax>
{
    protected override RuleMatch? Check(EnumDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.BaseList?.Types.FirstOrDefault()?.Type is { } type && type.ToString() is not ("int" or "Int32") && !(type.ToString() is "long" or "ulong" or "uint" && Facts.HasAttribute(node.AttributeLists, "Flags")) ? At(type, "Leave the type out, unless native code or a file format needs it.") : null;
}
