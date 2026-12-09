// EP-Model-Viewer/ST-09: width, height and depth lines on /tote-wall, in a real browser at phone and desktop size.
// The lines are drawn in WebGL, so these tests read the labels the page puts on them: a label shows exactly when
// its line is drawn and in view. (Where the lines run is proved without a screen, in framing.spec.ts.)
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { giveModel, swipe } from './helpers';
import defaultWall from '../src/testing/fixtures/tote-wall-default.json';
import big from '../src/testing/fixtures/tote-wall-5x5.json';
import plan from '../src/testing/fixtures/tote-wall-plan.json';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

type Preset = '3D' | 'Front' | 'Side';

/** Opens a page with the model drawn and still (reduced motion: no spin, and a turn lands at once). */
async function open(page: Page, path = '/tote-wall') {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  // On `/` the plan has no showcase, so the home model holds the default build (ST-08 would change it every 6 s).
  if (path === '/') await page.route('**/api/v1/plans/tote-wall', (r) => r.fulfill({ json: { ...plan, showcase: [] } }));
  await page.goto(path);
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
  const canvas = page.locator('app-parts-viewer canvas[data-ready]').first();
  await expect(canvas).toBeVisible();
  const labels = page.locator('app-parts-viewer .dimension');
  return { canvas, width: labels.nth(0), height: labels.nth(1), depth: labels.nth(2) };
}

const view = (page: Page, preset: Preset) => page.getByRole('button', { name: preset, exact: true }).click();

test('ST09_AC1 the default rack shows 91 1/2", 84 1/2" and 31 1/2" on its three lines', async ({ page }) => {
  const m = await open(page);
  await view(page, '3D');

  await expect(m.width).toHaveText('91 1/2"');
  await expect(m.height).toHaveText('84 1/2"');
  await expect(m.depth).toHaveText('31 1/2"');
  for (const label of [m.width, m.height, m.depth]) {
    await expect(label).toBeVisible();
    await expect(label).toHaveCSS('opacity', '1'); // placed by the scene; toBeVisible counts opacity 0 as visible
  }
  expect(defaultWall.extent.widthText).toBe('91 1/2"'); // the texts are the API's, not worked out in the page
});

test('ST09_AC2 Front view shows the width and height lines, Side view the depth and height lines', async ({ page }) => {
  const m = await open(page);

  await view(page, 'Front');
  await expect(m.width).toBeVisible();
  await expect(m.height).toBeVisible();
  await expect(m.depth).toBeHidden();

  await view(page, 'Side');
  await expect(m.depth).toBeVisible();
  await expect(m.height).toBeVisible();
  await expect(m.width).toBeHidden();

  await view(page, '3D');
  for (const label of [m.width, m.height, m.depth]) await expect(label).toBeVisible();
});

test('ST09_AC3 when the model changes, the width label reads the new extent', async ({ page }) => {
  const m = await open(page);
  await view(page, '3D');
  await expect(m.width).toHaveText(defaultWall.extent.widthText);

  await giveModel(m.canvas, big);

  expect(big.extent.widthText).not.toBe(defaultWall.extent.widthText);
  await expect(m.width).toHaveText(big.extent.widthText); // 114"
  await expect(m.width).toBeVisible();
});

test('ST09_AC4 the home hero draws only its floor width line', async ({ page }) => {
  const m = await open(page, '/');

  await expect(m.width).toHaveText('91 1/2"');
  await expect(m.width).toBeVisible();
  await expect(m.width).toHaveCSS('opacity', '1');
  await expect(m.height).toBeHidden();
  await expect(m.depth).toBeHidden();
});

for (const preset of ['3D', 'Front', 'Side'] as const) {
  test(`ST09_AC5 ${preset}: every shown label is inside the canvas and at least 12px tall`, async ({ page }) => {
    const m = await open(page);
    await view(page, preset);
    const shown = { '3D': [m.width, m.height, m.depth], Front: [m.width, m.height], Side: [m.depth, m.height] }[preset];

    const c = (await m.canvas.boundingBox())!;
    for (const label of shown) {
      await expect(label).toBeVisible();
      await expect(label).toHaveCSS('opacity', '1');
      const l =(await label.boundingBox())!;
      expect(l.height).toBeGreaterThanOrEqual(12);
      expect(l.x).toBeGreaterThanOrEqual(c.x);
      expect(l.x + l.width).toBeLessThanOrEqual(c.x + c.width);
      expect(l.y).toBeGreaterThanOrEqual(c.y);
      expect(l.y + l.height).toBeLessThanOrEqual(c.y + c.height);
    }
  });
}

/** Turns the model half a turn about its middle, by finger on a phone and by mouse on a desktop. */
async function turnAround(page: Page, canvas: Locator, isMobile: boolean) {
  const box = (await canvas.boundingBox())!;
  const y = box.y + box.height / 2;
  // 314 px is half a turn (0.01 rad a px). A phone's canvas is narrower than that, so it is two drags of 157.
  for (let drag = 0; drag < 2; drag++) {
    const from = { x: box.x + box.width / 2 - 78, y };
    const to = { x: from.x + 157, y };
    if (isMobile) await swipe(page, from, to);
    else {
      await page.mouse.move(from.x, from.y);
      await page.mouse.down();
      await page.mouse.move(to.x, to.y, { steps: 10 });
      await page.mouse.up();
    }
  }
}

test('ST09_AC1 a label behind the model is hidden, and comes back when it turns round', async ({ page, isMobile }) => {
  const m = await open(page);
  await view(page, 'Front');
  await expect(m.width).toBeVisible();

  await turnAround(page, m.canvas, isMobile); // now the back of the rack faces the camera
  await expect(m.width).toBeHidden();

  await turnAround(page, m.canvas, isMobile);
  await expect(m.width).toBeVisible();
});
