// EP-Model-Viewer/ST-02: the viewer in a real browser (WebGL, touch, resizing). Pages still draw
// their stand-in model until ST-03 and ST-04; the viewer behaves the same with the real parts.
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';

// Software WebGL is slow when every test runs at once, and these take many screenshots.
test.describe.configure({ timeout: 60_000 });

const readyCanvas =(page: Page) => page.locator('app-parts-viewer canvas[data-ready]').first();

async function open(page: Page, path: string): Promise<Locator> {
  await page.goto(path);
  // The model only loads once it is near the screen, so bring it near first.
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
  const canvas = readyCanvas(page);
  await expect(canvas).toBeVisible();
  return canvas;
}

/** Waits until the picture stops changing, then returns it. */
async function settled(canvas: Locator): Promise<Buffer> {
  let last = await canvas.screenshot();
  for (let tries = 0; tries < 20; tries++) {
    await canvas.page().waitForTimeout(250);
    const next = await canvas.screenshot();
    if (next.equals(last)) return next;
    last = next;
  }
  throw new Error('the model never stopped moving');
}

/** One finger down at `from`, dragged to `to`, then lifted: real touch input through the browser. */
async function swipe(page: Page, from: { x: number; y: number }, to: { x: number; y: number }) {
  const cdp = await page.context().newCDPSession(page);
  const at = (t: number) => ({
    x: from.x + (to.x - from.x) * t,
    y: from.y + (to.y - from.y) * t,
  });
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [from] });
  for (let i = 1; i <= 10; i++) {
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [at(i / 10)] });
  }
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await cdp.detach();
}

for (const path of ['/', '/tote-wall']) {
  test(`ST02_AC9 ${path} draws the model with no console errors`, async ({ page }) => {
    await open(page, path); // fixtures.ts fails the test on any console error
  });
}

test('ST02_AC6 with reduced motion nothing spins or animates', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  const canvas = await open(page, '/'); // the home model spins when it can
  const first = await settled(canvas); // already drawn in full: nothing arrives piece by piece
  await page.waitForTimeout(1500);
  expect((await canvas.screenshot()).equals(first)).toBe(true);
});

test('ST02_AC6 without reduced motion the same model does spin (so the check above can fail)', async ({
  page,
}) => {
  const canvas = await open(page, '/');
  const first = await canvas.screenshot();
  await page.waitForTimeout(1500);
  expect((await canvas.screenshot()).equals(first)).toBe(false);
});

test('ST02_AC9 a sideways touch drag on the model turns it', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await page.emulateMedia({ reducedMotion: 'reduce' }); // so only the finger moves it
  const canvas = await open(page, '/tote-wall');
  await page.getByRole('button', { name: 'Front' }).tap(); // stops the auto-spin and squares the model up
  const before = await settled(canvas);

  const box = (await canvas.boundingBox())!;
  const y = box.y + box.height / 2;
  await swipe(page, { x: box.x + box.width * 0.25, y }, { x: box.x + box.width * 0.75, y });

  expect((await settled(canvas)).equals(before)).toBe(false);
});

test('ST02_AC9 a vertical swipe on the model scrolls the page and does not turn it', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  await page.emulateMedia({ reducedMotion: 'reduce' });
  const canvas = await open(page, '/tote-wall');
  await page.evaluate(() => scrollTo(0, 0));
  await page.getByRole('button', { name: 'Front' }).tap();
  const before = await settled(canvas);
  const scrolledFrom = await page.evaluate(() => scrollY);

  const box = (await canvas.boundingBox())!;
  const x = box.x + box.width / 2;
  await swipe(page, { x, y: box.y + box.height * 0.8 }, { x, y: box.y + box.height * 0.1 });

  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(scrolledFrom);
  expect((await settled(canvas)).equals(before)).toBe(true);
});

test('ST02_AC9 turning the phone sideways keeps the model in proportion', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  const canvas = await open(page, '/tote-wall');
  // The drawing is as wide for its height as the canvas is on the page: nothing is stretched.
  const stretch = () =>
    canvas.evaluate((el: HTMLCanvasElement) => el.width / el.height / (el.clientWidth / el.clientHeight));

  for (const size of [
    { width: 812, height: 375 },
    { width: 375, height: 812 },
  ]) {
    await page.setViewportSize(size);
    await expect.poll(stretch).toBeCloseTo(1, 1);
    const box = (await canvas.boundingBox())!;
    expect(box.width).toBeLessThanOrEqual(size.width);
  }
});
