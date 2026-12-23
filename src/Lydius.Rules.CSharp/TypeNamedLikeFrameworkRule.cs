using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Public types called <c>Collections</c>, <c>Drawing</c>, <c>IO</c>, <c>Linq</c>, <c>Net</c>, <c>Text</c>,
/// <c>Threading</c>, <c>Xml</c>…
/// </summary>
[LydiusRule(
    "csharp/type-named-like-framework",
    FindingKind.Sast,
    "Type named like a namespace of .NET",
    Severity.Info,
    "Public types called Collections, Drawing, IO, Linq, Net, Text, Threading, Xml…",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-4041",
    Group = "Naming",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TypeNamedLikeFrameworkRule : CSharpNodeRule<BaseTypeDeclarationSyntax>
{
    protected override RuleMatch? Check(BaseTypeDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Has(SyntaxKind.PublicKeyword) && node.Identifier.ValueText is "System" or "Collections" or "Configuration" or "Data" or "Diagnostics" or "Drawing" or "Globalization" or "IO" or "Linq" or "Net" or "Reflection" or "Resources" or "Security" or "Text" or "Threading" or "Timers" or "Web" or "Xml" ? At(node, node.Identifier, $"It clashes with System.{node.Identifier.ValueText}. Give it another name.") : null;
}
