using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// It looks through the call stack; <c>typeof(MyType).Assembly</c> is known at once.
/// </summary>
[LydiusRule(
    "csharp/get-executing-assembly",
    FindingKind.Sast,
    "Assembly.GetExecutingAssembly",
    Severity.Info,
    "It looks through the call stack; typeof(MyType).Assembly is known at once.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3902",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class GetExecutingAssemblyRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression.ToString() is "Assembly.GetExecutingAssembly" or "System.Reflection.Assembly.GetExecutingAssembly" ? At(node, "Write typeof(…).Assembly.") : null;
}
