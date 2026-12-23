using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Console.Write</c>, <c>Console.WriteLine</c>, <c>Console.Error</c> and <c>Trace.Write</c> in classes other than
/// the entry point: servers and libraries should log.
/// </summary>
[LydiusRule(
    "csharp/console-output",
    FindingKind.Sast,
    "Console output instead of a logger",
    Severity.Low,
    "Console.Write, Console.WriteLine, Console.Error and Trace.Write in classes other than the entry point: servers and libraries should log.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-106",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ConsoleOutputRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        CallTarget.Of(node, model, ct) is { Name: "Write" or "WriteLine" } call
            && (call.ContainingType?.Is("System.Console") == true || call.ContainingType?.Is("System.Diagnostics.Trace") == true)
            && node.FirstAncestorOrSelf<TypeDeclarationSyntax>() is { Identifier.ValueText: not "Program" }
            ? At(node, "Write through a logger, so messages have a level and reach the place logs go to.")
            : null;
}
