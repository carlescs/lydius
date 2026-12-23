using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// JSX <c>&lt;video&gt;</c> and <c>&lt;audio&gt;</c> without <c>&lt;track kind="captions"&gt;</c> (muted ones are
/// left out).
/// </summary>
[LydiusRule(
    "typescript/media-without-captions",
    FindingKind.Sast,
    "Video without captions",
    Severity.Low,
    "JSX <video> and <audio> without <track kind=\"captions\"> (muted ones are left out).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4084",
    Group = "Accessibility",
    IsCodeSmell = true)]
public sealed class MediaWithoutCaptionsRule() : TypeScriptNodeRule("jsx_opening_element", "jsx_self_closing_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Jsx.Tag(node) is "video" or "audio" && !Jsx.Has(node, "muted") && !Jsx.Inside(node).Any(e => Jsx.Tag(e) == "track" || !Jsx.IsHtml(e)) && !Jsx.Children(node).Exists(c => c.Kind == "jsx_expression") ? At(node, "People who cannot hear it miss what is said. Add <track kind=\"captions\">.") : null;
}
