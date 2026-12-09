// EP-Model-Viewer/CR-11: the site icons are the C1X banner logo (made by scripts/make-favicons.mjs).
import type { Page } from '@playwright/test';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { expect, test } from './fixtures';

const icons = ['favicon.svg', 'favicon-32.png', 'favicon.ico', 'apple-touch-icon.png', 'icon-512.png'];

/** Opens an empty HTML page on the site, for fetching and drawing site files (fetch fails from an image page). */
async function onSite(page: Page) {
  await page.route('/blank', (r) => r.fulfill({ contentType: 'text/html', body: '<!doctype html><title>icons</title>' }));
  await page.goto('/blank');
}

/** Fetches a site file through the test server: status, content type and bytes. */
async function get(page: Page, name: string) {
  const r = await page.evaluate(async (url) => {
    const res = await fetch(url);
    const body = Array.from(new Uint8Array(await res.arrayBuffer()));
    return { status: res.status, type: res.headers.get('content-type'), body };
  }, `/${name}?v=2`); // the URLs the page links; the test browser won't fetch a bare /favicon.ico
  return { ...r, body: Buffer.from(r.body) };
}

/** PNG width × height, from its header. */
const pngSize = (png: Buffer) => [png.readUInt32BE(16), png.readUInt32BE(20)];

/** The images inside an ICO: their size and bytes (each is a PNG). */
const icoImages = (ico: Buffer) =>
  Array.from({ length: ico.readUInt16LE(4) }, (_, i) => {
    const e = 6 + 16 * i;
    const size = ico.readUInt8(e) || 256;
    return { size, png: ico.subarray(ico.readUInt32LE(e + 12), ico.readUInt32LE(e + 12) + ico.readUInt32LE(e + 8)) };
  });

/** Draws an image in the page and reports its top-left pixel (r, g, b, a) and the lowest alpha anywhere. */
const look = (page: Page, src: string) =>
  page.evaluate(async (src) => {
    const img = new Image();
    img.src = src;
    await img.decode();
    const c = document.createElement('canvas');
    [c.width, c.height] = [img.naturalWidth || 256, img.naturalHeight || 256]; // an SVG may have no size
    const ctx = c.getContext('2d')!;
    ctx.drawImage(img, 0, 0, c.width, c.height);
    const d = ctx.getImageData(0, 0, c.width, c.height).data;
    let minAlpha = 255;
    for (let i = 3; i < d.length; i += 4) minAlpha = Math.min(minAlpha, d[i]);
    return { corner: Array.from(d.slice(0, 4)), minAlpha };
  }, src);

const dataUrl = (png: Buffer) => `data:image/png;base64,${png.toString('base64')}`;

/** Saves an icon blown up 8× with square pixels, for the PR. */
async function enlarged(page: Page, src: string, px: number, file: string) {
  await page.setContent(
    `<body style="margin:0;background:repeating-conic-gradient(#ccc 0 25%,#fff 0 50%) 0 0/16px 16px">
     <img src="${src}" style="display:block;width:${px * 8}px;image-rendering:pixelated"></body>`,
  );
  await page.locator('img').evaluate((img: HTMLImageElement) => img.decode());
  await page.locator('img').screenshot({ path: `test-results/shots/${file}.png` });
}

test.describe('icon files', () => {
  test.skip(({ isMobile }) => isMobile, 'file checks; the desktop run covers them');
  test.beforeEach(({ page }) => onSite(page));

  test('CR11_AC1 each icon loads as an image at its exact size', async ({ page }) => {
    for (const name of icons) {
      const { status, type } = await get(page, name);
      expect(status, name).toBe(200);
      expect(type, name).toMatch(/^image\//);
    }
    expect(pngSize((await get(page, 'favicon-32.png')).body)).toEqual([32, 32]);
    expect(pngSize((await get(page, 'apple-touch-icon.png')).body)).toEqual([180, 180]);
    expect(pngSize((await get(page, 'icon-512.png')).body)).toEqual([512, 512]);
    // Tools ask for a bare /favicon.ico: it must sit at the site root (live, ASP.NET serves the root's files).
    expect(existsSync(join(__dirname, '../dist/web/browser/favicon.ico')), 'favicon.ico at the site root').toBe(true);
    const ico = icoImages((await get(page, 'favicon.ico')).body);
    expect(ico.map((i) => i.size)).toEqual([16, 32, 48]);
    for (const { size, png } of ico) expect(pngSize(png), `${size}px in favicon.ico`).toEqual([size, size]);
  });

  test('CR11_AC3 favicon.svg gains the orange rim only in dark mode, on a transparent square', async ({ page }) => {
    for (const scheme of ['light', 'dark'] as const) {
      await page.emulateMedia({ colorScheme: scheme });
      await page.goto('/favicon.svg');
      const rim = await page.locator('.slab').evaluate((slab) => getComputedStyle(slab).stroke);
      expect(rim, scheme).toBe(scheme === 'dark' ? 'rgb(244, 122, 60)' : 'none');
      await page.setViewportSize({ width: 256, height: 256 });
      await page.screenshot({ path: `test-results/shots/favicon-svg-${scheme}.png`, omitBackground: true });
      await onSite(page);
      expect((await look(page, '/favicon.svg')).corner[3], `${scheme} corner alpha`).toBe(0);
    }
  });

  test('CR11_AC4 the 32px PNG and the 16px ICO image have transparent corners', async ({ page }) => {
    const png32 = (await get(page, 'favicon-32.png')).body;
    const ico16 = icoImages((await get(page, 'favicon.ico')).body).find((i) => i.size === 16)!.png;
    for (const [name, png, px] of [['favicon-32', png32, 32], ['favicon-ico-16', ico16, 16]] as const) {
      expect((await look(page, dataUrl(png))).corner[3], name).toBe(0);
      await enlarged(page, dataUrl(png), px, `${name}-x8`);
    }
  });

  test('CR11_AC5 home-screen and 512px icons are off-white edge to edge, no transparency', async ({ page }) => {
    for (const name of ['apple-touch-icon.png', 'icon-512.png']) {
      const { corner, minAlpha } = await look(page, `/${name}`);
      expect(corner, name).toEqual([0xfb, 0xfb, 0xf8, 255]);
      expect(minAlpha, name).toBe(255);
    }
  });

  test('CR11_AC6 the design folder holds the same five icons as the site', () => {
    for (const name of icons) {
      const site = readFileSync(join(__dirname, '../public', name));
      const design = readFileSync(join(__dirname, '../../docs/design/brand/favicon', name));
      expect(site.equals(design), name).toBe(true);
    }
  });
});

for (const path of ['/', '/tote-wall']) {
  test(`CR11_AC2 ${path} links the SVG, 32px PNG, ICO and home-screen icons, each ?v=2 and loading`, async ({
    page,
  }) => {
    await page.goto(path);
    await expect(page.locator('app-env-banner')).toBeVisible(); // the app has loaded
    const links = await page
      .locator('link[rel="icon"], link[rel="apple-touch-icon"]')
      .evaluateAll((all) =>
        all.map((l) => [l.getAttribute('rel'), l.getAttribute('type'), l.getAttribute('sizes'), l.getAttribute('href')]),
      );
    expect(links).toEqual([
      ['icon', null, '32x32', 'favicon.ico?v=2'],
      ['icon', 'image/png', '32x32', 'favicon-32.png?v=2'],
      ['icon', 'image/svg+xml', null, 'favicon.svg?v=2'],
      ['apple-touch-icon', null, null, 'apple-touch-icon.png?v=2'],
    ]);
    for (const [, , , href] of links) {
      const status = await page.evaluate((href) => fetch(href!).then((r) => r.status), href);
      expect(status, href!).toBe(200);
    }
  });
}
