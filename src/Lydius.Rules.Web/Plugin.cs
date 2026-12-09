using Lydius.Plugins;

[assembly: LydiusPlugin(
    "lydius.web",
    "HTML and CSS rules",
    "tree-sitter-based checks for HTML pages and templates and CSS stylesheets: resources loaded over plain HTTP, third-party scripts and stylesheets without Subresource Integrity, links that open new tabs with window.opener, images without text alternatives, pages without a language, and duplicate properties and empty rules in CSS.")]
