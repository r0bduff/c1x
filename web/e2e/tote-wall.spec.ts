// EP-Model-Viewer/ST-04: /tote-wall with the recorded default build. The drag-turns-it and
// swipe-scrolls halves of AC5 are the /tote-wall tests in parts-viewer.spec.ts.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { settled } from './helpers';

test.describe.configure({ timeout: 180_000 }); // software WebGL screenshots (parts-viewer.spec.ts)

async function open(page: Page) {
  await page.goto('/tote-wall');
  await expect(page.locator('app-env-banner')).toBeVisible();
  await page.locator('.frame canvas').scrollIntoViewIfNeeded();
  const canvas = page.locator('.frame canvas[data-ready]');
  await expect(canvas).toBeVisible();
  await page.evaluate(() => scrollTo(0, 0));
  return canvas;
}

const box = async (page: Page, selector: string) => (await page.locator(selector).boundingBox())!;

test('ST04_AC5 phone: one column in order, 4:3 model, no sideways scroll', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  for (const width of [375, 360]) {
    await page.setViewportSize({ width, height: 812 });
    await open(page);
    const order = ['h1', '.views', '.frame', '.summary', '.warnings', '.tables', '.inputs', '.shop'];
    const boxes = await Promise.all(order.map((s) => box(page, s)));
    boxes.slice(1).forEach((next, i) => {
      expect(next.y, `${order[i + 1]} below ${order[i]}`).toBeGreaterThanOrEqual(
        boxes[i].y + boxes[i].height,
      );
    });
    const frame = boxes[2];
    expect(frame.width / frame.height).toBeCloseTo(4 / 3, 1);
    expect(frame.width).toBeCloseTo(boxes[5].width, 0); // as wide as the column
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
});

test('ST04_AC5 desktop: settings on the left, preview on the right', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop only');
  await open(page);
  const settings = await box(page, '.settings');
  const preview = await box(page, '.preview');
  const tables = await box(page, '.tables');
  const shop = await box(page, '.shop');

  expect(preview.x).toBeGreaterThanOrEqual(settings.x + settings.width);
  expect(preview.y).toBe(settings.y);
  expect(shop.x).toBeGreaterThanOrEqual(tables.x + tables.width);
});

test('ST04_Req1 the Front and Side buttons turn the model', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  const canvas = await open(page);
  const seen = [await settled(canvas)];
  for (const name of ['Front', 'Side']) {
    await page.getByRole('button', { name }).click();
    seen.push(await settled(canvas));
  }
  expect(seen[1].equals(seen[0])).toBe(false);
  expect(seen[2].equals(seen[1])).toBe(false);
});
