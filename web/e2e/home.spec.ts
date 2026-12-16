// EP-Home-and-About/ST-04: the home opener in a real browser, at both sizes: layout, the orange handle (keyboard, mouse
// and finger), the quiet message, the no-3D drawing and reduced motion. (Values and requests: home.spec.ts beside the page.)
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { settled, swipe } from './helpers';

test.describe.configure({ timeout: 60_000 }); // software WebGL screenshots (parts-viewer.spec.ts)

const recorded = (file: string) => JSON.parse(readFileSync(join(__dirname, `../src/testing/fixtures/${file}`), 'utf8'));
const WIDTH = (bays: number) => bays * 20 + 11.5;

/**
 * Answers every configure call with the recorded default build made `bays` bays wide in its numbers only: the inputs
 * the engine used and the extent. (There is no recorded 8-bay build: the page frames and handles by the extent, and the
 * parts shown are the default's.) Returns the bays each call asked for.
 */
async function answerBays(page: Page): Promise<number[]> {
  const asked: number[] = [];
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => {
    const bays = Number(route.request().postDataJSON()?.inputs?.bays ?? 4);
    asked.push(bays);
    const answer = recorded('tote-wall-default.json');
    answer.inputs.bays = String(bays);
    answer.extent.size.x = WIDTH(bays);
    answer.extent.widthText = `${Math.floor(WIDTH(bays))} 1/2"`;
    return route.fulfill({ json: answer });
  });
  return asked;
}

const slider = (page: Page) => page.getByRole('slider', { name: 'Bays' });

/** Opens Home with the model drawn and the handle placed on its edge. */
async function open(page: Page) {
  await page.goto('/');
  const canvas = page.locator('.stage canvas[data-ready]');
  await expect(canvas).toBeVisible();
  await expect(slider(page)).toBeVisible();
  await expect(slider(page)).not.toHaveCSS('opacity', '0'); // the viewer has put it on the edge
  return canvas;
}

const box = async (page: Page, selector: string) => (await page.locator(selector).boundingBox())!;
const handleBox = async (page: Page) => (await slider(page).boundingBox())!;

test('ST04_AC1 opens with the approved words, the button and the width label and caption from the engine', async ({
  page,
}) => {
  await open(page);

  await expect(page.locator('h1')).toHaveText('Build it to fit.');
  await expect(page.locator('.eyebrow').first()).toHaveText('Woodworking plans, drawn to your numbers');
  await expect(page.getByRole('link', { name: 'Plan your build' }).last()).toHaveAttribute('href', '/plans');
  await expect(page.locator('.stage .dimension').first()).toHaveText('91 1/2"'); // the floor width line's label
  await expect(page.locator('.caption')).toHaveText('Fig. 1  Tote storage wall, 91 1/2" wide');
  await expect(page.locator('.opener-logo img')).toHaveAttribute('alt', 'Cut Once');
  await expect(page).toHaveTitle('Woodworking Plans, Drawn to Your Numbers · Cut Once');
  // The logo sits top left, clear of the words (and 150 px wide, linking home).
  const logo = await box(page, '.opener-logo');
  const eyebrow = await box(page, '.opener-text .eyebrow');
  expect(logo.width).toBe(150);
  expect(logo.y + logo.height).toBeLessThanOrEqual(eyebrow.y);
  await expect(page.locator('.opener-logo')).toHaveAttribute('href', '/');
});

test('ST04_AC3 the arrow keys, Page keys, Home and End resize the wall one request per new value', async ({ page }) => {
  const asked = await answerBays(page);
  await open(page);
  await slider(page).focus();

  await page.keyboard.press('ArrowRight');
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '5');
  await expect(slider(page)).toHaveAttribute('aria-valuetext', '5 bays, 111 1/2 in wide');
  await expect(page.locator('.caption')).toHaveText('Fig. 1  Tote storage wall, 111 1/2" wide');
  await expect(page.locator('.stage .dimension').first()).toHaveText('111 1/2"');

  await page.keyboard.press('End');
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '8');
  await page.keyboard.press('Home');
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '1');
  await page.keyboard.press('PageUp');
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '3');
  await page.keyboard.press('ArrowRight'); // 4 is the default build, already held
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '4');
  await page.keyboard.press('ArrowRight'); // 5, already held
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '5');

  expect(asked).toEqual([4, 5, 8, 1, 3]); // the default build's own call first; 4 and 5 were never asked again
});

test('ST04_AC4 dragging the handle with the mouse changes the value, and dragging the canvas turns the model only', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only (the finger drag is the phone test)');
  await answerBays(page);
  await open(page);

  // A canvas drag, away from the handle and the dimension label, changes no value.
  const stage = await box(page, '.stage');
  await page.mouse.move(stage.x + stage.width * 0.3, stage.y + stage.height * 0.3);
  await page.mouse.down();
  await page.mouse.move(stage.x + stage.width * 0.5, stage.y + stage.height * 0.3, { steps: 8 });
  await page.mouse.up();
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '4');

  // The handle: a long drag to the right reaches the top limit, a long drag to the left the bottom one.
  const h = await handleBox(page);
  await page.mouse.move(h.x + h.width / 2, h.y + h.height / 2);
  await page.mouse.down();
  await page.mouse.move(h.x + h.width / 2 + 600, h.y + h.height / 2, { steps: 12 });
  await page.mouse.up();
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '8');
  const wide = await handleBox(page);
  await page.mouse.move(wide.x + wide.width / 2, wide.y + wide.height / 2);
  await page.mouse.down();
  await page.mouse.move(wide.x + wide.width / 2 - 1100, wide.y + wide.height / 2, { steps: 12 });
  await page.mouse.up();
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '1');
});

test('ST04_AC9 phone: words, then the model, then the caption; no sideways scroll at 375 or 360; a 44 px handle', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  for (const width of [375, 360]) {
    await page.setViewportSize({ width, height: 812 });
    await open(page);
    const words = await box(page, '.opener-text');
    const stage = await box(page, '.stage');
    const under = await box(page, '.under');

    expect(stage.y).toBeGreaterThanOrEqual(words.y + words.height);
    expect(under.y).toBeGreaterThanOrEqual(stage.y + stage.height);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    const h = await handleBox(page);
    expect(h.width).toBeGreaterThanOrEqual(44);
    expect(h.height).toBeGreaterThanOrEqual(44);
    expect(h.x).toBeGreaterThanOrEqual(0); // the handle is on screen, not clipped
    expect(h.x + h.width).toBeLessThanOrEqual(width);
  }
});

test('ST04_AC9 phone: a vertical swipe starting on the model scrolls the page', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await open(page);
  await page.locator('.stage').scrollIntoViewIfNeeded();
  const from = await page.evaluate(() => scrollY);
  const stage = await box(page, '.stage');
  const x = stage.x + stage.width * 0.2; // away from the handle on the right

  await swipe(page, { x, y: stage.y + stage.height * 0.8 }, { x, y: stage.y + stage.height * 0.1 });

  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(from);
});

test('ST04_AC9 phone: a finger drag on the handle changes the build', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await answerBays(page);
  await open(page);
  await page.locator('.stage').scrollIntoViewIfNeeded();
  const h = await handleBox(page);
  const y = h.y + h.height / 2;

  await swipe(page, { x: h.x + h.width / 2, y }, { x: 4, y }); // all the way left
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '1');
  expect(await page.evaluate(() => scrollY)).toBeGreaterThan(-1); // (the swipe didn't scroll sideways either)
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(375);
});

test('ST04_AC9 desktop: the model sits right of the words and the 8-bay build fits with its handle in view', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only');
  await answerBays(page);
  await open(page);
  const words = await box(page, '.opener-text');
  const stage = await box(page, '.stage');
  expect(stage.x).toBeGreaterThanOrEqual(words.x + words.width);

  await slider(page).focus();
  await page.keyboard.press('End');
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '8');
  await expect(page.locator('.stage .dimension').first()).toHaveText('171 1/2"');
  await page.waitForTimeout(1500); // the camera eases back as the build grows

  const h = await handleBox(page);
  const opener = await box(page, '.opener');
  expect(h.x).toBeGreaterThanOrEqual(stage.x);
  expect(h.x + h.width).toBeLessThanOrEqual(stage.x + stage.width);
  expect(h.y).toBeGreaterThanOrEqual(opener.y);
  expect(h.y + h.height).toBeLessThanOrEqual(opener.y + opener.height);
  await page.locator('.opener').screenshot({ path: 'test-results/shots/desktop-home-8-bays.png' });
});

test('ST04_AC8 nothing in the opener is fixed or sticky, and nothing cycles builds', async ({ page }) => {
  const asked = await answerBays(page);
  await open(page);

  const pinned = await page.locator('.opener').evaluate((opener) =>
    [opener, ...opener.querySelectorAll('*')]
      .filter((el) => /fixed|sticky/.test(getComputedStyle(el).position))
      .map((el) => el.tagName),
  );
  expect(pinned).toEqual([]);
  await expect(page.locator('.switcher, .arrow, .dot-btn')).toHaveCount(0);
  await page.waitForTimeout(7000); // longer than the old 6 s cycle
  expect(asked).toEqual([4]); // only the default build's own call, nothing since
  await expect(page.locator('.caption')).toHaveText('Fig. 1  Tote storage wall, 91 1/2" wide');
});

test('ST04_AC6 with no plans the quiet message shows, there is no handle, and the button works', async ({ page }) => {
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [] }));
  await page.goto('/');

  await expect(page.locator('.stage .empty')).toHaveText('The model is taking a break. Try again in a moment.');
  await expect(slider(page)).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Plan your build' }).last()).toHaveAttribute('href', '/plans');
});

test('ST04_AC7 without 3D the flat front drawing and its line show, and there is no handle', async ({ page }) => {
  await page.addInitScript(() => {
    // No WebGL, as on a browser that can't draw it. three.js says so on the console (an error); that's expected here.
    const getContext = HTMLCanvasElement.prototype.getContext;
    HTMLCanvasElement.prototype.getContext = function (type: string, ...rest: never[]) {
      return /webgl/.test(type) ? null : (getContext as (...a: unknown[]) => unknown).call(this, type, ...rest);
    } as typeof getContext;
    const error = console.error;
    console.error = (...args: unknown[]) => !String(args[0]).includes('WebGLRenderer') && error(...args);
  });
  await page.goto('/');

  await expect(page.locator('.flat app-plan-drawing svg')).toBeVisible();
  await expect(page.locator('.flat-note')).toHaveText(
    "This browser can't show the 3D model, so here is a drawing of the default size.",
  );
  await expect(slider(page)).toHaveCount(0);
  await expect(page.locator('.hint')).toHaveCount(0);
  await page.locator('.opener').screenshot({ path: 'test-results/shots/home-no-3d.png' });
});

test('ST04_AC7 reduced motion: the model is finished and still, and the handle still changes the build', async ({
  page,
}) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await answerBays(page);
  const canvas = await open(page);
  const first = await settled(canvas);
  await page.waitForTimeout(1500);
  expect((await canvas.screenshot()).equals(first)).toBe(true); // no assembly, no sway

  await slider(page).focus();
  await page.keyboard.press('ArrowRight');
  await expect(slider(page)).toHaveAttribute('aria-valuenow', '5');
  await expect(page.locator('.caption')).toHaveText('Fig. 1  Tote storage wall, 111 1/2" wide');
});
