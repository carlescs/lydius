using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>x -&gt; { return x + 1; }</c>.
/// </summary>
[LydiusRule(
    "java/block-lambda",
    FindingKind.Sast,
    "Lambda with a block of one statement",
    Severity.Info,
    "x -> { return x + 1; }.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1602",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class BlockLambdaRule() : JavaNodeRule("lambda_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("body") is { Kind: "block" } body && !J.HasComment(body) && J.Statements(body) is [{ Kind: "return_statement" } only] && only.NamedChildren.Any() ? At(body, "Write the expression without braces and return.") : null;
}
