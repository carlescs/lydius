using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Template engines (<c>pug</c>, <c>ejs</c>, <c>handlebars</c>, <c>nunjucks</c>, lodash's <c>template</c>…) that
/// compile text built at run time: whoever controls part of it runs code on the server.
/// </summary>
[LydiusRule(
    "typescript/template-from-input",
    FindingKind.Sast,
    "Template built from input",
    Severity.High,
    "Template engines (pug, ejs, handlebars, nunjucks, lodash's template…) that compile text built at run time: whoever controls part of it runs code on the server.",
    HelpUri = "https://cwe.mitre.org/data/definitions/1336.html",
    Group = "Injection",
    IsSecurityHotspot = true)]
public sealed class TemplateFromInputRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("function") is { } callee && node.Tree.Resolve(callee) is { Module: "pug" or "ejs" or "handlebars" or "nunjucks" or "mustache" or "eta" or "hogan.js" or "lodash" or "underscore" or "doT" or "dot" } engine
            && (engine.Module is "lodash" or "underscore" ? engine.Name == "template" : engine.Name is "compile" or "render" or "renderString" or "template") && Ts.Args(node) is [var template, ..] && StringFlow.HowBuilt(template) is { } how)
        {
            return At(template, $"The template is built with {how}: whoever controls that part runs code on the server (CWE-1336). Pass values to a fixed template.");
        }

        return null;
    }
}
