# 0055: Website on GitHub Pages

Status: accepted

## Context

Lydius had no public face besides the README. A short landing page with screenshots, a quick start and a rules reference helps people decide whether to try it.

## Decision

- The site is plain HTML and CSS in `site/`, with no framework and no build step for the pages themselves, so it never competes with the dashboard's toolchain. It follows the device's colour scheme and uses the brand colours (`docs/brand`).
- `scripts/site/build.mjs` copies `site/` to `_site/` and generates `rules.html` and `rules.json` from the `[LydiusRule(...)]` attributes in `src/` (ADR 0040), so the rule list and the counts on the landing page cannot drift from the code. Ids held in `const string` fields are resolved too. The parser has tests (`scripts/site/site.test.mjs`, run by CI).
- `.github/workflows/pages.yml` deploys it with the official Pages actions on pushes to `main` that touch the site, the rule sources or the workflow, and on demand. Pages must be enabled once: Settings → Pages → Source: GitHub Actions.
- The screenshots in `site/img` are dashboard captures with demo data, as WebP in light and dark.

## Consequences

Adding a rule updates the site on the next deploy. A rule whose id is neither a literal nor a `const string` in the sources is skipped by the parser; the build fails if no rules are found at all.
