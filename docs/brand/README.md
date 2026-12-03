# Brand assets

- `lydius-icon.svg`: the app icon (master, 512×512). Every raster icon is rendered from it.
- `lydius-mark.svg`: the mark alone, without the tile. The stem uses `currentColor`, so it follows the surrounding text colour (the dashboard header inlines it).

The mark is a geometric "L" with a gold dot: the name comes from *lapis Lydius*, the touchstone used to test gold.

Colours: tile gradient `#5b74ff` → `#2a3fd1` (around the dashboard's `--color-primary`, `#3d5afe`), mark `#ffffff`, dot `#ffc24b`.

## Regenerating the icons

After changing `lydius-icon.svg`, render `web/public/favicon.ico` (16/32/48), `favicon.svg`, `apple-touch-icon.png` (180), `icon-192.png` and `icon-512.png`:

```bash
NODE_PATH=$(npm root -g) node scripts/brand/render-icons.mjs
```

It needs Playwright with Chromium installed globally (it is not a repo dependency). For a new size, add a `render(size)` call to the script.
