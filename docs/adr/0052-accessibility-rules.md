# 0052 — Accessibility rules for HTML and CSS

Status: accepted (M9). Extends ADR 0047 and ADR 0048.

## Context

ADR 0048 added the first accessibility checks (labels, frame titles, `tabindex`, zoom, focus outlines) and left
"buttons' names, headings and contrast" as later work. Icon-only buttons and links, `aria-labeledby` typos and
focusable content under `aria-hidden` are among the most common problems axe-core reports on real sites, and they can
all be found from the markup alone.

## Decision

- **Host.** `HtmlElement.Descendants()` gives the elements inside an element, and `HtmlElement.FromNode` reads an
  element from a node, so rules can walk an element's content (text, child elements) in order.
- **Accessible names from content** (`Accessibility.HasContentName`, shared by the plugin's rules): text (template
  interpolations included), an image with a non-blank `alt`, an `<svg>` with a `<title>`, or a child with its own
  `aria-label`. Children with `aria-hidden="true"` do not count. Content filled in at run time counts as a name, so it
  is never reported: custom elements (`<mat-icon>`, whose component may render text), `<slot>`, `<ng-content>`,
  `[innerHTML]`, `[textContent]`, `v-html` and `v-text`.
- **HTML rules** in `lydius.web`, all Low:
  - `html/missing-button-name` (WCAG 4.1.2): `<button>` without a name from content, `aria-label`, `aria-labelledby`
    or `title`; `<input type="button">` without a `value`.
  - `html/missing-link-name` (WCAG 2.4.4, 4.1.2): `<a>` with an `href` (written or bound) or a `routerLink`, named the
    same way. Anchors without `href` are not links and are left out.
  - `html/missing-title` (WCAG 2.4.2): a document with an `<html>` element and no non-blank `<title>` outside an
    `<svg>`.
  - `html/meta-refresh` (WCAG 2.2.1, 3.2.5): `<meta http-equiv="refresh">` with a delay above 0 and up to 20 hours,
    as in axe-core. Immediate redirects are left out.
  - `html/distracting-element` (WCAG 2.2.2): `<marquee>` and `<blink>`.
  - `html/aria-hidden-focusable` (WCAG 4.1.2): an element that takes keyboard focus as written (a link or area with an
    `href`, a button or field that is not disabled, a frame, `<summary>`, `contenteditable`, `tabindex` of 0 or more)
    on or inside `aria-hidden="true"`. `tabindex="-1"`, a bound `tabindex` and `inert` are left out.
  - `html/invalid-aria-role` (WCAG 4.1.2): a written `role` none of whose tokens is a WAI-ARIA 1.2/1.3, DPUB-ARIA or
    Graphics ARIA role (abstract roles included), ignoring case. A fallback list with one known role is fine.
  - `html/unknown-aria-attribute` (WCAG 4.1.2): an `aria-*` attribute, written or bound as an attribute
    (`[attr.aria-x]`, `:aria-x`, `v-bind:aria-x`), that WAI-ARIA 1.2/1.3 does not define. Angular's `i18n-aria-*`
    markers and property bindings (`[ariaLabel]`) are not `aria-*` attributes.
  - `html/inline-text-spacing` (WCAG 1.4.12): a `style` attribute that sets `line-height`, `letter-spacing` or
    `word-spacing` with `!important`, which users' own styles cannot override. As in axe-core, stylesheets are not
    checked: users' `!important` styles win over them.
- **CSS rule**:
  - `css/orientation-lock` (Low, WCAG 1.3.4): a `transform: rotate()`/`rotateZ()` or `rotate` of a quarter turn
    (90 or 270 degrees in any unit) inside an `@media` query on `orientation`.

## Consequences

- The precision check of ADR 0047, repeated for the new rules on `web/src` and `web/node_modules` (61 and 114 HTML and
  CSS files), finds nothing.
- A rule for endless animations in stylesheets without a `prefers-reduced-motion` query was tried and dropped: all 9 of
  its findings in `web/node_modules` were Monaco's spinners and progress bars, loading indicators that WCAG 2.2.2
  allows.
- Names are read from one file: a button whose text comes from a component with no `-` in its name, from a
  `<label>` elsewhere or from script is reported, and the line is allowed with `lydius:allow`.
- `html/aria-hidden-focusable` cannot see focus moved away by script, or `tabindex` set at run time.
- Contrast, heading order, duplicate ids and ARIA attribute values are still later work.
