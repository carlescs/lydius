using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Web;

/// <summary>
/// Two <c>50%</c> blocks in one <c>@keyframes</c>: the later overrides the earlier.
/// </summary>
[LydiusRule(
    "css/duplicate-keyframe",
    FindingKind.Sast,
    "Keyframe written twice",
    Severity.Medium,
    "Two 50% blocks in one @keyframes: the later overrides the earlier.",
    HelpUri = "https://rules.sonarsource.com/css/RSPEC-8773",
    Group = "Reliability")]
public sealed class DuplicateKeyframeRule() : CssNodeRule("keyframe_block")
{
    protected override WebRuleMatch? Check(WebNode node) =>
        Selector(node) is var selector && node.Parent!.NamedChildren.TakeWhile(k => !k.Equals(node)).FirstOrDefault(k => k.Kind == "keyframe_block" && Selector(k) == selector) is { } first ? At(node, $"{selector} is already on line {first.StartLine}. Join them.") : null;

    private static string Selector(WebNode block) => block.Text[..Math.Max(0, block.Text.IndexOf('{', StringComparison.Ordinal))].Trim().ToLowerInvariant() switch { "from" => "0%", "to" => "100%", var other => other };
}
