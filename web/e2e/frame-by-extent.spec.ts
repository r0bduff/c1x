// EP-Model-Viewer/ST-06: the floor line's label in a real browser, at phone and desktop size.
import { expect, test } from './fixtures';
import type { Page } from '@playwright/test';
import defaultWall from '../src/testing/fixtures/tote-wall-default.json';
import plan from '../src/testing/fixtures/tote-wall-plan.json';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

const widthText = defaultWall.extent.widthText; // "91 1/2\"" as the API wrote it

/** Opens the page; on `/` the plan has no showcase, so the home model holds the default build (ST-08 would change it every 6 s). */
async function open(page: Page, path: string): Promise<void> {
  if (path === '/') await page.route('**/api/v1/plans/tote-wall', (r) => r.fulfill({ json: { ...plan, showcase: [] } }));
  await page.goto(path);
}

for (const path of ['/tote-wall', '/']) {
  test(`ST06_AC2 ${path} the floor line is labelled with the API's width text`, async ({ page }) => {
    await open(page, path);
    await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
    await expect(page.locator('app-parts-viewer canvas[data-ready]').first()).toBeVisible();

    const label = page.locator('app-parts-viewer .dimension').first();
    await expect(label).toHaveText(widthText);
    await expect(label).toBeVisible(); // placed, so no longer at opacity 0
  });

  test(`ST06_AC3 ${path} the label stays inside the canvas while the build arrives`, async ({ page }) => {
    await open(page, path);
    await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
    await expect(page.locator('app-parts-viewer canvas[data-ready]').first()).toBeVisible();
    const label = page.locator('app-parts-viewer .dimension').first();
    await expect(label).toBeVisible();

    // Look at every frame it draws while the parts arrive, for 3 s (and at least 12), all inside the page.
    // One call instead of two box reads per look: each read waits on a frame, about 1 s on CI's software graphics (CR-14).
    const outside = await page.evaluate(
      () =>
        new Promise<string[]>((done) => {
          const canvas = document.querySelector('app-parts-viewer canvas')!;
          const label = document.querySelector('app-parts-viewer .dimension')!;
          const misses: string[] = [];
          const end = performance.now() + 3000;
          let look = 0;
          const check = () => {
            const c = canvas.getBoundingClientRect();
            const l = label.getBoundingClientRect();
            if (l.left < c.left || l.right > c.right || l.top < c.top || l.bottom > c.bottom) {
              misses.push(`look ${look}: label ${JSON.stringify(l)} canvas ${JSON.stringify(c)}`);
            }
            if (++look < 12 || performance.now() < end) requestAnimationFrame(check);
            else done(misses);
          };
          requestAnimationFrame(check);
        }),
    );
    expect(outside).toEqual([]);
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
