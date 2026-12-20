using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Path.GetTempFileName()</c> (CWE-377): it creates a file with a predictable name in the shared temporary folder,
/// which another user on the machine can guess, pre-create or swap for a link, and it throws once 65,535 such files
/// exist. Create the file yourself under a random name with <c>FileMode.CreateNew</c> (e.g. from
/// <c>Path.GetRandomFileName()</c>), or use <c>Directory.CreateTempSubdirectory()</c>.
/// </summary>
[LydiusRule(
    "csharp/insecure-temp-file",
    FindingKind.Sast,
    "Insecure temporary file",
    Severity.Medium,
    "Path.GetTempFileName, whose predictable file names other users can guess or pre-create.",
    HelpUri = "https://cwe.mitre.org/data/definitions/377.html",
    Group = "Security configuration",
    IsSecurityHotspot = true)]
public sealed class InsecureTempFileRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            if (Expressions.NameOf(invocation.Expression) == "GetTempFileName"
                && CallTarget.Of(invocation, model, ct)?.ContainingType is { } type && type.Is("System.IO.Path"))
            {
                yield return new RuleMatch(
                    invocation,
                    "Path.GetTempFileName creates a predictably named file in the shared temporary folder, which other users can guess or replace (CWE-377). Create a file with a random name (Path.GetRandomFileName) and FileMode.CreateNew, or use Directory.CreateTempSubdirectory.");
            }
        }
    }
}
