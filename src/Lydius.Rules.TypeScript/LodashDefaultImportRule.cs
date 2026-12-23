using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>import _ from 'lodash'</c> brings all of it into the bundle.
/// </summary>
[LydiusRule(
    "typescript/lodash-default-import",
    FindingKind.Sast,
    "Whole utility library imported",
    Severity.Info,
    "import _ from 'lodash' brings all of it into the bundle.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8927",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LodashDefaultImportRule() : TypeScriptNodeRule("import_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("source") is { } source && TsSyntaxTree.StringValue(source) is "lodash" or "underscore" or "ramda" or "rxjs/Rx" && node.NamedChildren.FirstOrDefault(c => c.Kind == "import_clause")?.NamedChildren.Any(c => c.Kind is "identifier" or "namespace_import") == true ? At(node, "This brings the whole library into the bundle. Import the functions you use.") : null;
}
