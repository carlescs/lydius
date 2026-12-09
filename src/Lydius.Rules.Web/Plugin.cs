using Lydius.Plugins;

[assembly: LydiusPlugin(
    "lydius.web",
    "HTML and CSS rules",
    "tree-sitter-based checks for HTML pages and templates and CSS stylesheets: resources loaded over plain HTTP, third-party scripts and stylesheets without Subresource Integrity, links that open new tabs with window.opener, passwords sent in URLs, javascript: URLs, sandboxes that can escape, images, form fields and frames without accessible names, pages without a language, keyboard order and zoom; and in CSS, removed focus outlines, invalid colors and units, duplicate properties and empty rules.")]
