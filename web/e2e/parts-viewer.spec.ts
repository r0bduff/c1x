// EP-Model-Viewer/ST-02: the viewer in a real browser (WebGL, touch, resizing).
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { DRAW_LIMIT, settled, showView, swipe } from './helpers';

// Software WebGL is slow when every test runs at once, and these take many screenshots. Reduced motion
// lands the model's turn and shift at once (parts-scene.ts), so the picture settles in a couple of shots.
test.describe.configure({ timeout: 60_000 });

const readyCanvas = (page: Page) => page.locator('app-parts-viewer canvas[data-ready]').first();

async function open(page: Page, path: string): Promise<Locator> {
  await page.goto(path);
  // The model only loads once it is near the screen, so bring it near first.
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
  const canvas = readyCanvas(page);
  await expect(canvas).toBeVisible();
  return canvas;
}

for (const path of ['/', '/tote-wall']) {
  test(`ST02_AC9 ${path} draws the model with no console errors`, async ({ page }) => {
    await open(page, path); // fixtures.ts fails the test on any console error
  });
}

test('ST02_AC6 with reduced motion nothing spins or animates', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  const canvas = await open(page, '/');
  const first = await settled(canvas); // already drawn in full: nothing arrives piece by piece
  await page.waitForTimeout(1500);
  expect((await canvas.screenshot()).equals(first)).toBe(true);
});

for (const path of ['/', '/tote-wall', '/tote-wall/build']) {
  test(`MV-D23 ${path} left alone, the model neither turns nor zooms`, async ({ page }) => {
    const canvas = await open(page, path);
    const look = () =>
      canvas.evaluate((el: HTMLCanvasElement) => {
        el.dispatchEvent(new CustomEvent('c1x:camera'));
        return { direction: el.dataset['direction'], distance: el.dataset['distance'] };
      });
    await page.waitForTimeout(3000); // the parts have arrived
    const first = await look();
    expect(first.distance).toBeTruthy();
    await page.waitForTimeout(1500);
    expect(await look()).toEqual(first);
  });
}

test('ST02_AC9 a sideways touch drag on the model turns it', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await page.emulateMedia({ reducedMotion: 'reduce' }); // so only the finger moves it
  const canvas = await open(page, '/tote-wall');
  await showView(page, 'Front'); // squares the model up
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
  // The plan page is short until its settings and Checks arrive (EP-Plan-Page), so give the swipe room to scroll.
  await page.addStyleTag({ content: 'body { padding-bottom: 2000px; }' });
  await showView(page, 'Front');
  const before = await settled(canvas);
  const scrolledFrom = await page.evaluate(() => scrollY);

  const box = (await canvas.boundingBox())!;
  const x = box.x + box.width / 2;
  await swipe(page, { x, y: box.y + box.height * 0.8 }, { x, y: box.y + box.height * 0.1 });

  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(scrolledFrom);
  // Back to the top so the sticky header isn't over the canvas in the comparison picture.
  await page.evaluate(() => scrollTo(0, 0));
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

test('CR12_AC7 phone: /tote-wall draws the default build, every container shaped, within 3 s', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  const start = Date.now();
  await page.goto('/tote-wall');
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
  await expect(readyCanvas(page)).toBeVisible();
  expect(Date.now() - start).toBeLessThan(DRAW_LIMIT); // fixtures.ts fails the test on any console error
});
