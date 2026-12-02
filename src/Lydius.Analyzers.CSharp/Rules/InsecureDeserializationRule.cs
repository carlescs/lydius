using Lydius.Core.Findings;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Analyzers.CSharp.Rules;

/// <summary>
/// <c>Deserialize</c> on <c>BinaryFormatter</c> and the other <c>IFormatter</c>s that embed type
/// names in the payload (SoapFormatter, NetDataContractSerializer, LosFormatter, ObjectStateFormatter).
/// Calls through <c>IFormatter</c> count too: every implementation is of this kind.
/// </summary>
public sealed class InsecureDeserializationRule : ICSharpRule
{
    private static readonly string[] Formatters =
    [
        "System.Runtime.Serialization.Formatters.Binary.BinaryFormatter",
        "System.Runtime.Serialization.Formatters.Soap.SoapFormatter",
        "System.Runtime.Serialization.NetDataContractSerializer",
        "System.Web.UI.LosFormatter",
        "System.Web.UI.ObjectStateFormatter",
        "System.Runtime.Serialization.IFormatter",
    ];

    public string Id => "csharp/binary-formatter";

    public Severity Severity => Severity.Critical;

    public Uri HelpUri { get; } = new("https://cwe.mitre.org/data/definitions/502.html");

    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (CallTarget.Of(invocation, model, ct) is { Name: "Deserialize" or "UnsafeDeserialize" or "UnsafeDeserializeMethodResponse" } call
                && call.ReceiverTypes.FirstOrDefault(t => t.IsAny(Formatters)) is { Name: not null } formatter)
            {
                var name = formatter.Name == "IFormatter" ? "an IFormatter (BinaryFormatter-style serializer)" : formatter.Name;
                yield return new RuleMatch(
                    invocation,
                    $"Deserializing with {name} lets the payload choose which types to create, which can run arbitrary code (CWE-502). Use System.Text.Json or another serializer without embedded type names.");
            }
        }
    }
}
