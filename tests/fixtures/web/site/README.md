# HTML and CSS fixture

A small site with one or more problems per rule of the `lydius.web` plugin, used by `tests/Lydius.Analyzers.Web.Tests`.
The repository's own scan excludes `tests/fixtures/**`.

| File | Line | Rule | Severity |
| --- | --- | --- | --- |
| `css/site.css` | 1 | `css/cleartext-url` | Medium |
| `css/site.css` | 9 | `css/cleartext-url` | Low |
| `css/site.css` | 14 | `css/empty-rule` | Low |
| `css/site.css` | 19 | `css/duplicate-property` | Low |
| `css/site.css` | 23 | `css/focus-outline-removed` | Low |
| `css/site.css` | 24 | `css/invalid-hex-color` | Low |
| `css/site.css` | 30 | `css/unknown-unit` | Low |
| `css/site.css` | 34 | `css/orientation-lock` | Low |
| `index.html` | 2 | `html/missing-lang` | Low |
| `index.html` | 4 | `html/zoom-disabled` | Low |
| `index.html` | 6 | `html/meta-refresh` | Low |
| `index.html` | 7 | `html/cleartext-url` | Medium |
| `index.html` | 7 | `html/missing-integrity` | Medium |
| `index.html` | 8 | `html/missing-integrity` | Medium |
| `index.html` | 12 | `css/duplicate-property` | Low |
| `index.html` | 16 | `html/missing-alt` | Low |
| `index.html` | 18 | `html/missing-noopener` | Low |
| `index.html` | 20 | `html/cleartext-url` | Medium |
| `index.html` | 21 | `html/missing-label` | Low |
| `index.html` | 25 | `html/password-in-get-form` | Medium |
| `index.html` | 29 | `html/javascript-url` | Low |
| `index.html` | 29 | `html/positive-tabindex` | Low |
| `index.html` | 30 | `html/ineffective-sandbox` | Low |
| `index.html` | 30 | `html/missing-frame-title` | Low |
| `index.html` | 32 | `html/missing-button-name` | Low |
| `index.html` | 34 | `html/missing-link-name` | Low |
| `index.html` | 35 | `html/aria-hidden-focusable` | Low |
| `index.html` | 36 | `html/invalid-aria-role` | Low |
| `index.html` | 36 | `html/unknown-aria-attribute` | Low |
| `index.html` | 37 | `html/inline-text-spacing` | Low |
| `index.html` | 38 | `html/distracting-element` | Low |

Not reported:

- `index.html` line 24: allowed by the `lydius:allow` comment above it.
- `vendor/normalize.min.css`: minified files are skipped.
- `src/app/card.component.html`: an Angular template whose `[alt]` and `[href]` are bound at run time.
- The safe variants next to each problem (a stylesheet with `integrity`, a relative stylesheet, `alt=""`, a link with
  `rel="noopener"`, the `display` fallback in `.hero`, a field inside its `<label>`, a password field with a
  placeholder, a titled third-party frame with `allow-scripts allow-same-origin`, `.link:focus`, which replaces the
  outline with a `box-shadow`, and an icon button with an `aria-label`).
