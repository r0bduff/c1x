// EP-Builds-and-Guide/ST-03: the step player, at phone (375 x 812, touch) and desktop (1280 x 800).
// The fixtures answer as UAT, with captions and a board layout. Screenshots: test-results/shots/<size>-steps-*.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { settled } from './helpers';
import build from '../src/testing/fixtures/tote-wall-default.json';

const total = build.steps.length;
const announced = (page: Page) => page.locator('.sr');

async function open(page: Page) {
  await page.goto('/tote-wall/build/steps');
  await expect(page.locator('.player')).toBeVisible();
  await expect(page.locator('app-parts-viewer canvas[data-ready]')).toBeAttached({ timeout: 30_000 });
}

/** A finger drag across the card, as the pointer events a touch screen sends. */
const swipe = (page: Page, from: number, to: number) =>
  page.locator('.card').evaluate(
    (el, [a, b]) => {
      const y = el.getBoundingClientRect().top + 40;
      const send = (type: string, x: number) => el.dispatchEvent(new PointerEvent(type, { clientX: x, clientY: y, pointerType: 'touch', bubbles: true }));
      send('pointerdown', a);
      send('pointerup', b);
    },
    [from, to],
  );

test('ST03_AC1 the player opens at step 1 of the same build, with no sideways scroll and 44 px targets', async ({ page, isMobile }, info) => {
  await open(page);
  await expect(announced(page)).toHaveText(new RegExp(`^Step 1 of ${total}: `));
  await expect(page.locator('h1')).toHaveText(build.steps[0].title);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
  for (const target of ['.phase', '.chipbtn', '.nav .btn', 'a.close']) {
    for (const h of await page.locator(target).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().height))) {
      expect(h, target).toBeGreaterThanOrEqual(44);
    }
  }
  await settled(page.locator('app-parts-viewer canvas'));
  await page.screenshot({ path: `test-results/shots/${info.project.name}-steps-first.png` });
});

test('ST03_AC2 Next, the right arrow key and a left swipe on the card go to the next step', async ({ page }) => {
  await open(page);
  await page.getByRole('button', { name: /^Next/ }).click();
  await expect(announced(page)).toHaveText(new RegExp(`^Step 2 of ${total}: `));
  await page.keyboard.press('ArrowRight');
  await expect(announced(page)).toHaveText(new RegExp(`^Step 3 of ${total}: `));
  await swipe(page, 300, 120);
  await expect(announced(page)).toHaveText(new RegExp(`^Step 4 of ${total}: `));
  await page.keyboard.press('ArrowLeft');
  await expect(announced(page)).toHaveText(new RegExp(`^Step 3 of ${total}: `));
});

test('ST03_AC2 the model adds the step\'s parts: the picture changes from one step to the next', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await open(page);
  const canvas = page.locator('app-parts-viewer canvas');
  // Steps 1 and 2 may only be cutting; walk to a step that adds parts.
  const before = await settled(canvas);
  for (let i = 0; i < 8; i++) await page.keyboard.press('ArrowRight');
  expect((await settled(canvas)).equals(before)).toBe(false);
});

test('ST03_AC3 the last step reads Finish and leads to the finished screen', async ({ page }, info) => {
  test.slow(); // walks every step, then takes settled screenshots: ~17s here, over 30s on a loaded CI runner
  await open(page);
  for (let i = 0; i < total - 1; i++) await page.keyboard.press('ArrowRight');
  await expect(page.locator('.nav .btn-orange')).toContainText('Finish');
  await page.locator('.nav .btn-orange').click();
  await expect(page.locator('h1')).toContainText('Finished: your ');
  await expect(page.locator('.stamp')).toContainText('Built for:');
  await settled(page.locator('app-parts-viewer canvas'));
  await page.screenshot({ path: `test-results/shots/${info.project.name}-steps-finished.png` });
  await page.getByRole('link', { name: 'Back to the build guide' }).click();
  await expect(page).toHaveURL(/\/tote-wall\/build$/);
});

test('ST03_AC4 a screen wake lock is held while the player shows and released when the tab is hidden', async ({ page }) => {
  await page.addInitScript(() => {
    const log: string[] = [];
    (window as unknown as { wakeLog: string[] }).wakeLog = log;
    Object.defineProperty(navigator, 'wakeLock', {
      configurable: true,
      value: { request: async () => (log.push('held'), { release: async () => void log.push('released') }) },
    });
  });
  await open(page);
  const log = () => page.evaluate(() => (window as unknown as { wakeLog: string[] }).wakeLog);
  await expect.poll(log).toEqual(['held']);
  await page.evaluate(() => {
    Object.defineProperty(document, 'visibilityState', { configurable: true, value: 'hidden' });
    document.dispatchEvent(new Event('visibilitychange'));
  });
  await expect.poll(log).toEqual(['held', 'released']);
});

test('ST03_AC5 with reduced motion the next step lands at once', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await open(page);
  const canvas = page.locator('app-parts-viewer canvas');
  for (let i = 0; i < 6; i++) await page.keyboard.press('ArrowRight');
  await page.waitForTimeout(150);
  const soon = await canvas.screenshot();
  expect((await settled(canvas)).equals(soon)).toBe(true);
});

test('ST03_AC6 a drag on the model turns it and the step stays', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await open(page);
  const canvas = page.locator('app-parts-viewer canvas');
  const before = await settled(canvas);
  const box = (await canvas.boundingBox())!;
  const y = box.y + box.height / 2;
  await page.mouse.move(box.x + box.width * 0.7, y);
  await page.mouse.down();
  await page.mouse.move(box.x + box.width * 0.2, y, { steps: 8 });
  await page.mouse.up();
  expect((await settled(canvas)).equals(before)).toBe(false);
  await expect(announced(page)).toHaveText(new RegExp(`^Step 1 of ${total}: `));
});

test('ST03 the view buttons turn the model', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await open(page);
  const canvas = page.locator('app-parts-viewer canvas');
  // The page scrolls when a button is pressed, and a picture of the canvas follows the scroll: take each from the top.
  const picture = async () => {
    await page.evaluate(() => scrollTo(0, 0));
    return settled(canvas);
  };
  const start = await picture();
  const pictures = [start];
  for (const view of ['Front', 'Side', 'Top']) {
    await page.getByRole('button', { name: view, exact: true }).click();
    await expect(page.getByRole('button', { name: view, exact: true })).toHaveAttribute('aria-pressed', 'true');
    const next = await picture();
    expect(pictures.some((p) => p.equals(next)), view).toBe(false);
    pictures.push(next);
  }
  await page.getByRole('button', { name: 'Reset view' }).click();
  expect((await picture()).equals(start)).toBe(true);
});

test('ST03 Show finished holds while a mouse presses it and toggles for a tap or the keyboard', async ({ page, isMobile }) => {
  await open(page);
  const finished = page.getByRole('button', { name: 'Show finished' });
  if (isMobile) {
    await finished.tap();
    await expect(finished).toHaveAttribute('aria-pressed', 'true');
    await finished.tap();
  } else {
    await finished.hover();
    await page.mouse.down();
    await expect(finished).toHaveAttribute('aria-pressed', 'true');
    await page.mouse.up();
    await expect(finished).toHaveAttribute('aria-pressed', 'false');
    await finished.focus();
    await page.keyboard.press('Enter');
    await expect(finished).toHaveAttribute('aria-pressed', 'true');
    await page.keyboard.press('Enter');
  }
  await expect(finished).toHaveAttribute('aria-pressed', 'false');
});

test('ST03 a phase button jumps to its first step, and the phone also works turned sideways', async ({ page, isMobile }, info) => {
  await open(page);
  await page.locator('.phase').nth(2).click();
  await expect(page.locator('.phase').nth(2)).toHaveAttribute('aria-current', 'step');
  if (isMobile) {
    await page.setViewportSize({ width: 812, height: 375 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(812);
    await settled(page.locator('app-parts-viewer canvas'));
    await page.screenshot({ path: `test-results/shots/${info.project.name}-steps-landscape.png` });
  }
});

test('ST03 without WebGL the card still works and says each step lists its parts', async ({ page }) => {
  await page.addInitScript(() => {
    HTMLCanvasElement.prototype.getContext = () => null;
  });
  await page.goto('/tote-wall/build/steps');
  await expect(page.locator('.nogl')).toContainText('Each step lists the parts it uses');
  await expect(page.locator('.uses').first()).toBeVisible();
  await page.keyboard.press('ArrowRight');
  await expect(announced(page)).toHaveText(new RegExp(`^Step 2 of ${total}: `));
});

test('DF007_AC1 on a short phone every caution sits above Next, and the next step starts at its top', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'a phone layout');
  await page.setViewportSize({ width: 375, height: 667 });
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await open(page);
  let cautions = 0;
  for (let n = 1; n <= total; n++) {
    await expect(announced(page)).toHaveText(new RegExp(`^Step ${n} of ${total}: `));
    const next = page.locator('.nav .btn-orange');
    const caution = page.locator('.note.caution');
    if (await caution.count()) {
      cautions++;
      await next.scrollIntoViewIfNeeded();
      const [c, b] = [(await caution.boundingBox())!, (await next.boundingBox())!];
      expect(c.y + c.height, `step ${n}`).toBeLessThanOrEqual(b.y);
    }
    if (n === total) break;
    await next.click();
    expect(await page.locator('.player').evaluate((el) => el.getBoundingClientRect().top), `after step ${n}`).toBeGreaterThanOrEqual(0);
  }
  expect(cautions).toBe(build.steps.filter((s) => 'caution' in s && s.caution).length);
  expect(cautions).toBeGreaterThan(0);
});

// EP-Builds-and-Guide/CR-16: step 2 is given a layout here, since no recorded plan sends one. Two plywood sheets flat on
// the floor, with a small block at each far corner to show the frame takes in the whole layout.
const slab = (id: string, x: number, z: number, long: number, wide: number) => ({
  ...build.parts[0], id, role: 'context', step: null, shape: 'box', appearance: 'lumber', cuts: [], rotation: null, movesWith: null, explode: null,
  orientation: { x: 'length', y: 'thickness', z: 'width' }, length: long, width: wide, thickness: 0.75,
  min: { x, y: 0, z }, size: { x: long, y: 0.75, z: wide },
});
const corners = [['a', 0, 0], ['b', 194, 0], ['c', 0, 46], ['d', 194, 46]] as const;
const layout = [slab('left', 0, 0, 96, 48), slab('right', 100, 0, 96, 48), ...corners.map(([id, x, z]) => slab(id, x, z, 2, 2))];

async function openWithLayout(page: Page) {
  const answer = { ...build, steps: build.steps.map((s, i) => (i === 1 ? { ...s, layout } : s)) };
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({ json: answer }));
  await open(page);
}

/** Where the scene draws a part, in canvas pixels; empty when it isn't drawn. */
const locate = (page: Page, id: string) =>
  page.locator('app-parts-viewer canvas').evaluate((el, part) => {
    el.dispatchEvent(new CustomEvent('c1x:locate', { detail: part }));
    return (el as HTMLElement).dataset['at'] ?? '';
  }, id);

test('CR16_AC1 CR16_AC3 a step with a layout shows only its parts, all inside the model area', async ({ page, isMobile }, info) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  if (isMobile) await page.setViewportSize({ width: 390, height: 844 });
  await openWithLayout(page);
  await page.keyboard.press('ArrowRight');
  const canvas = page.locator('app-parts-viewer canvas');
  await settled(canvas);
  const box = (await canvas.boundingBox())!;
  for (const part of layout) {
    const at = await locate(page, `layout:${part.id}`);
    expect(at, part.id).not.toBe('');
    const [x, y] = at.split(',').map(Number);
    expect(x > 0 && x < box.width && y > 0 && y < box.height, `${part.id} at ${at}`).toBe(true);
  }
  for (const part of build.parts) expect(await locate(page, part.id), part.id).toBe('');
  await expect(page.locator('app-parts-viewer .dimension').first()).toBeHidden();
  await page.screenshot({ path: `test-results/shots/${info.project.name}-steps-layout.png` });
});

test('CR16_AC2 leaving a layout step, either way, draws the build as if the layout had never been shown', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  const canvas = page.locator('app-parts-viewer canvas');
  // Where each build part is drawn. Places, not pictures: a software renderer doesn't repeat a picture byte for byte.
  const drawn = async () => {
    await settled(canvas);
    const places: Record<string, number[]> = {};
    for (const { id } of build.parts) {
      const at = await locate(page, id);
      if (at) places[id] = at.split(',').map(Number);
    }
    return places;
  };
  const expectSame = async (was: Record<string, number[]>) => {
    const now = await drawn();
    expect(Object.keys(now)).toEqual(Object.keys(was));
    for (const [id, [x, y]] of Object.entries(was)) {
      expect(Math.max(Math.abs(now[id][0] - x), Math.abs(now[id][1] - y)), id).toBeLessThanOrEqual(1);
    }
    for (const part of layout) expect(await locate(page, `layout:${part.id}`), part.id).toBe('');
  };
  // Without a layout: steps 1 and 3 as they are normally drawn.
  await open(page);
  const first = await drawn();
  await page.keyboard.press('ArrowRight');
  await page.keyboard.press('ArrowRight');
  const third = await drawn();
  expect(Object.keys(first).length).toBeGreaterThan(0);
  await page.evaluate(() => localStorage.clear());

  await openWithLayout(page);
  await page.keyboard.press('ArrowRight'); // the layout step
  await page.keyboard.press('ArrowRight');
  await expectSame(third);
  await page.keyboard.press('ArrowLeft'); // back onto it
  await page.keyboard.press('ArrowLeft');
  await expectSame(first);
});
