namespace Lydius.Rules.Web.Tests;

/// <summary>Cases for the rules that cover the SonarQube rules Lydius lacked (ADR 0079).</summary>
public sealed partial class RuleTests
{
    private static readonly (string Rule, string[] Snippets)[] SonarQubePositives =
    [
        ("css/missing-generic-font",
        [
            "a { font-family: Arial; }",
            """a { font: 12px/1.5 "Open Sans", Arial; }""",
        ]),

        ("css/calc-spacing",
        [
            "a { width: calc(100%-10px); }",
            "a { width: calc(100% -10px); }",
        ]),

        ("css/invalid-gradient-direction",
        [
            "a { background: linear-gradient(top, #fff, #000); }",
        ]),

        ("css/unknown-property",
        [
            "a { colr: red; }",
        ]),

        ("css/important-in-keyframes",
        [
            "@keyframes a { from { top: 1px !important; } }",
        ]),

        ("css/shorthand-overrides",
        [
            "a { padding-left: 1px; padding: 2px; }",
        ]),

        ("css/unknown-pseudo-class",
        [
            "a:hoover { color: red; }",
        ]),

        ("css/unknown-pseudo-element",
        [
            "a::beforr { color: red; }",
        ]),

        ("css/unknown-media-feature",
        [
            "@media (min-widht: 100px) { a { color: red; } }",
        ]),

        ("css/unknown-at-rule",
        [
            "@meida print { a { color: red; } }",
        ]),

        ("css/line-comment",
        [
            "a { \n // color\n color: red; }",
        ]),

        ("css/unknown-element-selector",
        [
            "buton { color: red; }",
        ]),

        ("css/unknown-annotation",
        [
            "a { color: red !importnt; }",
        ]),

        ("css/custom-property-without-var",
        [
            "a { color: --main; }",
        ]),

        ("css/misplaced-declaration",
        [
            "@media print { color: red; }",
        ]),

        ("css/unknown-descriptor",
        [
            "@font-face { font-family: a; src: url(b.woff); color: red; }",
        ]),

        ("css/duplicate-keyframe",
        [
            "@keyframes a { 0% { top: 0; } from { left: 0; } to { top: 1px; } }",
        ]),

        ("css/unmatchable-nth",
        [
            "li:nth-child(0) { color: red; }",
            "li:nth-child(-2n) { color: red; }",
        ]),

        ("css/invalid-descriptor-value",
        [
            "@font-face { font-family: a; src: url(b.woff); font-display: always; }",
        ]),

        ("css/nesting-without-parent",
        [
            "& .a { color: red; }",
        ]),

        ("css/invalid-at-rule-prelude",
        [
            """@property main { syntax: "*"; inherits: false; }""",
        ]),

        ("css/late-import",
        [
            """a { color: red; } @import "b.css";""",
        ]),

        ("css/invalid-keyword",
        [
            "a { position: abslute; }",
        ]),

        ("css/invalid-grid-areas",
        [
            """a { grid-template-areas: "b c" "d"; }""",
            """a { grid-template-areas: "b c" "c b"; }""",
        ]),

        ("css/unknown-function",
        [
            "a { width: calk(1px + 2px); }",
        ]),

        ("css/irregular-whitespace",
        [
            "a {\u00a0color: red; }",
        ]),

        ("css/invalid-media-value",
        [
            "@media (min-width: 100) { a { color: red; } }",
            "@media (orientation: horizontal) { a { color: red; } }",
        ]),

        ("css/extra-semicolon",
        [
            "a { color: red;; }",
        ]),

        ("css/duplicate-import",
        [
            """@import "a.css"; @import "a.css";""",
        ]),

        ("css/commented-out-code",
        [
            "a { /* color: red; */ width: 1px; }",
        ]),

        ("css/deprecated-feature",
        [
            "a { grid-gap: 1px; }",
        ]),

        ("css/duplicate-font",
        [
            """a { font-family: Arial, "Arial", sans-serif; }""",
        ]),

        ("css/empty-comment",
        [
            "a { /* */ color: red; }",
        ]),

        ("css/specificity-order",
        [
            ".a b { color: red; } b { color: blue; }",
        ]),

        ("css/duplicate-selector",
        [
            ".a { color: red; } .b { color: red; } .a { width: 1px; }",
        ]),

        ("css/empty-file",
        [
            "/* nothing yet */",
        ]),

        ("css/low-contrast",
        [
            "a { color: #999; background-color: #fff; }",
        ]),

        ("css/prefixed-at-rule",
        [
            "@-webkit-keyframes a { from { top: 0; } }",
        ]),

        ("css/redundant-nesting",
        [
            ".a { & { color: red; } }",
        ]),

        ("css/important",
        [
            "a { color: red !important; }",
        ]),

        ("css/motion-without-preference",
        [
            "@keyframes a { from { transform: translateX(0); } to { transform: translateX(9px); } }",
        ]),

        ("css/missing-font-display",
        [
            "@font-face { font-family: a; src: url(b.woff2); }",
        ]),

        ("css/transition-all",
        [
            "a { transition: all 1s; }",
        ]),

        ("html/missing-doctype",
        [
            """<html lang="en"><head><title>a</title></head></html>""",
        ]),

        ("html/image-without-size",
        [
            """<img src="a.png" alt="b">""",
        ]),

        ("html/list-item-outside-list",
        [
            "<div><li>a</li></div>",
        ]),

        ("html/mouse-without-keyboard",
        [
            """<a href="/b" onmouseover="a()">c</a>""",
        ]),

        ("html/nested-script",
        [
            "<script> a(); \n <script> b(); </script>",
        ]),

        ("html/table-without-headers",
        [
            "<table><tr><td>a</td></tr><tr><td>b</td></tr></table>",
        ]),

        ("html/layout-table-with-headers",
        [
            """<table role="presentation"><tr><th>a</th></tr></table>""",
        ]),

        ("html/missing-header-reference",
        [
            """<table><tr><th id="a">a</th></tr><tr><td headers="b">c</td></tr></table>""",
        ]),

        ("html/duplicate-id",
        [
            """<html lang="en"><body><p id="a">b</p><p id="a">c</p></body></html>""",
        ]),

        ("html/aria-role-attribute",
        [
            """<div aria-role="button" tabindex="0">a</div>""",
        ]),

        ("html/misplaced-legend",
        [
            "<fieldset><div><legend>a</legend></div></fieldset>",
        ]),

        ("html/header-without-scope",
        [
            "<table><tr><th>a</th></tr></table>",
        ]),

        ("html/unclosed-element",
        [
            "<div><span>a</div>",
        ]),

        ("html/obsolete-element",
        [
            "<center>a</center>",
        ]),

        ("html/obsolete-attribute",
        [
            """<table bgcolor="red"><tr><th>a</th></tr></table>""",
        ]),

        ("html/commented-out-code",
        [
            """<!-- <p class="a">b</p> --><p>c</p>""",
        ]),

        ("html/file-too-long",
        [
            "<p>a</p>" + string.Concat(Enumerable.Repeat("\n", 1100)) + "",
        ]),

        ("html/inline-style",
        [
            """<p style="color: red">a</p>""",
        ]),

        ("html/link-as-button",
        [
            """<a href="#" onclick="a()">b</a>""",
        ]),

        ("html/ambiguous-link",
        [
            """<a href="/a">More</a><a href="/b">More</a>""",
        ]),

        ("html/inline-script-too-long",
        [
            "<script>a();" + string.Concat(Enumerable.Repeat("\n", 1100)) + "b();</script>",
        ]),

        ("html/missing-favicon",
        [
            """<html lang="en"><head><title>a</title></head></html>""",
        ]),

        ("html/todo-comment",
        [
            "<!-- TODO: more --><p>a</p>",
        ]),

        ("html/media-without-captions",
        [
            """<video src="a.mp4"></video>""",
        ]),

        ("html/unnamed-landmark",
        [
            """<nav><a href="/a">b</a></nav><nav aria-label="Pages"><a href="/c">d</a></nav>""",
        ]),

        ("html/object-without-content",
        [
            """<object data="a.pdf"></object>""",
        ]),

        ("html/invalid-aria-value",
        [
            """<p aria-hidden="yes">a</p>""",
        ]),

        ("html/missing-aria-property",
        [
            """<div role="checkbox" tabindex="0">a</div>""",
        ]),

        ("html/unsupported-aria-property",
        [
            """<a href="/b" aria-checked="true">c</a>""",
        ]),

        ("html/prefer-native-element",
        [
            """<div role="button" tabindex="0">a</div>""",
        ]),

        ("html/redundant-role",
        [
            """<nav role="navigation"><a href="/a">b</a></nav>""",
        ]),

        ("html/aria-activedescendant-not-focusable",
        [
            """<div role="listbox" aria-activedescendant="a"></div>""",
        ]),

        ("html/invalid-autocomplete",
        [
            """<input aria-label="a" autocomplete="e-mail">""",
        ]),

        ("html/interactive-role-on-structure",
        [
            """<h2 role="button" tabindex="0">a</h2>""",
        ]),

        ("html/tabindex-on-static-element",
        [
            """<p tabindex="0">a</p>""",
        ]),

        ("html/access-key",
        [
            """<button type="button" accesskey="s">a</button>""",
        ]),

        ("html/click-without-key",
        [
            """<div onclick="a()">b</div>""",
            """<span (click)="a()">b</span>""",
        ]),

        ("html/empty-heading",
        [
            "<h2></h2>",
        ]),

        ("html/redundant-alt",
        [
            """<img src="a.png" alt="Photo of a cat">""",
        ]),

        ("html/role-without-focus",
        [
            """<div role="button" onclick="a()">b</div>""",
        ]),

        ("html/label-without-control",
        [
            "<label>a</label><input>",
        ]),

        ("html/label-not-in-name",
        [
            """<button type="button" aria-label="Submit the form">Send</button>""",
        ]),

        ("html/autoplay",
        [
            """<audio src="a.mp3" autoplay></audio>""",
        ]),

        ("html/srcset-without-descriptor",
        [
            """<img alt="" src="a.png" srcset="a.png, b.png, c.png 2x">""",
        ]),

        ("html/form-method",
        [
            """<form action="/a"><button>b</button></form>""",
        ]),

        ("html/autofocus",
        [
            """<input aria-label="a" autofocus>""",
        ]),

        ("html/scope-on-cell",
        [
            """<table><tr><td scope="row">a</td></tr></table>""",
        ]),

        ("html/auto-escape-disabled",
        [
            "<p>{{ comment|safe }}</p>",
            "<p>{{{ comment }}}</p>",
        ]),

        ("html/weak-csp",
        [
            """<meta http-equiv="Content-Security-Policy" content="script-src 'self' 'unsafe-eval'">""",
        ]),

        ("html/webview-without-protection",
        [
            """<webview src="https://a.example" disablewebsecurity></webview>""",
        ]),
    ];

    private static readonly (string Rule, string[] Snippets)[] SonarQubeNearMisses =
    [
        ("css/missing-generic-font",
        [
            """a { font-family: Arial, sans-serif; } b { font-family: var(--font); } @font-face { font-family: X; src: url(a.woff); } i { font-family: "My Icons"; } u { font: inherit; }""",
        ]),

        ("css/calc-spacing",
        [
            "a { width: calc(100% - 10px); height: calc(-1 * var(--a-1)); margin: calc(1e-3 * 1px) max(1px, -2px); }",
        ]),

        ("css/invalid-gradient-direction",
        [
            "a { background: linear-gradient(to top, #fff, #000); color: red; } b { background: -webkit-linear-gradient(top, #fff, #000); }",
        ]),

        ("css/unknown-property",
        [
            "a { color: red; -webkit-foo: b; --own: c; } @font-face { font-family: a; src: url(b); ascent-override: 1%; }",
        ]),

        ("css/important-in-keyframes",
        [
            "@keyframes a { from { top: 1px; } } b { top: 1px !important; }",
        ]),

        ("css/shorthand-overrides",
        [
            "a { padding: 2px; padding-left: 1px; } b { padding-left: 1px !important; padding: 2px; }",
        ]),

        ("css/unknown-pseudo-class",
        [
            "a:hover, a:-moz-focusring, ::-webkit-scrollbar-button:vertical { color: red; } li:nth-child(2) { color: red; }",
        ]),

        ("css/unknown-pseudo-element",
        [
            "a::before { color: red; } b::-webkit-scrollbar { color: red; } :host ::ng-deep c { color: red; }",
        ]),

        ("css/unknown-media-feature",
        [
            "@media (min-width: 100px) and (prefers-color-scheme: dark) and (-webkit-min-device-pixel-ratio: 2) { a { color: red; } }",
        ]),

        ("css/unknown-at-rule",
        [
            "@layer base { a { color: red; } } @-ms-viewport { width: 1px; } @tailwind base;",
        ]),

        ("css/line-comment",
        [
            "a { /* // color */ background: url(//a.b/c.png); }",
        ]),

        ("css/unknown-element-selector",
        [
            "button, my-button, a::before, svg circle { color: red; } @keyframes b { from { top: 0; } }",
        ]),

        ("css/unknown-annotation",
        [
            "a { color: red !important; width: 1px ! important; }",
        ]),

        ("css/custom-property-without-var",
        [
            "a { color: var(--main); transition: --main 1s; --b: --c; }",
        ]),

        ("css/misplaced-declaration",
        [
            "@media print { a { color: red; } } a { @media print { color: red; } }",
        ]),

        ("css/unknown-descriptor",
        [
            "@font-face { font-family: a; src: url(b.woff); font-display: swap; }",
        ]),

        ("css/duplicate-keyframe",
        [
            "@keyframes a { 0% { top: 0; } 50% { top: 2px; } to { top: 1px; } }",
        ]),

        ("css/unmatchable-nth",
        [
            "li:nth-child(1), li:nth-child(2n), li:nth-child(-n + 3), li:nth-child(odd) { color: red; }",
        ]),

        ("css/invalid-descriptor-value",
        [
            "@font-face { font-family: a; src: url(b.woff); font-display: swap; }",
        ]),

        ("css/nesting-without-parent",
        [
            ".b { & .a { color: red; } } @scope (.c) { & d { color: red; } }",
        ]),

        ("css/invalid-at-rule-prelude",
        [
            """@property --main { syntax: "*"; inherits: false; } @layer a, b; @layer a { b { color: red; } }""",
        ]),

        ("css/late-import",
        [
            """@charset "utf-8"; @layer a; @import "b.css"; a { color: red; }""",
        ]),

        ("css/invalid-keyword",
        [
            "a { position: absolute; display: -webkit-box; float: inherit; text-align: var(--a); }",
        ]),

        ("css/invalid-grid-areas",
        [
            """a { grid-template-areas: "b b" "c d" ". d"; }""",
        ]),

        ("css/unknown-function",
        [
            "a { width: calc(1px + 2px); color: --own(1); background: -webkit-gradient(linear, 0, 1); }",
        ]),

        ("css/irregular-whitespace",
        [
            """a { color: red; content: " "; }""",
        ]),

        ("css/invalid-media-value",
        [
            "@media (min-width: 100px) and (orientation: portrait) and (min-width: 0) { a { color: red; } }",
        ]),

        ("css/extra-semicolon",
        [
            "a { color: red; width: 1px; /* ; */ }",
        ]),

        ("css/duplicate-import",
        [
            """@import "a.css"; @import "b.css"; @import "a.css" print;""",
        ]),

        ("css/commented-out-code",
        [
            "a { /* the red: is for errors */ width: 1px; }",
        ]),

        ("css/deprecated-feature",
        [
            "a { gap: 1px; } b { page-break-after: always; break-after: page; }",
        ]),

        ("css/duplicate-font",
        [
            "a { font-family: Arial, Verdana, sans-serif; } b { font-family: monospace, monospace; }",
        ]),

        ("css/empty-comment",
        [
            "a { /* why */ color: red; } /**********/",
        ]),

        ("css/specificity-order",
        [
            "b { color: blue; } .a b { color: red; } .c i { color: red; } i { width: 1px; }",
        ]),

        ("css/duplicate-selector",
        [
            ".a { color: red; } .b { color: red; } @media print { .a { color: black; } }",
        ]),

        ("css/empty-file",
        [
            "a { color: red; }",
        ]),

        ("css/low-contrast",
        [
            "a { color: #333; background-color: #fff; } b { color: #888; background: white; font-size: 32px; }",
        ]),

        ("css/prefixed-at-rule",
        [
            "@keyframes a { from { top: 0; } }",
        ]),

        ("css/redundant-nesting",
        [
            ".a { &:hover { color: red; } }",
        ]),

        ("css/important",
        [
            "a { color: red; }",
        ]),

        ("css/motion-without-preference",
        [
            "@keyframes a { from { opacity: 0; } } @keyframes b { from { opacity: 1; } }",
        ]),

        ("css/missing-font-display",
        [
            """@font-face { font-family: a; src: url(b.woff2); font-display: swap; } @font-face { font-family: c; src: local("d"); }""",
        ]),

        ("css/transition-all",
        [
            "a { transition: color 1s; }",
        ]),

        ("html/missing-doctype",
        [
            """<!doctype html><html lang="en"><head><title>a</title></head></html>""",
        ]),

        ("html/image-without-size",
        [
            """<img src="a.png" alt="b" width="10" height="20">""",
        ]),

        ("html/list-item-outside-list",
        [
            "<ul><li>a</li></ul><dl><div><dt>a</dt><dd>b</dd></div></dl><li>c</li><my-list><li>d</li></my-list>",
        ]),

        ("html/mouse-without-keyboard",
        [
            """<a href="/b" onmouseover="a()" onfocus="a()">c</a><a href="/b" (mouseover)="a()" (focus)="a()">c</a>""",
        ]),

        ("html/nested-script",
        [
            """<script> a(); </script><script> b("<script>"); </script>""",
        ]),

        ("html/table-without-headers",
        [
            """<table><tr><th>a</th></tr><tr><td>b</td></tr></table><table role="presentation"><tr><td>a</td></tr><tr><td>b</td></tr></table>""",
        ]),

        ("html/layout-table-with-headers",
        [
            """<table role="presentation"><tr><td>a</td></tr></table><table><tr><th>a</th></tr></table>""",
        ]),

        ("html/missing-header-reference",
        [
            """<table><tr><th id="a">a</th></tr><tr><td headers="a">c</td></tr></table>""",
        ]),

        ("html/duplicate-id",
        [
            """<html lang="en"><body><p id="a">b</p><p id="c">c</p></body></html>""",
            """<p id="a">b</p><p id="a">c</p>""",
        ]),

        ("html/aria-role-attribute",
        [
            """<div role="note">a</div>""",
        ]),

        ("html/misplaced-legend",
        [
            "<fieldset><legend>a</legend></fieldset>",
        ]),

        ("html/header-without-scope",
        [
            """<table><tr><th scope="col">a</th></tr></table>""",
        ]),

        ("html/unclosed-element",
        [
            "<div><span>a</span><p>b<br></div>",
        ]),

        ("html/obsolete-element",
        [
            "<p>a</p><svg><font></font></svg>",
        ]),

        ("html/obsolete-attribute",
        [
            """<table class="red"><tr><th>a</th></tr></table><my-box align="left"></my-box>""",
        ]),

        ("html/commented-out-code",
        [
            "<!-- The <p> below --><!--[if IE]> <p>b</p> <![endif]--><p>c</p>",
        ]),

        ("html/file-too-long",
        [
            "<p>a</p>",
        ]),

        ("html/inline-style",
        [
            """<p class="red" [style.color]="b">a</p>""",
        ]),

        ("html/link-as-button",
        [
            """<a href="#top">b</a><button type="button" onclick="a()">b</button>""",
        ]),

        ("html/ambiguous-link",
        [
            """<a href="/a">More on a</a><a href="/b">More on b</a><a href="/a">More on a</a>""",
        ]),

        ("html/inline-script-too-long",
        [
            "<script>a();</script>",
        ]),

        ("html/missing-favicon",
        [
            """<html lang="en"><head><title>a</title><link rel="icon" href="a.svg"></head></html>""",
        ]),

        ("html/todo-comment",
        [
            "<!-- done --><p>a</p>",
        ]),

        ("html/media-without-captions",
        [
            """<video src="a.mp4"><track kind="captions" src="a.vtt"></video><video src="b.mp4" muted></video>""",
        ]),

        ("html/unnamed-landmark",
        [
            """<nav><a href="/a">b</a></nav><aside>c</aside>""",
        ]),

        ("html/object-without-content",
        [
            """<object data="a.pdf"><a href="a.pdf">The report</a></object>""",
        ]),

        ("html/invalid-aria-value",
        [
            """<p aria-hidden="true">a</p><p [aria-hidden]="b" aria-label="c">a</p>""",
        ]),

        ("html/missing-aria-property",
        [
            """<div role="checkbox" tabindex="0" aria-checked="false">a</div><input type="checkbox" role="switch" aria-label="b"><div role="switch" tabindex="0" [attr.aria-checked]="c">a</div>""",
        ]),

        ("html/unsupported-aria-property",
        [
            """<div role="tab" aria-selected="true" tabindex="0">c</div><button type="button" aria-pressed="true">d</button>""",
        ]),

        ("html/prefer-native-element",
        [
            """<button type="button">a</button><div role="tab" tabindex="0">b</div>""",
        ]),

        ("html/redundant-role",
        [
            """<nav><a href="/a">b</a></nav><ul role="list"><li>c</li></ul>""",
        ]),

        ("html/aria-activedescendant-not-focusable",
        [
            """<div role="listbox" tabindex="0" aria-activedescendant="a"></div><input aria-label="b" aria-activedescendant="a">""",
        ]),

        ("html/invalid-autocomplete",
        [
            """<input aria-label="a" autocomplete="email"><input aria-label="a" autocomplete="shipping street-address">""",
        ]),

        ("html/interactive-role-on-structure",
        [
            """<h2><button type="button">a</button></h2><a href="/b" role="button">c</a>""",
        ]),

        ("html/tabindex-on-static-element",
        [
            """<div tabindex="0" role="region" aria-label="b">a</div><p tabindex="-1">c</p><div tabindex="0" (keydown)="d()">a</div>""",
        ]),

        ("html/access-key",
        [
            """<button type="button">a</button>""",
        ]),

        ("html/click-without-key",
        [
            """<button type="button" (click)="a()">b</button><div role="button" tabindex="0" (click)="a()">b</div><div (click)="$event.stopPropagation()">b</div>""",
        ]),

        ("html/empty-heading",
        [
            """<h2>a</h2><h2>{{ b }}</h2><h2 [innerHTML]="c"></h2>""",
        ]),

        ("html/redundant-alt",
        [
            """<img src="a.png" alt="A cat"><img src="b.png" alt="Image settings">""",
        ]),

        ("html/role-without-focus",
        [
            """<div role="button" tabindex="0" onclick="a()">b</div><li role="option" (click)="a()">b</li>""",
        ]),

        ("html/label-without-control",
        [
            """<label for="b">a</label><input id="b"><label>c <input></label><label [for]="d">e</label>""",
        ]),

        ("html/label-not-in-name",
        [
            """<button type="button" aria-label="Send the form">Send</button><button type="button" aria-label="Close">×</button>""",
        ]),

        ("html/autoplay",
        [
            """<video src="a.mp4" autoplay muted></video><audio src="a.mp3" controls></audio>""",
        ]),

        ("html/srcset-without-descriptor",
        [
            """<img alt="" src="a.png" srcset="a.png, b.png 2x"><img alt="" src="a.png" srcset="b.png 480w, c.png 960w">""",
        ]),

        ("html/form-method",
        [
            """<form action="/a" method="post"><button>b</button></form><form (submit)="c()"><button>b</button></form>""",
        ]),

        ("html/autofocus",
        [
            """<input aria-label="a"><dialog><input aria-label="a" autofocus></dialog>""",
        ]),

        ("html/scope-on-cell",
        [
            """<table><tr><th scope="row">a</th></tr></table>""",
        ]),

        ("html/auto-escape-disabled",
        [
            "<p>{{ comment }}</p><p>{{ comment|escape }}</p>",
        ]),

        ("html/weak-csp",
        [
            """<meta http-equiv="Content-Security-Policy" content="default-src 'self'; style-src 'unsafe-inline'">""",
        ]),

        ("html/webview-without-protection",
        [
            """<webview src="https://a.example" webpreferences="sandbox=yes"></webview>""",
        ]),
    ];
}
