# Lydius.Analyzers.Web

The tree-sitter host for HTML and CSS rules (ADR 0047). `WebAnalyzer` parses each `.html`, `.htm` and `.css` file of
the workspace (skipping minified, bundled and generated files) and runs the `IHtmlRule`s and `ICssRule`s it is given;
CSS rules also run on the CSS of HTML `<style>` elements, with the HTML file's line numbers. The rules come from plugins
(ADR 0040), the built-in ones from `src/Lydius.Rules.Web`.

Rules see `WebSyntaxTree` and `WebNode`, not the tree-sitter binding. Node kinds are the
[html](https://github.com/tree-sitter/tree-sitter-html) and [css](https://github.com/tree-sitter/tree-sitter-css)
grammars'. `WebSyntaxTree.Elements` gives HTML elements with their attributes (`HtmlElement`), and tells template
bindings (`[src]`, `:src`) from attributes written in the markup.

Only the tree-sitter runtime and the grammars Lydius uses ship with the CLI: see `build/TreeSitter.targets`.
