# TypeScript/JavaScript fixture

A small app with one or more problems per rule of the `lydius.typescript` plugin, used by
`tests/Lydius.Analyzers.TypeScript.Tests`. The repository's own scan excludes `tests/fixtures/**`.

| File | Line | Rule | Severity |
| --- | --- | --- | --- |
| `src/config/database.ts` | 4 | `typescript/hardcoded-credential` | High |
| `src/server/files.ts` | 8 | `typescript/sql-injection` | High |
| `src/server/files.ts` | 17 | `typescript/path-traversal` | High |
| `src/server/files.ts` | 25 | `typescript/tls-validation-disabled` | High |
| `src/server/legacy.js` | 5 | `typescript/command-injection` | High |
| `src/server/legacy.js` | 9 | `typescript/code-injection` | High |
| `src/server/tools.ts` | 5 | `typescript/command-injection` | High |
| `src/server/util.js` | 3 | `typescript/weak-hash` | Medium |
| `src/server/util.js` | 6 | `typescript/insecure-random` | Medium |
| `src/server/util.js` | 9 | `typescript/regex-dos` | Medium |
| `src/server/util.js` | 10 | `typescript/regex-dos` | Medium |
| `src/server/util.js` | 14 | `typescript/prototype-pollution` | High |
| `src/web/Profile.tsx` | 4 | `typescript/xss` | Medium |
| `src/web/render.ts` | 4 | `typescript/xss` | High |
| `src/web/render.ts` | 8 | `typescript/xss` | Medium |

Not reported:

- `src/web/render.ts` line 19: allowed by the `lydius:allow` comment above it.
- `src/config/types.d.ts` and `vendor/helper.min.js`: declaration and minified files are skipped.
- The safe variants next to each problem (`execFile` without a shell, a constant command, a function passed to
  `setTimeout`, `textContent`, `DOMPurify.sanitize`, a constant `__html`, a password read from the environment, a parameterised query, `path.basename`, `rejectUnauthorized: true`, SHA-256,
  `Math.random` for jitter).
