// EP-Model-Viewer/ST-07: the model changes in place and re-centres, in a real browser (WebGL, touch).
// Nothing in the app changes the model yet (ST-08 and the configurator will), so each test hands the drawn
// model a new build with giveModel (helpers.ts), the way a page will give it new inputs.
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { giveModel as give, modelBounds, settled, showView, swipe } from './helpers';
import small from '../src/testing/fixtures/tote-wall-default.json';
import big from '../src/testing/fixtures/tote-wall-5x5.json';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

async function open(page: Page): Promise<Locator> {
  await page.goto('/tote-wall');
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
  const canvas = page.locator('app-parts-viewer canvas[data-ready]').first();
  await expect(canvas).toBeVisible();
  // The floor line's text and the "Drag to turn" hint are page text over the canvas, not part of the model.
  await page.addStyleTag({ content: '.dimension, .frame-hint { visibility: hidden; }' });
  await showView(page, 'Front'); // stops the spin, so every look is the same view
  return canvas;
}

// The story allows 5 %. The real result is within 1 %, and a camera that never re-centred misses by 4 to 6 %
// on the 5 x 5 swap, so 2 % keeps this check able to fail at both sizes.
const CENTRED = 0.02;

/** The model is in the middle of the canvas and not touching its edges. */
async function expectCentred(canvas: Locator, what: string, picture?: Buffer): Promise<void> {
  const b = await modelBounds(canvas, picture);
  expect(b.x1, `${what}: found the model`).toBeGreaterThan(0);
  expect(Math.abs((b.x0 + b.x1) / 2 - 0.5), `${what}: across`).toBeLessThanOrEqual(CENTRED);
  expect(Math.abs((b.y0 + b.y1) / 2 - 0.5), `${what}: up and down`).toBeLessThanOrEqual(CENTRED);
  expect(b.x0, `${what}: left edge`).toBeGreaterThan(0);
  expect(b.y0, `${what}: top edge`).toBeGreaterThan(0);
  expect(b.x1, `${what}: right edge`).toBeLessThan(1);
  expect(b.y1, `${what}: bottom edge`).toBeLessThan(1);
}

test('ST07_AC5 a bigger build ends centred and whole in the canvas, and so does the way back', async ({
  page,
}) => {
  // This checks where the model ends, not how it gets there (the easing on the way is ST07_AC2's unit test), so
  // reduced motion lands each change at once instead of easing for ~40 s on CI's software graphics (CR-14).
  await page.emulateMedia({ reducedMotion: 'reduce' });
  const canvas = await open(page);
  await expectCentred(canvas, 'default build', await settled(canvas));

  await give(canvas, big);
  await expectCentred(canvas, '5 x 5 build', await settled(canvas));

  await give(canvas, small);
  await expectCentred(canvas, 'back to the default build', await settled(canvas));
});

test('ST07_AC5 a change really changes the picture (so the checks above can fail)', async ({ page }) => {
  // Only the end picture matters here; without this the easing runs ~40 s on CI's software graphics and hung once (#247).
  await page.emulateMedia({ reducedMotion: 'reduce' });
  const canvas = await open(page);
  const before = await settled(canvas);
  await give(canvas, big);
  expect((await settled(canvas)).equals(before)).toBe(false);
});

test('ST07_AC4 with reduced motion the change is drawn at once, and is the end state', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  const canvas = await open(page);
  await settled(canvas);

  await give(canvas, big);
  // Two frames is all the page needs; an animation would still be moving then.
  await page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))));
  const soon = await canvas.screenshot();

  expect((await settled(canvas)).equals(soon)).toBe(true);
  await expectCentred(canvas, 'reduced motion');
});

test('ST07_AC5 phone: a sideways drag still turns the model after a change', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await page.emulateMedia({ reducedMotion: 'reduce' }); // so only the finger moves it
  const canvas = await open(page);
  await give(canvas, big);
  const before = await settled(canvas);

  const box = (await canvas.boundingBox())!;
  const y = box.y + box.height / 2;
  await swipe(page, { x: box.x + box.width * 0.25, y }, { x: box.x + box.width * 0.75, y });

  expect((await settled(canvas)).equals(before)).toBe(false);
});
