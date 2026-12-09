# 0048 — More HTML and CSS rules

Status: accepted (M9). Extends ADR 0047.

## Context

The first HTML and CSS rules (ADR 0047) covered resources on plain HTTP, Subresource Integrity, `noopener`, text
alternatives and page language, and three CSS hygiene checks. Their consequences left forms, frames, keyboard access and
zoom as later work, and several common mistakes (passwords in URLs, `javascript:` links, typos that make the browser
drop a declaration) had no rule.

## Decision

- **Host.** `HtmlElement.Ancestors()` gives the elements an element is inside, so rules can ask whether a field is in a
  `<label>` or a `<form>`.
- **HTML rules** in `lydius.web`:
  - `html/password-in-get-form` (Medium, CWE-598): a `<form>` with an `<input type="password">` and no `method` or
    `method="get"`. Forms with any binding or event handler (`[formGroup]`, `(ngSubmit)`, `@submit`, `onsubmit`, `ng*`)
    are left out: a script submits them, usually without the browser's GET.
  - `html/javascript-url` (Low): `javascript:` in `href`, `src`, `action`, `formaction` and `data`, read as browsers
    read the scheme (leading spaces, tabs and newlines ignored). Bound values are left out; Angular sanitizes them.
  - `html/ineffective-sandbox` (Low, CWE-693): an `<iframe sandbox>` with both `allow-scripts` and
    `allow-same-origin` on the page's own origin (relative `src`, `srcdoc` or no `src`), which can remove its own
    sandbox. Absolute and bound `src` are left out: for another origin the combination is how widgets are embedded.
  - `html/missing-label` (Low, WCAG 1.3.1 and 4.1.2): `<input>` (not hidden, submit, reset, button or image),
    `<select>` and `<textarea>` with no enclosing `<label>`, no `<label for>` in the file, and no non-blank
    `aria-label`, `aria-labelledby`, `title` or `placeholder`. As in axe-core, a placeholder counts as a name. Fields
    inside custom elements (`<mat-form-field>`), whose component may label them, fields with a bound `id` or `type`,
    and hidden fields are left out; so are fields with an `id` when a `<label>` in the file has a bound `for`.
  - `html/missing-frame-title` (Low, WCAG 4.1.2): `<iframe>` and `<frame>` without a non-blank `title`, `aria-label`
    or `aria-labelledby`, unless hidden from assistive technology.
  - `html/positive-tabindex` (Low, WCAG 2.4.3): a written `tabindex` above 0.
  - `html/zoom-disabled` (Low, WCAG 1.4.4): a viewport `<meta>` with `user-scalable=no` (or `0`) or a `maximum-scale`
    below 2.
- **CSS rules**:
  - `css/focus-outline-removed` (Low, WCAG 2.4.7): a rule whose selector puts `:focus` on the element it styles (not
    `:focus-visible`, `:focus-within`, a pseudo-element or a descendant) and whose last outline declaration removes it
    (`none`, `0`), with no `box-shadow`, `border*`, `background*` or `text-decoration*` in the same rule. Hiding the
    outline from mouse users only is left out, written either as `:focus:not(:focus-visible)` or as a `:focus` rule next
    to a `:focus-visible` rule for the same selector in the same file.
  - `css/invalid-hex-color` (Low): a hex color with 5 or 7 digits (or more than 8). The css grammar does not parse
    shorter ones (`#ff`) as colors, so those are not reported.
  - `css/unknown-unit` (Low): a number whose unit is not in CSS Values and Units level 4 (with the viewport and
    container query units), compared ignoring case.

## Consequences

- The precision check of ADR 0047, repeated for the new rules on `web/src` and `web/node_modules` (114 HTML and CSS
  files), finds two `:focus { outline: none }` rules in Monaco (the rename input and the sticky tree header), both real
  removals; the dashboard's own templates and styles get no findings.
- `html/missing-label` sees one file: a `<label for>` in another template (or a field labelled by script) is not seen,
  and the line is allowed with `lydius:allow`. Labels, buttons' names, headings and contrast beyond this are still later
  work.
- `css/focus-outline-removed` cannot tell whether a color change alone is a visible enough focus style: it reports it.
