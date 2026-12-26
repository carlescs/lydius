using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// math/rand used to make tokens, passwords, keys, salts or codes.
/// </summary>
[LydiusRule(
    "go/insecure-random",
    FindingKind.Sast,
    "Insecure randomness",
    Severity.Medium,
    "math/rand used to make tokens, passwords, keys, salts or codes.",
    HelpUri = "https://cwe.mitre.org/data/definitions/338.html",
    Group = "Cryptography",
    IsSecurityHotspot = true)]
public sealed class InsecureRandomRule() : GoNodeRule("call_expression")
{
    public override bool IncludesTests => false;

    protected override GoRuleMatch? Check(GoNode node)
    {
        if (G.Called(node) is not { } called || !called.StartsWith("math/rand", StringComparison.Ordinal) || G.Name(node) is "Seed" or "NewSource" or "New" or "NewPCG" or "NewChaCha8" or "Shuffle" or "Perm")
        {
            return null;
        }

        return Purpose(node) is { } name ? At(node, $"math/rand is not made for secrets, and '{name}' looks like one (CWE-338). Use crypto/rand.") : null;
    }

    /// <summary>The secret that the number ends up in: the variable or field that gets it, or the function that makes it.</summary>
    private static string? Purpose(GoNode call)
    {
        foreach (var ancestor in call.Ancestors())
        {
            var name = ancestor.Kind switch
            {
                "short_var_declaration" or "assignment_statement" => G.Items(ancestor.Field("left")).Select(Named).FirstOrDefault(n => n is not null && SecretNames.IsSecretName(n)),
                "var_spec" or "function_declaration" or "method_declaration" => ancestor.Field("name")?.Text,
                "keyed_element" => ancestor.NamedChildren.FirstOrDefault()?.Text,
                _ => null,
            };
            if (name is not null && SecretNames.IsSecretName(name))
            {
                return name;
            }

            if (G.IsFunction(ancestor))
            {
                return null;
            }
        }

        return null;
    }

    private static string? Named(GoNode target) => target.Kind switch
    {
        "identifier" => target.Text,
        "selector_expression" => target.Field("field")?.Text,
        "index_expression" when target.Field("operand") is { } list => Named(list),
        _ => null,
    };
}
