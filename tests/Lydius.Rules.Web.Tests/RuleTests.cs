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

        ("html/javascript-url",
        [
            """<a href="javascript:alert(1)">Run</a>""",
            """<a href="  JavaScript:void(0)" (click)="open()">Open</a>""",
            """<iframe src="javascript:'<p>x</p>'"></iframe>""",
            """<form action="javascript:submit()"></form>""",
            "<a href=\"java\tscript:go()\">Go</a>",
        ]),

        ("html/password-in-get-form",
        [
            """<form action="/login"><input name="user"><input type="password" name="pass"></form>""",
            """<form action="/login" method="GET"><input type="PASSWORD" name="pass"></form>""",
            """<form><fieldset><input type="password" name="pin"></fieldset></form>""",
        ]),

        ("html/missing-label",
        [
            """<input type="text" name="q">""",
            """<input name="email">""",
            """<select name="country"><option>ES</option></select>""",
            """<textarea name="comment"></textarea>""",
            """<label for="other">Other</label><input id="name" type="text">""",
            """<input type="text" title="">""",
        ]),

        ("html/missing-frame-title",
        [
            """<iframe src="https://maps.example.com/embed"></iframe>""",
            """<iframe src="/widget" title=" "></iframe>""",
            """<IFRAME SRC="/ad"></IFRAME>""",
        ]),

        ("html/positive-tabindex",
        [
            """<div tabindex="1">First</div>""",
            """<button tabindex=5>Save</button>""",
            """<a href="/a" tabindex=" +2 ">A</a>""",
        ]),

        ("html/zoom-disabled",
        [
            """<meta name="viewport" content="width=device-width, initial-scale=1, user-scalable=no">""",
            """<meta name="viewport" content="width=device-width,user-scalable=0">""",
            """<meta name="Viewport" content="width=device-width, maximum-scale=1.0">""",
            """<meta name="viewport" content="width=device-width; maximum-scale=1.5">""",
        ]),

        ("html/ineffective-sandbox",
        [
            """<iframe src="/preview.html" sandbox="allow-scripts allow-same-origin"></iframe>""",
            """<iframe srcdoc="<p>x</p>" sandbox="allow-same-origin allow-forms allow-scripts" title="x"></iframe>""",
            """<iframe sandbox="ALLOW-SCRIPTS allow-same-origin" title="x"></iframe>""",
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
        ]),

        ("css/invalid-hex-color",
        [
            ".a { color: #12345; }",
            ".a { background: #fffffff; }",
            ".a { border: 1px solid #ABCDE; }",
            "<style>.a { color: #1234567; }</style>",
        ]),

        ("css/unknown-unit",
        [
            ".a { width: 10pxx; }",
            ".a { margin: 0 2rems; }",
            ".a { transition: opacity 1.5sec; }",
            "@media (min-width: 40remm) { .a { color: red; } }",
            "<style>.a { height: 50vhh; }</style>",
        ]),

        ("css/focus-outline-removed",
        [
            "a:focus { outline: none; }",
            "button:FOCUS { outline: 0; color: red; }",
            ".btn:focus, .btn:hover { outline: none !important; }",
            "input:focus { outline-style: none; }",
            "*:focus { outline: 2px solid blue; outline: none; }",
            ".a:focus, .a:hover { outline: none; } .b:focus-visible { outline: 2px solid; }",
            "<style>.menu > li:focus { outline: none; }</style>",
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

        // Other schemes, bound URLs, the word in other attributes
        ("html/javascript-url",
        [
            """<a href="https://example.com/javascript:guide">Guide</a>""",
            """<a href="/docs/javascript">JavaScript</a>""",
            """<a [href]="'javascript:' + code">Run</a>""",
            """<a href="#" (click)="run()">Run</a>""",
            """<button title="javascript:void(0)">x</button>""",
        ]),

        // POST, script-submitted forms, no password, bound method
        ("html/password-in-get-form",
        [
            """<form action="/login" method="post"><input type="password" name="pass"></form>""",
            """<form [formGroup]="form" (ngSubmit)="signIn()"><input type="password" formControlName="password"></form>""",
            """<form @submit.prevent="login"><input type="password" v-model="password"></form>""",
            """<form action="/search"><input type="search" name="q"></form>""",
            """<form [method]="method"><input type="password" name="pass"></form>""",
            """<input type="password" name="pass">""",
        ]),

        // Labels around, labels for, ARIA, title and placeholder; buttons, hidden fields, custom elements, bound ids
        ("html/missing-label",
        [
            """<label>Name <input type="text" name="name"></label>""",
            """<label for="name">Name</label><input id="name" type="text">""",
            """<input id="name" type="text"><label for="name">Name</label>""",
            """<input type="text" aria-label="Search">""",
            """<input type="text" [attr.aria-labelledby]="labelId">""",
            """<input type="text" placeholder="Search">""",
            """<input type="hidden" name="csrf">""",
            """<input type="submit" value="Send">""",
            """<input type="text" hidden>""",
            """<mat-form-field><mat-label>Name</mat-label><input matInput></mat-form-field>""",
            """<input [id]="id" type="text">""",
            """<input [type]="kind">""",
        ]),

        // title written or bound, ARIA names, hidden frames
        ("html/missing-frame-title",
        [
            """<iframe src="https://maps.example.com/embed" title="Map of the office"></iframe>""",
            """<iframe [src]="url" [title]="caption"></iframe>""",
            """<iframe src="/widget" aria-label="Weather"></iframe>""",
            """<iframe src="/pixel" aria-hidden="true"></iframe>""",
        ]),

        // 0, -1, bound and unparseable values
        ("html/positive-tabindex",
        [
            """<div tabindex="0">Focusable</div>""",
            """<div tabindex="-1">Programmatic</div>""",
            """<div [tabindex]="2">Bound</div>""",
            """<div [attr.tabindex]="index">Bound</div>""",
            """<div tabindex="{{ index }}">Interpolated</div>""",
        ]),

        // Zoom allowed, other meta elements
        ("html/zoom-disabled",
        [
            """<meta name="viewport" content="width=device-width, initial-scale=1">""",
            """<meta name="viewport" content="width=device-width, maximum-scale=5, user-scalable=yes">""",
            """<meta name="viewport" content="width=device-width, maximum-scale=2">""",
            """<meta name="description" content="user-scalable=no">""",
        ]),

        // One of the two tokens, other origins, bound src, no sandbox
        ("html/ineffective-sandbox",
        [
            """<iframe src="/preview.html" sandbox="allow-scripts" title="x"></iframe>""",
            """<iframe src="/preview.html" sandbox="allow-same-origin" title="x"></iframe>""",
            """<iframe src="https://widgets.example.com/embed" sandbox="allow-scripts allow-same-origin" title="x"></iframe>""",
            """<iframe [src]="url" sandbox="allow-scripts allow-same-origin" title="x"></iframe>""",
            """<iframe src="/preview.html" title="x"></iframe>""",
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
        ]),

        // 3, 4, 6 and 8 digits; id selectors
        ("css/invalid-hex-color",
        [
            ".a { color: #abc; }",
            ".a { color: #abcd; }",
            ".a { color: #aabbcc; }",
            ".a { color: #aabbccdd; }",
            "#abcde { color: red; }",
        ]),

        // Every kind of unit, in any case; percentages in keyframes; unitless numbers
        ("css/unknown-unit",
        [
            ".a { width: 10PX; margin: 1em 2rem 3vh 4vw; }",
            ".a { transform: rotate(45deg) rotate(0.5turn); transition: all 200ms 1s; }",
            ".a { grid-template-columns: 1fr 2fr; inline-size: 50cqi; block-size: 100dvh; }",
            "@media (min-resolution: 2dppx) { .a { line-height: 1.5; width: 3Q; } }",
            "@keyframes k { 50% { opacity: 0.5; } }",
            "li:nth-child(2n+1) { color: red; }",
        ]),

        // Another focus style, :focus-visible and :focus-within, mouse-only resets, other states
        ("css/focus-outline-removed",
        [
            "a:focus { outline: none; box-shadow: 0 0 0 3px blue; }",
            "a:focus { outline: none; border-color: blue; }",
            "a:focus { outline: none; outline: 2px solid blue; }",
            "a:focus-visible { outline: none; }",
            "a:focus:not(:focus-visible) { outline: none; }",
            ".menu:focus-within { outline: 0; }",
            "a:hover { outline: none; }",
            "a:focus { outline: 2px solid blue; }",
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
