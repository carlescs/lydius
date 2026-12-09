# HTML and CSS fixture

A small site with one or more problems per rule of the `lydius.web` plugin, used by `tests/Lydius.Analyzers.Web.Tests`.
The repository's own scan excludes `tests/fixtures/**`.

| File | Line | Rule | Severity |
| --- | --- | --- | --- |
| `css/site.css` | 1 | `css/cleartext-url` | Medium |
| `css/site.css` | 9 | `css/cleartext-url` | Low |
| `css/site.css` | 14 | `css/empty-rule` | Low |
| `css/site.css` | 19 | `css/duplicate-property` | Low |
| `index.html` | 2 | `html/missing-lang` | Low |
| `index.html` | 6 | `html/cleartext-url` | Medium |
| `index.html` | 6 | `html/missing-integrity` | Medium |
| `index.html` | 7 | `html/missing-integrity` | Medium |
| `index.html` | 11 | `css/duplicate-property` | Low |
| `index.html` | 15 | `html/missing-alt` | Low |
| `index.html` | 17 | `html/missing-noopener` | Low |
| `index.html` | 19 | `html/cleartext-url` | Medium |

Not reported:

- `index.html` line 23: allowed by the `lydius:allow` comment above it.
- `vendor/normalize.min.css`: minified files are skipped.
- `src/app/card.component.html`: an Angular template whose `[alt]` and `[href]` are bound at run time.
- The safe variants next to each problem (a stylesheet with `integrity`, a relative stylesheet, `alt=""`, a link with
  `rel="noopener"`, the `display` fallback in `.hero`).
