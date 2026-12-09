using Lydius.Plugins;

[assembly: LydiusPlugin(
    "lydius.web",
    "HTML and CSS rules",
    "tree-sitter-based checks for HTML pages and templates and CSS stylesheets: resources loaded over plain HTTP, third-party scripts and stylesheets without Subresource Integrity, links that open new tabs with window.opener, passwords sent in URLs, javascript: URLs, sandboxes that can escape, accessibility (images, form fields, buttons, links and frames without names, pages without a language or title, keyboard order, focusable elements hidden from screen readers, unknown ARIA roles and attributes, zoom, timed refreshes, moving text and locked text spacing); and in CSS, removed focus outlines, orientation locks, invalid colors and units, duplicate properties and empty rules.")]
