# 0022 — Installable dashboard

Status: accepted

## Context

People keep the dashboard open all day next to their editor and CI. Browsers can install a site as an app (its own window, a launcher icon, no browser chrome), but only when it has a complete web app manifest. Ours had a name, icons and `display`, but no `start_url`, `id` or `scope` and no maskable icon, so browsers either offered no install or installed it with a badly cropped icon.

## Decision

- **Manifest** (`web/public/manifest.webmanifest`): `id`, `start_url` and `scope` are `/`, `display: standalone`, a description, and the brand's dark colour (`#14161f`) as theme and background, so the splash screen matches the icon. Icons: the SVG, the existing rounded 192 and 512 px PNGs (`purpose: any`) and full-bleed **maskable** 192 and 512 px PNGs (`icon-maskable-*.png`, the favicon artwork without the rounded corners; the mark already sits inside the safe zone), which Android and Chrome crop to their own shape.
- **Service worker:** Angular's (`@angular/service-worker`, `ngsw-config.json`), registered in production builds only (`provideServiceWorker`, once the app is stable or after 30 s); `ng serve` has none.
  - It caches the **app shell only**: `index.html`, the manifest, every JS and CSS file (prefetched, so a version's lazy chunks, Monaco included, stay available until it is replaced) and images (lazily). Hashed file names mean an update downloads only the files that changed.
  - **No API data is cached** (no `dataGroups`): findings and sessions always come from the server, and signing out leaves nothing readable behind. Offline, the shell loads and shows the API's errors.
  - Navigations under `/api/**` and `/health/**` are never answered with the cached `index.html`, matching the server's fallback (`WebAppEndpoints`).
- **Updates:** a new version is downloaded in the background and used after a reload. `AppUpdateService` shows a small "A new version of Lydius is available — Reload" notice when one is ready, and reloads at once if the worker reports that the cached version can no longer be served.

## Consequences

- Chrome and Edge offer "Install Lydius" on desktop and Android; Safari users add it to the Home Screen or Dock (iOS uses `apple-touch-icon.png`). Installing needs HTTPS (or `localhost`), which a real deployment has anyway.
- After a deploy, an open tab keeps running the version it loaded until the user reloads; the notice tells them. A broken release can be rolled back the same way: the worker picks up whatever `ngsw.json` the server serves next.
- `ngsw-worker.js` and `ngsw.json` must not be cached by a proxy in front of the API for long; the API serves them like any static file (ETag, no `max-age`).
