// EP-Model-Viewer/CR-11: makes the site icons from the C1X banner logo:
//   node web/scripts/make-favicons.mjs
// Writes the five icons to web/public/ and the same bytes to docs/design/brand/favicon/.
import { chromium } from '@playwright/test';
import { copyFileSync, readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const repo = (path) => fileURLToPath(new URL(`../../${path}`, import.meta.url));
const logos = 'docs/design/brand/logos';
const out = ['web/public', 'docs/design/brand/favicon'];
const offWhite = '#FBFBF8';

// favicon.svg: the banner, unchanged, on a square canvas as wide as the banner and centred top to
// bottom; in dark mode its slab gains the on-dark file's orange rim.
const banner = readFileSync(repo(`${logos}/c1x-banner.svg`), 'utf8');
const onDark = readFileSync(repo(`${logos}/c1x-banner-on-dark.svg`), 'utf8');
const changed = () => new Error('banner art changed shape; update this script');
const viewBox = banner.match(/viewBox="([^"]+)"/);
const stroke = onDark.match(/<path fill="#232325" (stroke[^]*?) d=/);
const slab = '<path fill="#232325" ';
if (!viewBox || !stroke || !banner.includes(slab)) throw changed();
const [x, y, w, h] = viewBox[1].split(' ').map(Number);
const square = `${x} ${(y - (w - h) / 2).toFixed(2)} ${w} ${w}`;
const rim = stroke[1].replace(/="/g, ':').replace(/" ?/g, ';');
if (!rim.includes('stroke:#F47A3C')) throw changed();
const svg = banner
  .replace(/viewBox="[^"]+"/, `viewBox="${square}"`)
  .replace(slab, `<style>@media (prefers-color-scheme: dark){.slab{${rim}}}</style><path class="slab" fill="#232325" `);

const browser = await chromium.launch();
const page = await browser.newPage({ colorScheme: 'light' });
/** The square banner as a PNG of size px, on a transparent or off-white background. */
async function png(px, background) {
  await page.setViewportSize({ width: px, height: px });
  const src = `data:image/svg+xml;base64,${Buffer.from(svg).toString('base64')}`;
  await page.setContent(
    `<body style="margin:0;background:${background ?? 'transparent'}"><img src="${src}" width="${px}" height="${px}" style="display:block"></body>`,
  );
  await page.locator('img').evaluate((img) => img.decode());
  return page.screenshot({ omitBackground: !background });
}

/** An ICO file whose images are PNGs (every current browser and Windows reads these). */
function ico(images) {
  const head = Buffer.alloc(6 + 16 * images.length);
  head.writeUInt16LE(1, 2); // type: icon
  head.writeUInt16LE(images.length, 4);
  let offset = head.length;
  images.forEach(({ px, data }, i) => {
    const e = 6 + 16 * i;
    head.writeUInt8(px, e); // width
    head.writeUInt8(px, e + 1); // height
    head.writeUInt16LE(1, e + 4); // colour planes
    head.writeUInt16LE(32, e + 6); // bits per pixel
    head.writeUInt32LE(data.length, e + 8);
    head.writeUInt32LE(offset, e + 12);
    offset += data.length;
  });
  return Buffer.concat([head, ...images.map((i) => i.data)]);
}

let files;
try {
  const icoImages = [];
  for (const px of [16, 32, 48]) icoImages.push({ px, data: await png(px) }); // one page: one at a time
  files = {
    'favicon.svg': svg,
    'favicon-32.png': await png(32),
    'favicon.ico': ico(icoImages),
    'apple-touch-icon.png': await png(180, offWhite),
    'icon-512.png': await png(512, offWhite),
  };
} finally {
  await browser.close();
}

for (const [name, data] of Object.entries(files)) {
  writeFileSync(repo(`${out[0]}/${name}`), data);
  copyFileSync(repo(`${out[0]}/${name}`), repo(`${out[1]}/${name}`));
}
console.log(`Wrote ${Object.keys(files).join(', ')} to ${out.join(' and ')}`);
