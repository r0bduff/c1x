// EP-Model-Viewer/ST-06: the floor line's label in a real browser, at phone and desktop size.
import { expect, test } from './fixtures';
import defaultWall from '../src/testing/fixtures/tote-wall-default.json';

test.describe.configure({ timeout: 180_000 }); // software WebGL in CI, like the other viewer specs

const widthText = defaultWall.extent.widthText; // "91 1/2\"" as the API wrote it

for (const path of ['/tote-wall', '/']) {
  test(`ST06_AC2 ${path} the floor line is labelled with the API's width text`, async ({ page }) => {
    await page.goto(path);
    await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
    await expect(page.locator('app-parts-viewer canvas[data-ready]').first()).toBeVisible();

    const label = page.locator('app-parts-viewer .dimension').first();
    await expect(label).toHaveText(widthText);
    await expect(label).toBeVisible(); // placed, so no longer at opacity 0
  });

  test(`ST06_AC3 ${path} the label stays inside the canvas as the model turns`, async ({ page }) => {
    await page.goto(path);
    await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
    await expect(page.locator('app-parts-viewer canvas[data-ready]').first()).toBeVisible();
    const canvas = page.locator('app-parts-viewer canvas').first();
    const label = page.locator('app-parts-viewer .dimension').first();
    await expect(label).toBeVisible();

    // The model spins by itself: look at it a number of times over a good part of a turn.
    for (let look = 0; look < 12; look++) {
      const c = (await canvas.boundingBox())!;
      const l = (await label.boundingBox())!;
      expect(l.x, `look ${look}: left`).toBeGreaterThanOrEqual(c.x);
      expect(l.x + l.width, `look ${look}: right`).toBeLessThanOrEqual(c.x + c.width);
      expect(l.y, `look ${look}: top`).toBeGreaterThanOrEqual(c.y);
      expect(l.y + l.height, `look ${look}: bottom`).toBeLessThanOrEqual(c.y + c.height);
      await page.waitForTimeout(500);
    }
  });
}

test('ST06_AC3 the label is readable: 14px or more, and dark enough on the page', async ({ page }) => {
  await page.goto('/tote-wall');
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
  await expect(page.locator('app-parts-viewer canvas[data-ready]').first()).toBeVisible();
  const label = page.locator('app-parts-viewer .dimension').first();
  await expect(label).toBeVisible();

  const style = await label.evaluate((el) => {
    const s = getComputedStyle(el);
    return { size: parseFloat(s.fontSize), colour: s.color };
  });
  expect(style.size).toBeGreaterThanOrEqual(14);
  expect(style.colour).toBe('rgb(168, 74, 26)'); // --orange-ink, the token for orange text (5.5:1 on paper)
});
