// Renders the app icons in web/public from the master SVG in docs/brand.
// Needs Playwright with Chromium (not a repo dependency):
//   NODE_PATH=$(npm root -g) node scripts/brand/render-icons.mjs
import { copyFile, readFile, writeFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const { chromium } = require('playwright');

const root = fileURLToPath(new URL('../../', import.meta.url));
const source = `${root}docs/brand/lydius-icon.svg`;
const out = `${root}web/public/`;

const svg = await readFile(source, 'utf8');
const browser = await chromium.launch();
const page = await browser.newPage();

async function render(size) {
  await page.setViewportSize({ width: size, height: size });
  await page.setContent(
    `<style>html,body{margin:0;background:transparent}svg{display:block;width:${size}px;height:${size}px}</style>${svg}`,
  );
  return page.screenshot({ omitBackground: true, type: 'png' });
}

// ICO with embedded PNGs (supported by every current browser and Windows Vista+).
function ico(images) {
  const header = Buffer.alloc(6 + 16 * images.length);
  header.writeUInt16LE(0, 0);
  header.writeUInt16LE(1, 2);
  header.writeUInt16LE(images.length, 4);
  let offset = header.length;
  images.forEach(({ size, png }, i) => {
    const entry = 6 + 16 * i;
    header.writeUInt8(size >= 256 ? 0 : size, entry);
    header.writeUInt8(size >= 256 ? 0 : size, entry + 1);
    header.writeUInt16LE(1, entry + 4);
    header.writeUInt16LE(32, entry + 6);
    header.writeUInt32LE(png.length, entry + 8);
    header.writeUInt32LE(offset, entry + 12);
    offset += png.length;
  });
  return Buffer.concat([header, ...images.map((image) => image.png)]);
}

const icoImages = [];
for (const size of [16, 32, 48]) icoImages.push({ size, png: await render(size) });
await writeFile(`${out}favicon.ico`, ico(icoImages));
await writeFile(`${out}apple-touch-icon.png`, await render(180));
await writeFile(`${out}icon-192.png`, await render(192));
await writeFile(`${out}icon-512.png`, await render(512));
await copyFile(source, `${out}favicon.svg`);

await browser.close();
console.log('Icons written to web/public');
