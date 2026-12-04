# 0016 — Tailwind CSS, a collapsible sidebar and CDK dialogs

Status: accepted

## Context

The dashboard was styled with a global SCSS file of design tokens and one `.scss` file per component (ADR 0002). Navigation was a single top bar that did not fit a phone once admins had a few links, and confirmations used the browser's `window.confirm()`, which cannot be styled, says nothing about what happens next, and looks different in every browser.

## Decision

- **Tailwind CSS v4**, wired in through PostCSS (`web/.postcssrc.json`), as Angular recommends. Components style themselves with utility classes in their templates and have **no stylesheet** of their own; `ng generate` creates none (`"style": "none"`). This replaces the `.scss` part of ADR 0002.
- **One global stylesheet**, `web/src/styles.css`, holds:
  - the design tokens as a Tailwind `@theme` (`bg-surface`, `text-fg-muted`, `border-line`, `bg-severity-high`, ...). Colours are CSS variables that a `prefers-color-scheme: dark` block overrides, so dark mode needs no `dark:` variants (ADR 0027 replaces the media query with the user's theme, `<html data-theme>`);
  - base styles for headings, links and code;
  - a few shared primitives in `@layer components`, for markup that repeats on every page: `btn` (`btn-primary`, `btn-danger`, `btn-danger-solid`), `input`, `field`/`field-label`/`field-error`, `form-grid`, `card`, `table`/`table-scroll`, `page-header`, `message`/`message-error`, `dialog-panel`. Anything else is written as utilities where it is used.
- Prettier sorts the classes (`prettier-plugin-tailwindcss`).
- **Navigation is a sidebar** (`components/sidebar`, state in `SidebarService`). From the `lg` breakpoint (64rem) it sits beside the page and collapses to icons; the choice is kept in `localStorage`. Below it a top bar with a menu button opens the sidebar as a drawer over the page: focus is trapped in it (`cdkTrapFocus`), it closes on Escape, the backdrop and navigation, and it is `inert` while closed. Breakpoints come from the CDK `BreakpointObserver`. As with the header it replaces (ADR 0015), only signed-in users get it; the setup assistant and the sign-in page show just the brand bar, and signing out ends on `/sign-in`.
- **Dialogs use `@angular/cdk/dialog`.** `DialogService.confirm()` asks before destructive or disruptive actions (it starts on Cancel); other dialogs open with the CDK `Dialog` and put `dialog-panel` on their host. Adding a project or a user, the new CI token (ADR 0014) and resetting a user's password are modal dialogs now, rather than forms and cards in the page; the pages open them from an **Add project** / **Add user** button in their header. Adding a project goes straight on to the token dialog. The token dialog only closes with "Done", as the token is not shown again.
- **Small screens.** Tables keep their important columns and hide the rest below `sm`/`md` (moving key details into the first cell where needed), forms stack, and primary buttons span the width.

## Consequences

- Templates carry longer `class` lists; shared look changes go to `styles.css` (tokens or a primitive), not to many component files.
- Specs reach dialogs in the CDK overlay container on `document.body`, not inside the fixture: `web/src/app/testing/dialogs.ts` has helpers for that.
- The production budget for component styles no longer applies to anything; the global stylesheet is about 30 kB before compression.
