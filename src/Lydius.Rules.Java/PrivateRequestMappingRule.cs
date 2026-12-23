using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Spring calls it on its proxy, on which the injected fields are <c>null</c>.
/// </summary>
[LydiusRule(
    "java/private-request-mapping",
    FindingKind.Sast,
    "Private method with a request mapping",
    Severity.Medium,
    "Spring calls it on its proxy, on which the injected fields are null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3751",
    Group = "Spring")]
public sealed class PrivateRequestMappingRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Has(node, "private") && J.Annotation(node, "RequestMapping", "GetMapping", "PostMapping", "PutMapping", "DeleteMapping", "PatchMapping") is not null ? At(node.Field("name")!, "With a proxy the injected fields are null here. Make it public.") : null;
}
