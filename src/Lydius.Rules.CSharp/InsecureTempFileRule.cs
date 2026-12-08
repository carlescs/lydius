using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Path.GetTempFileName()</c>: it creates an empty file with a predictable name in the shared temp folder (only
/// 65,536 names per prefix, so it also fails once they are used up) and leaves it behind. Another user can plant
/// or guess the file first. <c>Path.GetRandomFileName()</c> in a private directory has none of these problems.
/// </summary>
[LydiusRule(
    "csharp/insecure-temp-file",
    FindingKind.Sast,
    "Insecure temporary file",
    Severity.Medium,
    "Path.GetTempFileName(), which makes predictable names in a shared folder and leaves the file behind. Use Path.GetRandomFileName() in a private directory.",
    HelpUri = "https://cwe.mitre.org/data/definitions/377.html")]
public sealed class InsecureTempFileRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (CallTarget.Of(invocation, model, ct) is { Name: "GetTempFileName" } call
                && call.ContainingType is { } type && type.Is("System.IO.Path"))
            {
                yield return new RuleMatch(
                    invocation,
                    "Path.GetTempFileName() is insecure: its names are predictable, it creates the file in the shared temp folder and it never deletes it (CWE-377). Use Path.GetRandomFileName() inside a private directory instead.");
            }
        }
    }
}
