# TypeScript/JavaScript fixture

A small app with one or more problems per rule of the `lydius.typescript` plugin, used by
`tests/Lydius.Analyzers.TypeScript.Tests`. The repository's own scan excludes `tests/fixtures/**`.

| File | Line | Rule | Severity |
| --- | --- | --- | --- |
| `src/config/database.ts` | 4 | `typescript/hardcoded-credential` | High |
| `src/server/legacy.js` | 5 | `typescript/command-injection` | High |
| `src/server/legacy.js` | 9 | `typescript/code-injection` | High |
| `src/server/tools.ts` | 5 | `typescript/command-injection` | High |
| `src/web/Profile.tsx` | 4 | `typescript/xss` | Medium |
| `src/web/render.ts` | 4 | `typescript/xss` | High |
| `src/web/render.ts` | 8 | `typescript/xss` | Medium |

Not reported:

- `src/web/render.ts` line 19: allowed by the `lydius:allow` comment above it.
- `src/config/types.d.ts` and `vendor/helper.min.js`: declaration and minified files are skipped.
- The safe variants next to each problem (`execFile` without a shell, a constant command, a function passed to
  `setTimeout`, `textContent`, `DOMPurify.sanitize`, a constant `__html`, a password read from the environment).
