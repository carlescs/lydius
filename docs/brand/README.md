# Brand assets

- `lydius-icon.svg`: the app icon (master, 512×512). Every raster icon is rendered from it.
- `lydius-mark.svg`: the mark alone, without the tile, for dark backgrounds (the dashboard header inlines it).

The name comes from *lapis Lydius*, the touchstone: a dark stone that gold is rubbed against, judged by the streak it leaves next to reference streaks. The icon is that stone: a gold streak between two fainter reference streaks.

Colours: stone gradient `#262c4a` → `#0e1120`, reference streaks `#7088ff` at 60% (the dashboard's dark-mode `--color-primary`), gold streak `#ffc24b`.

## Regenerating the icons

After changing `lydius-icon.svg`, render `web/public/favicon.ico` (16/32/48), `favicon.svg`, `apple-touch-icon.png` (180), `icon-192.png` and `icon-512.png`:

```bash
NODE_PATH=$(npm root -g) node scripts/brand/render-icons.mjs
```

It needs Playwright with Chromium installed globally (it is not a repo dependency). For a new size, add a `render(size)` call to the script.
