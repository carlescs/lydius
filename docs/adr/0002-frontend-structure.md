# 0002 — Angular frontend structure

- Status: accepted
- Date: 2026-12-02

## Decision

- Standalone components only (no NgModules), `ChangeDetectionStrategy.OnPush`, signals for state (`signal`, `computed`, `httpResource`).
- Every component has its own `.ts` and `.html` file — no inline templates. Components have no stylesheet: they use Tailwind utilities (ADR 0015 replaced the per-component `.scss` files).
- Files keep a type suffix: `*.component.ts`, `*.service.ts`, `*.pipe.ts`, `*.directive.ts`, `*.model.ts`. `angular.json` schematics are configured so `ng generate` follows this.
- Folder layout under `web/src/app/`:

  ```
  components/   shared, app-wide components (header, not-found, ...)
  services/     shared services (ApiService, AuthService, ...)
  guards/       route guards (*.guard.ts)
  pipes/
  directives/
  models/       TypeScript interfaces for API payloads
  features/<name>/
    components/ services/ pipes/ directives/ models/
    <name>.routes.ts   lazy-loaded from app.routes.ts
  ```

  A feature ("module") repeats the same folder structure. Code used by a single feature lives in that feature; code used by two or more moves to the top-level folders.
- The app always calls the API same-origin under `/api`. In development `ng serve` proxies it (`web/proxy.conf.json`); when deployed, the API serves the app itself (see ADR 0003). The base URL can be overridden with the `API_BASE_URL` injection token.
