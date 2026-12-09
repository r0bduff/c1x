// EP-Model-Viewer/ST-03: the home hero, drawn from the recorded default build.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { settled, swipe } from './helpers';

test.describe.configure({ timeout: 180_000 }); // software WebGL screenshots (parts-viewer.spec.ts)

async function open(page: Page) {
  await page.goto('/');
  await expect(page.locator('app-env-banner')).toBeVisible();
  await page.locator('.stage canvas').scrollIntoViewIfNeeded();
  const canvas = page.locator('.stage canvas[data-ready]');
  await expect(canvas).toBeVisible();
  await page.evaluate(() => scrollTo(0, 0));
  return canvas;
}

const box = async (page: Page, selector: string) => (await page.locator(selector).boundingBox())!;

test('ST03_AC5 phone: words, then the model at full width, then the switcher', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  for (const width of [375, 360]) {
    await page.setViewportSize({ width, height: 812 });
    await open(page);
    const words = await box(page, '.opener-text');
    const model = await box(page, '.stage canvas');
    const switcher = await box(page, '.switcher');

    expect(model.y).toBeGreaterThanOrEqual(words.y + words.height);
    expect(switcher.y).toBeGreaterThanOrEqual(model.y + model.height);
    expect([model.x, model.width, model.height]).toEqual([0, width, 360]);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
});

test('ST03_AC5 phone: a vertical swipe over the model scrolls the page', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  await open(page);
  await page.locator('.stage').scrollIntoViewIfNeeded();
  const from = await page.evaluate(() => scrollY);
  const model = await box(page, '.stage');
  const x = model.x + model.width / 2;

  await swipe(page, { x, y: model.y + model.height * 0.8 }, { x, y: model.y + model.height * 0.1 });

  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(from);
});

test('ST03_AC5 desktop: the model sits to the right of the words', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop only');
  await page.emulateMedia({ reducedMotion: 'reduce' }); // finished and still
  const canvas = await open(page);
  const words = await box(page, '.opener-text');
  // Leave only the model on a plain background, then find where it was drawn.
  await page.addStyleTag({
    content: `.opener { background: #fff !important }
      .opener-text, .switcher, app-site-header, app-env-banner { visibility: hidden !important }`,
  });
  const png = (await settled(canvas)).toString('base64');
  const modelLeft = await page.evaluate(async (data) => {
    const image = new Image();
    image.src = `data:image/png;base64,${data}`;
    await image.decode();
    const c = new OffscreenCanvas(image.width, image.height).getContext('2d')!;
    c.drawImage(image, 0, 0);
    const pixels = c.getImageData(0, 0, image.width, image.height).data;
    let left = image.width;
    for (let i = 0; i < pixels.length; i += 4) {
      if (pixels[i] + pixels[i + 1] + pixels[i + 2] > 600) continue; // background and pale wood
      left = Math.min(left, (i / 4) % image.width);
    }
    return left;
  }, png);

  // The canvas starts at the page's left edge, so picture pixels and page pixels line up.
  expect(modelLeft).toBeGreaterThan(words.x + words.width);
});
