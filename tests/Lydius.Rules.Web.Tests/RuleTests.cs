using Lydius.Analyzers.Web;
using Lydius.Analyzers.Web.Rules;
using Lydius.Analyzers.Web.Syntax;
using Lydius.Core.Findings;

namespace Lydius.Rules.Web.Tests;

/// <summary>Each rule on small HTML and CSS snippets: <c>css/</c> rules on CSS, <c>html/</c> rules on HTML.</summary>
public sealed class RuleTests
{
    public static TheoryData<string, string> Positives => Cases(
        ("html/cleartext-url",
        [
            """<script src="http://cdn.example.com/app.js"></script>""",
            """<link rel="stylesheet" href="http://cdn.example.com/site.css">""",
            """<iframe src="HTTP://widgets.example.com/embed"></iframe>""",
            """<form action="http://example.com/login" method="post"><input name="user"></form>""",
            """<button formaction="http://example.com/save">Save</button>""",
            """<img src="http://images.example.com/logo.png" alt="Logo">""",
            """<object data="http://example.com/movie.swf"></object>""",
            """<video poster="http://example.com/poster.jpg"></video>""",
        ]),

        ("html/missing-integrity",
        [
            """<script src="https://cdn.jsdelivr.net/npm/lodash@4/lodash.min.js"></script>""",
            """<script src="//code.jquery.com/jquery-3.7.1.min.js"></script>""",
            """<link rel="stylesheet" href="https://cdn.example.com/bootstrap.css">""",
            """<link rel="modulepreload" href="https://esm.sh/preact">""",
            """<link rel="preload" as="script" href="https://cdn.example.com/a.js">""",
        ]),

        ("html/missing-noopener",
        [
            """<a href="https://example.com" target="_blank">Example</a>""",
            """<a href="//example.com" target="_BLANK" rel="nofollow">Example</a>""",
            """<area shape="rect" coords="0,0,1,1" href="https://example.com" target=_blank>""",
            """<form action="https://example.com/search" target="_blank"></form>""",
        ]),

        ("html/missing-alt",
        [
            """<img src="logo.png">""",
            """<img src="logo.png" />""",
            """<IMG SRC="logo.png" title="Logo">""",
            """<input type="image" src="go.png">""",
            """<img [src]="user.avatar" (error)="hide()">""",
        ]),

        ("html/missing-lang",
        [
            "<!DOCTYPE html><html><head><title>x</title></head><body></body></html>",
            """<html class="no-js"><body></body></html>""",
            """<html lang=""><body></body></html>""",
        ]),

        ("css/cleartext-url",
        [
            """@import url("http://fonts.example.com/font.css");""",
            """@import 'http://cdn.example.com/reset.css';""",
            "body { background: url(http://images.example.com/bg.png) no-repeat; }",
            """@font-face { font-family: X; src: url('http://fonts.example.com/x.woff2'); }""",
            """<style>.hero { background-image: url("http://example.com/hero.jpg"); }</style>""",
        ]),

        ("css/duplicate-property",
        [
            ".a { color: red; margin: 0; color: blue; }",
            ".a { color: red; color: red; }",
            ".a { Color: red; padding: 0; color: red; }",
            "@media (min-width: 40rem) { .nav { display: flex; gap: 1rem; display: grid; } }",
            "<style>p { margin: 0; padding: 0; margin: 1rem; }</style>",
        ]),

        ("css/empty-rule",
        [
            ".unused {}",
            ".unused {\n}",
            "a:hover { }",
            "@media print {}",
            "<style>.x {}</style>",
        ]));

    public static TheoryData<string, string> NearMisses => Cases(
        // HTTPS, relative URLs, links (navigation), this machine, and bindings
        ("html/cleartext-url",
        [
            """<script src="https://cdn.example.com/app.js"></script>""",
            """<script src="/js/app.js"></script>""",
            """<a href="http://example.com">An old site</a>""",
            """<link rel="canonical" href="http://example.com/page">""",
            """<script src="http://localhost:3000/dev.js"></script>""",
            """<form action="http://127.0.0.1:8080/login"></form>""",
            """<img [src]="'http://example.com/' + name" alt="x">""",
        ]),

        // With integrity, the site's own files, Google Fonts, bound integrity, and links that load nothing
        ("html/missing-integrity",
        [
            """<script src="https://cdn.example.com/a.js" integrity="sha384-abc" crossorigin="anonymous"></script>""",
            """<script src="/js/app.js"></script>""",
            """<script src="js/app.js"></script>""",
            """<script>console.log('inline');</script>""",
            """<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Inter">""",
            """<link rel="stylesheet" href="https://cdn.example.com/a.css" [integrity]="hash">""",
            """<link rel="preconnect" href="https://cdn.example.com">""",
            """<link rel="icon" href="https://cdn.example.com/favicon.ico">""",
        ]),

        // noopener or noreferrer, relative URLs, other targets, bound rel
        ("html/missing-noopener",
        [
            """<a href="https://example.com" target="_blank" rel="noopener">Example</a>""",
            """<a href="https://example.com" target="_blank" rel="external noreferrer">Example</a>""",
            """<a href="/docs" target="_blank">Docs</a>""",
            """<a href="https://example.com" target="_self">Example</a>""",
            """<a href="https://example.com">Example</a>""",
            """<a [href]="url" target="_blank">Example</a>""",
            """<a href="https://example.com" target="_blank" [rel]="rel">Example</a>""",
        ]),

        // alt written, empty or bound; hidden images; other inputs
        ("html/missing-alt",
        [
            """<img src="logo.png" alt="Lydius">""",
            """<img src="divider.png" alt="">""",
            """<img [src]="user.avatar" [alt]="user.name">""",
            """<img [src]="user.avatar" [attr.alt]="user.name">""",
            """<img :src="avatar" :alt="name">""",
            """<img src="divider.png" aria-hidden="true">""",
            """<img src="divider.png" role="presentation">""",
            """<input type="text" name="q">""",
        ]),

        // lang written or bound; templates without <html>
        ("html/missing-lang",
        [
            """<!DOCTYPE html><html lang="en"><body></body></html>""",
            """<html LANG="ca"><body></body></html>""",
            """<html [lang]="locale"><body></body></html>""",
            """<div class="card"><p>Template</p></div>""",
        ]),

        // HTTPS, relative URLs, data URIs, this machine
        ("css/cleartext-url",
        [
            """@import url("https://fonts.example.com/font.css");""",
            "@import 'reset.css';",
            "body { background: url(/images/bg.png); }",
            "body { background: url(data:image/png;base64,iVBORw0KGgo=); }",
            ".dev { background: url(http://localhost:4200/bg.png); }",
            """<style>.hero { background-image: url("https://example.com/hero.jpg"); }</style>""",
        ]),

        // Fallbacks, different rules, nested blocks
        ("css/duplicate-property",
        [
            ".a { display: -webkit-box; display: flex; }",
            ".a { width: 100%; width: calc(100% - 1rem); }",
            ".a { color: red; } .b { color: blue; }",
            ".a { margin: 0; margin-top: 1rem; }",
            "@media print { .a { color: black; } } .a { color: red; }",
            ".a { --gap: 1rem; --Gap: 2rem; }",
        ]),

        // Blocks with something in them, comments included
        ("css/empty-rule",
        [
            ".a { color: red; }",
            ".a { /* filled in by the theme */ }",
            "@media print { .a { color: black; } }",
            "<style>.x { margin: 0; }</style>",
        ]));

    [Theory]
    [MemberData(nameof(Positives))]
    public void Finds(string ruleId, string code) => Assert.Contains(ruleId, Analyze(code).Select(f => f.RuleId));

    [Theory]
    [MemberData(nameof(NearMisses))]
    public void Ignores(string ruleId, string code) => Assert.DoesNotContain(ruleId, Analyze(code).Select(f => f.RuleId));

    [Fact]
    public void Every_rule_has_positive_and_negative_cases()
    {
        var rules = TestRules.Html.Select(r => r.Id).Concat(TestRules.Css.Select(r => r.Id)).ToHashSet();

        Assert.Equal(rules, Positives.Select(row => row.Data.Item1).ToHashSet());
        Assert.Equal(rules, NearMisses.Select(row => row.Data.Item1).ToHashSet());
    }

    [Theory]
    [InlineData("""<script src="http://cdn.example.com/a.js" integrity="sha384-x"></script>""", Severity.Medium)]
    [InlineData("""<img src="http://example.com/a.png" alt="A">""", Severity.Low)]
    [InlineData("""<style>@import "http://example.com/a.css";</style>""", Severity.Medium)]
    [InlineData("""<style>a { background: url(http://example.com/a.png) }</style>""", Severity.Low)]
    public void Active_content_over_http_is_medium_and_media_low(string code, Severity severity) =>
        Assert.Equal(severity, Assert.Single(Analyze(code)).Severity);

    [Fact]
    public void Css_in_a_style_element_is_reported_on_the_html_files_lines()
    {
        var finding = Assert.Single(Analyze("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<style>\n  .a {\n    color: red;\n    margin: 0;\n    color: blue;\n  }\n</style>"));

        Assert.Equal(("css/duplicate-property", 8), (finding.RuleId, finding.Location.StartLine ?? 0));
    }

    /// <summary>Snippets with a tag are HTML (so CSS rules also see their <c>&lt;style&gt;</c> elements); the others CSS.</summary>
    private static List<Finding> Analyze(string code)
    {
        var language = code.TrimStart().StartsWith('<') ? WebLanguage.Html : WebLanguage.Css;
        return new WebAnalyzer(TestRules.Html, TestRules.Css).Analyze("page" + (language == WebLanguage.Html ? ".html" : ".css"), code, language, TestContext.Current.CancellationToken);
    }

    /// <summary>One row per code snippet, for each rule.</summary>
    private static TheoryData<string, string> Cases(params (string Rule, string[] Snippets)[] rules)
    {
        var data = new TheoryData<string, string>();
        foreach (var (rule, snippets) in rules)
        {
            foreach (var snippet in snippets)
            {
                data.Add(rule, snippet);
            }
        }

        return data;
    }
}
