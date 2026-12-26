using System.Globalization;
using Lydius.Analyzers.Go.Rules;
using Lydius.Analyzers.Go.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Go;

/// <summary>
/// Numbers with a leading zero, which Go reads as octal: 010 is 8. File modes such as 0644 are left out.
/// </summary>
[LydiusRule(
    "go/octal-literal",
    FindingKind.Sast,
    "Octal number without 0o",
    Severity.Medium,
    "Numbers with a leading zero, which Go reads as octal: 010 is 8. File modes such as 0644 are left out.",
    HelpUri = "https://go.dev/ref/spec#Integer_literals",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class OctalLiteralRule() : GoNodeRule("int_literal")
{
    protected override GoRuleMatch? Check(GoNode node) =>
        node.Text is ['0', >= '0' and <= '9' or '_', ..] and { Length: < 4 } && long.TryParse(node.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var written) && G.Integer(node) is { } value && value != written && !IsMode(node) ? At(node, $"This is {value}, not {written}. Write 0o, or drop the zero.") : null;

    /// <summary>Masks and shifts of file modes, and arguments of functions about files (<c>0o77</c> in <c>mode &amp; 077</c>).</summary>
    private static bool IsMode(GoNode literal) => literal.Parent is { Kind: "binary_expression" } operation && G.Op(operation) is "&" or "&^" or "|" || literal.Parent is { Kind: "argument_list" } arguments && G.Name(arguments.Parent) is "Umask" or "FileMode";
}
