using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>findDOMNode</c>, <c>isMounted</c>, string refs, <c>componentWillMount</c>, <c>componentWillReceiveProps</c>,
/// <c>componentWillUpdate</c>, <c>ReactDOM.render</c>, <c>hydrate</c> and <c>unmountComponentAtNode</c>.
/// </summary>
[LydiusRule(
    "typescript/old-react-api",
    FindingKind.Sast,
    "React API that is gone or going",
    Severity.Low,
    "findDOMNode, isMounted, string refs, componentWillMount, componentWillReceiveProps, componentWillUpdate, ReactDOM.render, hydrate and unmountComponentAtNode.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6788",
    Group = "React",
    IsCodeSmell = true)]
public sealed class OldReactApiRule() : TypeScriptNodeRule("call_expression", "method_definition", "jsx_attribute")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Kind switch
        {
            "call_expression" => Ts.Callee(node) is "ReactDOM.findDOMNode" or "this.isMounted" or "ReactDOM.render" or "ReactDOM.hydrate" or "ReactDOM.unmountComponentAtNode" or "React.createFactory" or "React.createClass" ? At(node, $"{Ts.Callee(node)} is gone from newer versions of React. Use refs, or createRoot from react-dom/client.") : null,
            "method_definition" => node.Field("name")?.Text is "componentWillMount" or "componentWillReceiveProps" or "componentWillUpdate" or "UNSAFE_componentWillMount" or "UNSAFE_componentWillReceiveProps" or "UNSAFE_componentWillUpdate" ? At(node.Field("name")!, "React calls this at the wrong time in concurrent mode. Use componentDidMount or getDerivedStateFromProps.") : null,
            _ => node.NamedChildren.FirstOrDefault()?.Text == "ref" && Jsx.ValueNode(node)?.Kind == "string" ? At(node, "String refs are gone from newer versions of React. Use createRef or useRef.") : null,
        };
}
