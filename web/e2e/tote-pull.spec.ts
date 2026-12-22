// EP-Model-Viewer/ST-10: tap a tote on /tote-wall and it slides out with a pop-up of its name and size, in a real
// browser at phone and desktop size. The model is drawn in WebGL, so a test asks the page where a part is on
// screen (the canvas's c1x:locate event) and taps there. (How far it slides is proved without a screen, in
// model-stage-pull.spec.ts.)
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { showView, swipe } from './helpers';
import wall from '../src/testing/fixtures/tote-wall-default.json';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

const NAME = 'Greenmade 27 gal tote';
const SIZE = '20 1/4" wide × 30" deep × 14 1/2" tall';
const NEAR = 'tote-b1-r1'; // bottom left: moves furthest across the screen when it slides out
const FAR = 'tote-b4-r5'; // top right
const UPPER = 'tote-b2-r4'; // clear of a phone's bottom sheet, so a second tap lands on the tote

/** Opens /tote-wall in its Front view, with the model drawn and still. `reduced`: no motion at all. */
async function open(page: Page, reduced = true) {
  await page.emulateMedia({ reducedMotion: reduced ? 'reduce' : 'no-preference' });
  await page.goto('/tote-wall');
  await page.locator('section.model app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
  const canvas = page.locator('section.model app-parts-viewer canvas[data-ready]');
  await expect(canvas).toBeVisible();
  await showView(page, 'Front'); // stops the spin and faces the rack
  await page.waitForTimeout(reduced ? 300 : 2500); // the arrival and the turn to Front finish
  return { canvas, popup: page.getByRole('dialog') };
}

/** Where a part is on the page right now. */
async function where(canvas: Locator, id: string) {
  await canvas.evaluate((el, part) => el.dispatchEvent(new CustomEvent('c1x:locate', { detail: part })), id);
  const [x, y] = (await canvas.getAttribute('data-at'))!.split(',').map(Number);
  const box = (await canvas.boundingBox())!;
  return { x: box.x + x, y: box.y + y };
}

/** A tap with a finger on a phone and a click with a mouse on a desktop. */
async function tap(page: Page, isMobile: boolean, at: { x: number; y: number }) {
  if (isMobile) await page.touchscreen.tap(at.x, at.y);
  else await page.mouse.click(at.x, at.y);
}

const moved = (a: { x: number; y: number }, b: { x: number; y: number }) => Math.hypot(a.x - b.x, a.y - b.y);

test('ST10_AC1 tapping a tote slides it out and shows its name and size', async ({ page, isMobile }) => {
  const { canvas, popup } = await open(page, false);
  const before = await where(canvas, NEAR);

  await tap(page, isMobile, before);

  await expect(popup).toBeVisible();
  await expect(popup).toContainText(NAME);
  await expect(popup).toContainText(SIZE);
  expect(wall.parts.find((p) => p.id === NEAR)!.name).toBe(NAME); // the words are the API's, not the page's
  await page.waitForTimeout(800); // 0.4 s slide
  expect(moved(before, await where(canvas, NEAR))).toBeGreaterThan(3); // it is somewhere else on screen
});

test('ST10_AC2 tapping it again, the close button, Escape or empty space puts it back and closes the pop-up', async ({ page, isMobile }) => {
  // Six open/close rounds: ~8 s on a PC, but CI's phone runner is ~6x slower and ran out of the 60 s twice (#208).
  test.slow();
  const { canvas, popup } = await open(page);
  // Asks again each time: a click elsewhere on the page can scroll it.
  const reopen = async () => {
    await canvas.scrollIntoViewIfNeeded();
    await tap(page, isMobile, await where(canvas, UPPER));
    await expect(popup).toBeVisible();
  };

  await reopen();
  await tap(page, isMobile, await where(canvas, UPPER)); // the same tote again
  await expect(popup).toBeHidden();

  await reopen();
  await popup.getByRole('button', { name: 'Close' }).click();
  await expect(popup).toBeHidden();

  await reopen();
  await page.keyboard.press('Escape');
  await expect(popup).toBeHidden();

  await reopen();
  const box = (await canvas.boundingBox())!;
  await tap(page, isMobile, { x: box.x + 6, y: box.y + box.height - 6 }); // empty space in a corner of the model
  await expect(popup).toBeHidden();

  await reopen();
  await page.getByRole('heading', { level: 1 }).click(); // anywhere else on the page
  await expect(popup).toBeHidden();

  await reopen();
  await showView(page, 'Side'); // a view change
  await expect(popup).toBeHidden();
});

test('ST10_AC2 tapping another tote swaps: one pop-up, now beside the other tote', async ({ page, isMobile }) => {
  const { canvas, popup } = await open(page);
  await tap(page, isMobile, await where(canvas, NEAR));
  await expect(popup).toBeVisible();
  const first = (await popup.boundingBox())!;

  await tap(page, isMobile, await where(canvas, FAR));

  await expect(popup).toHaveCount(1);
  await expect(popup).toBeVisible();
  await expect(popup).toContainText(NAME);
  // A phone's bottom sheet stays put; beside the tote, the pop-up goes with it.
  if (!isMobile) expect(moved(first, (await popup.boundingBox())!)).toBeGreaterThan(20);
});

test('ST10_AC3 tapping a part that is not a tote does nothing', async ({ page, isMobile }) => {
  const { canvas, popup } = await open(page);
  const top = [...wall.parts].sort((a, b) => b.min.y + b.size.y - (a.min.y + a.size.y))[0]; // the highest part: not a tote
  expect(top.appearance).not.toBe('container');
  const at = await where(canvas, top.id);

  await tap(page, isMobile, at);

  await expect(popup).toBeHidden();
});

test('ST10_AC4 the pop-up fits inside the screen, and a drag that starts on a tote turns the model and opens nothing', async ({ page, isMobile }) => {
  const { canvas, popup } = await open(page);
  const at = await where(canvas, NEAR);
  const viewport = page.viewportSize()!;

  await tap(page, isMobile, at);
  await expect(popup).toBeVisible();
  const sheet = (await popup.boundingBox())!;
  expect(sheet.x).toBeGreaterThanOrEqual(0);
  expect(sheet.x + sheet.width).toBeLessThanOrEqual(viewport.width);
  if (isMobile) {
    const c = (await canvas.boundingBox())!;
    expect(sheet.y + sheet.height).toBeLessThanOrEqual(c.y + c.height); // a bottom sheet, over the lower canvas
    expect(sheet.y).toBeGreaterThan(c.y + c.height / 2);
  }
  const close = (await popup.getByRole('button', { name: 'Close' }).boundingBox())!;
  expect(close.width).toBeGreaterThanOrEqual(44);
  expect(close.height).toBeGreaterThanOrEqual(44);
  await popup.getByRole('button', { name: 'Close' }).click();
  await expect(popup).toBeHidden();

  // 30 px sideways from the tote's middle: a drag, not a tap.
  const to = { x: at.x + 30, y: at.y };
  if (isMobile) await swipe(page, at, to);
  else {
    await page.mouse.move(at.x, at.y);
    await page.mouse.down();
    await page.mouse.move(to.x, to.y, { steps: 10 });
    await page.mouse.up();
  }
  await expect(popup).toBeHidden();
  await page.waitForTimeout(300);
  expect(moved(at, await where(canvas, NEAR))).toBeGreaterThan(3); // the model turned: the tote is somewhere else
});

test('ST10_AC4 desktop: a drag out and back to where it began is still a drag', async ({ page, isMobile }) => {
  test.skip(isMobile, 'mouse drag');
  const { canvas, popup } = await open(page);
  const at = await where(canvas, NEAR);
  await page.mouse.move(at.x, at.y);
  await page.mouse.down();
  await page.mouse.move(at.x + 60, at.y, { steps: 10 });
  await page.mouse.move(at.x, at.y, { steps: 10 }); // turns the model back, so the tote is under the pointer again
  await page.mouse.up();
  await page.waitForTimeout(300);
  await expect(popup).toBeHidden();
});

test('ST10_AC5 with reduced motion the pop-up opens and the tote does not move', async ({ page, isMobile }) => {
  const { canvas, popup } = await open(page);
  const before = await where(canvas, NEAR);

  await tap(page, isMobile, before);

  await expect(popup).toBeVisible();
  await page.waitForTimeout(800);
  expect(moved(before, await where(canvas, NEAR))).toBeLessThan(0.5);
});

test('ST10_AC1 desktop: hovering a tote shows a pointer cursor, and leaving it brings the hand back', async ({ page, isMobile }) => {
  test.skip(isMobile, 'there is no hover on a phone');
  const { canvas } = await open(page);

  const at = await where(canvas, NEAR);
  await page.mouse.move(at.x, at.y);
  await expect(canvas).toHaveCSS('cursor', 'pointer');

  const box = (await canvas.boundingBox())!;
  await page.mouse.move(box.x + 6, box.y + box.height - 6);
  await expect(canvas).toHaveCSS('cursor', 'grab');
});

test('ST10_AC1 desktop: a right-click on a tote opens nothing', async ({ page, isMobile }) => {
  test.skip(isMobile, 'there is no right button on a phone');
  const { canvas, popup } = await open(page);
  const at = await where(canvas, NEAR);

  await page.mouse.click(at.x, at.y, { button: 'right' });

  await expect(popup).toBeHidden();
});

test('ST10_AC4 the home page model has no taps', async ({ page, isMobile }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/');
  const canvas = page.locator('section.model app-parts-viewer canvas[data-ready]').first();
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toBeVisible();
  await page.waitForTimeout(500);
  const box = (await canvas.boundingBox())!;

  await tap(page, isMobile, { x: box.x + box.width / 2, y: box.y + box.height / 2 });

  await expect(page.getByRole('dialog')).toBeHidden();
});
