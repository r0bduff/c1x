import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { showView, swipe } from './helpers';
import standard from '../src/testing/fixtures/tote-wall-default.json';
import larger from '../src/testing/fixtures/tote-wall-5x5.json';
import overHeight from '../src/testing/fixtures/tote-wall-over-height.json';

test.describe.configure({ timeout: 120_000 }); // software WebGL on CI

const plan = '/tote-wall';
const zoom = (page: Page) => page.getByRole('group', { name: 'Zoom', exact: true });
const zoomIn = (page: Page) => zoom(page).getByRole('button', { name: 'Zoom in' });
const zoomOut = (page: Page) => zoom(page).getByRole('button', { name: 'Zoom out' });
const reset = (page: Page) => page.getByRole('button', { name: 'Reset view' });
const press = (button: Locator, touch: boolean) => touch ? button.tap() : button.click();

async function open(page: Page, path = plan, reduced = true) {
  await page.emulateMedia({ reducedMotion: reduced ? 'reduce' : 'no-preference' });
  await page.goto(path);
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
  const canvas = page.locator('app-parts-viewer canvas[data-ready]').first();
  await expect(canvas).toBeVisible();
  return canvas;
}

function camera(canvas: Locator) {
  return canvas.evaluate((el: HTMLCanvasElement) => {
    el.dispatchEvent(new CustomEvent('c1x:camera'));
    const { x, y, z } = JSON.parse(el.dataset['direction']!);
    const { distance, fitted } = JSON.parse(el.dataset['distance']!);
    return { yaw: -Math.atan2(x, z), tilt: Math.asin(y), distance, fitted, ratio: distance / fitted };
  });
}

type Point = { x: number; y: number };
async function point(canvas: Locator, across = 0.45, down = 0.7) {
  const box = (await canvas.boundingBox())!;
  return { x: box.x + box.width * across, y: box.y + box.height * down };
}

async function drag(page: Page, from: Point, dx: number, dy: number) {
  await page.mouse.move(from.x, from.y);
  await page.mouse.down();
  await page.mouse.move(from.x + dx, from.y + dy, { steps: 2 });
  await page.mouse.up();
}

async function pair(page: Page, at: Point, { span = 25, endSpan = span, dy = 0, firstOnTarget = false } = {}) {
  const cdp = await page.context().newCDPSession(page);
  const centre = at.x + (firstOnTarget ? span : 0);
  const points = (half: number, y: number) => [
    { x: centre - half, y, id: 1 }, { x: centre + half, y, id: 2 },
  ];
  const start = points(span, at.y);
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: start.slice(0, 1) });
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: start });
  for (let i = 1; i <= 5; i++) {
    await cdp.send('Input.dispatchTouchEvent', {
      type: 'touchMove', touchPoints: points(span + (endSpan - span) * i / 5, at.y + dy * i / 5),
    });
  }
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await cdp.detach();
}

async function zoomByGesture(canvas: Locator, touch: boolean, factor: number) {
  const page = canvas.page();
  const at = await point(canvas);
  if (touch) {
    // Keep the smaller half-span at 15 px so both fingers fit inside the phone frame for these zooms.
    await pair(page, at, { span: 15 * Math.max(1, factor), endSpan: 15 * Math.max(1, 1 / factor) });
  } else {
    await page.mouse.move(at.x, at.y);
    await page.mouse.wheel(0, 100 * Math.log(factor) / Math.log(1.1));
  }
}

test('CR21_AC1 desktop drag tilts at 0.01 rad per px and stops at both ends', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop mouse');
  const canvas = await open(page);
  const start = await camera(canvas);
  await drag(page, await point(canvas), 0, -100);
  await expect.poll(async () => (await camera(canvas)).tilt).toBeCloseTo(start.tilt + 1, 2);
  await drag(page, await point(canvas), 0, -100);
  await expect.poll(async () => (await camera(canvas)).tilt).toBeCloseTo(89 * Math.PI / 180, 4);
  await drag(page, await point(canvas, 0.45, 0.2), 0, 200);
  await expect.poll(async () => (await camera(canvas)).tilt).toBe(0);
});

test('CR21_AC2 desktop wheel zooms until the limit and then scrolls the page', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop wheel');
  const canvas = await open(page);
  const at = await point(canvas);
  await page.mouse.move(at.x, at.y);
  await page.mouse.wheel(0, -100);
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(1 / 1.1, 4);
  await page.mouse.wheel(0, 1200);
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(2, 6);
  const scrolledFrom = await page.evaluate(() => scrollY);
  await page.mouse.wheel(0, 120);
  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(scrolledFrom);
});

test('CR21_AC3 touch pinch, two-finger tilt, sideways turn and one-finger page scroll', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone touch');
  const canvas = await open(page);
  const start = await camera(canvas);
  await pair(page, await point(canvas), { endSpan: 50 });
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(0.5, 2);
  const from = await point(canvas);
  await pair(page, from, { dy: -50 });
  const tilt = start.tilt + 0.5;
  await expect.poll(async () => (await camera(canvas)).tilt).toBeCloseTo(tilt, 2);
  await swipe(page, from, { x: from.x + 70, y: from.y });
  await expect.poll(async () => (await camera(canvas)).yaw).toBeCloseTo(start.yaw + 0.7, 1);
  const scrolledFrom = await page.evaluate(() => scrollY);
  await swipe(page, from, { x: from.x, y: from.y - 130 });
  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(scrolledFrom);
  expect((await camera(canvas)).tilt).toBeCloseTo(tilt, 2);
});

test('CR21_AC4 the zoom buttons step by 0.8 and 1.25 and disable at the limits', async ({ page, isMobile }) => {
  const canvas = await open(page);
  await press(zoomIn(page), isMobile);
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(0.8, 4);
  await press(zoomOut(page), isMobile);
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(1, 4);
  // Start one press away from each stop so the test exercises both button clamps without repeated WebGL input waits.
  await zoomByGesture(canvas, isMobile, 0.3);
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(0.3, 2);
  await press(zoomIn(page), isMobile);
  await expect(zoomIn(page)).toBeDisabled();
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(0.25, 6);
  await zoomByGesture(canvas, isMobile, 7.2); // 0.25 × 7.2 = 1.8
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(1.8, 1);
  await press(zoomOut(page), isMobile);
  await expect(zoomOut(page)).toBeDisabled();
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(2, 6);
});

test('CR21_AC5 Reset restores the initial camera and the spin stays stopped', async ({ page, isMobile }) => {
  const canvas = await open(page, plan, false);
  const initial = standard.defaultView;
  const startYaw = initial ? -Math.atan2(initial.x, initial.z) : -0.5;
  const startTilt = initial ? Math.atan2(initial.y, Math.hypot(initial.x, initial.z)) : Math.atan(0.29);
  const at = await point(canvas);
  if (isMobile) {
    await swipe(page, at, { x: at.x + 50, y: at.y });
    await pair(page, at, { endSpan: 35, dy: -60 });
  } else {
    await drag(page, at, 50, -60);
    await press(zoomIn(page), false);
  }
  await expect.poll(async () => (await camera(canvas)).ratio).toBeLessThan(0.9);
  await expect.poll(async () => (await camera(canvas)).tilt).toBeGreaterThan(startTilt + 0.3);
  await press(reset(page), isMobile);
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(1, 6);
  await expect.poll(async () => (await camera(canvas)).tilt).toBeCloseTo(startTilt, 4);
  await expect.poll(async () => (await camera(canvas)).yaw).toBeCloseTo(startYaw, 4);
  await page.waitForTimeout(500);
  expect((await camera(canvas)).yaw).toBeCloseTo(startYaw, 4);
});

test('CR21_AC6 step player keeps its camera chips and its Reset view also resets zoom', async ({ page, isMobile }, info) => {
  const canvas = await open(page, '/tote-wall/build/steps');
  await expect(zoom(page).getByRole('button')).toHaveCount(2);
  const start = await camera(canvas);
  await canvas.locator('..').locator('..').screenshot({ path: `test-results/shots/cr21-${info.project.name}-steps.png` });
  await press(zoomIn(page), isMobile);
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(0.8, 4);
  await press(page.getByRole('button', { name: 'Top', exact: true }), isMobile);
  await expect.poll(async () => (await camera(canvas)).tilt).toBeGreaterThan(start.tilt);
  await press(reset(page), isMobile);
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(1, 6);
  expect((await camera(canvas)).tilt).toBeCloseTo(start.tilt, 4);
  await page.getByRole('button', { name: /^Next/ }).click();
  await page.reload();
  await expect(page.getByText('Pick up at step 2?', { exact: true })).toBeVisible();
  await expect(zoom(page)).toBeHidden();
  await page.getByRole('button', { name: 'Pick up at step 2' }).click();
  await expect(zoom(page)).toBeVisible();
});

test('CR21_AC7 the Updating cue stays below the unobstructed corner controls', async ({ page, isMobile }, info) => {
  const canvas = await open(page);
  const frame = page.locator('.frame').first();
  const cue = frame.locator('.updating');
  const { promise, resolve } = Promise.withResolvers<void>();
  await page.route('**/api/v1/plans/tote-wall/configure', async (route) => {
    await promise;
    await route.fallback();
  });
  try {
    await page.getByRole('button', { name: /^Closet,/ }).click();
    await expect(cue).toHaveText('Updating');
    // Keep the fixed UAT banner outside the shot and check hit targets without clicking during the pending request.
    await frame.evaluate(el => el.scrollIntoView({ block: 'center', behavior: 'instant' }));
    const buttons = zoom(page).getByRole('button');
    await expect(buttons).toHaveCount(3);
    expect(await buttons.evaluateAll(items => items.every(button => {
      const { x, y, width, height } = button.getBoundingClientRect();
      return button.contains(document.elementFromPoint(x + width / 2, y + height / 2));
    }))).toBe(true);
    const box = (await canvas.boundingBox())!;
    const group = (await zoom(page).boundingBox())!;
    const label = (await cue.boundingBox())!;
    expect(group.y - box.y).toBeCloseTo(12, 0);
    expect(box.x + box.width - group.x - group.width).toBeCloseTo(12, 0);
    expect([group.width, group.height]).toEqual(isMobile ? [44, 148] : [148, 44]);
    expect(label.y).toBeGreaterThan(group.y + group.height);
    expect(box.y + box.height - label.y - label.height).toBeCloseTo(20, 0);
    for (const dimension of await frame.locator('.dimension:visible, .limit:visible').all()) {
      const bounds = (await dimension.boundingBox())!;
      expect(bounds.x + bounds.width <= group.x || bounds.x >= group.x + group.width ||
        bounds.y + bounds.height <= group.y || bounds.y >= group.y + group.height).toBe(true);
    }
    await frame.screenshot({ path: `test-results/shots/cr21-${info.project.name}-plan.png` });
  } finally {
    resolve();
  }
  await expect(cue).toHaveText('');
});

test('CR21_AC8 a two-finger gesture starting on a tote does not pull it out', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone touch');
  const canvas = await open(page);
  await showView(page, 'Front');
  const at = await canvas.evaluate((el: HTMLCanvasElement) => {
    el.dispatchEvent(new CustomEvent('c1x:locate', { detail: 'tote-b2-r4' }));
    const [x, y] = el.dataset['at']!.split(',').map(Number);
    const box = el.getBoundingClientRect();
    return { x: box.left + x, y: box.top + y };
  });
  await pair(page, at, { firstOnTarget: true, endSpan: 27 });
  await expect.poll(async () => (await camera(canvas)).ratio).toBeLessThan(1);
  await expect(page.getByRole('dialog')).toBeHidden();
});

test('CR21_AC9 resizing preserves yaw, tilt and half the new fitted distance', async ({ page, isMobile }) => {
  const canvas = await open(page);
  const at = await point(canvas);
  if (isMobile) {
    await swipe(page, at, { x: at.x + 50, y: at.y });
    await pair(page, at, { endSpan: 50, dy: -50 });
  } else {
    await drag(page, at, 50, -50);
    await zoomByGesture(canvas, false, 0.5);
  }
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(0.5, 2);
  const before = await camera(canvas);
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({
    json: { ...larger, defaultView: { x: 0, y: 1, z: 0 } },
  }));
  await page.getByRole('button', { name: /^Closet,/ }).click();
  await expect.poll(async () => (await camera(canvas)).fitted).not.toBeCloseTo(before.fitted, 0); // refitted at this turn and tilt
  const after = await camera(canvas);
  expect(after.distance / after.fitted).toBeCloseTo(0.5, 2);
  expect(after.yaw).toBeCloseTo(before.yaw, 4);
  expect(after.tilt).toBeCloseTo(before.tilt, 4);
});

test('CR21_AC10 the Home hero has no zoom controls and ignores tilt, wheel and pinch', async ({ page, isMobile }) => {
  const canvas = await open(page, '/');
  await expect(zoom(page)).toHaveCount(0);
  const before = await camera(canvas);
  const at = await point(canvas);
  if (isMobile) await pair(page, at, { endSpan: 45, dy: -30 });
  else {
    await drag(page, at, 0, -70);
    await page.mouse.wheel(0, -100);
  }
  expect(await camera(canvas)).toEqual(before);
});

test('CR21 a label behind the zoomed-in camera hides, and comes back on Reset', async ({ page, isMobile }) => {
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({ json: { ...standard, checks: [{
    ...overHeight.checks.find((c) => c.limit)!, status: 'ok',
    limit: { axis: 'x', value: 240, valueText: '240"', label: 'Max width' },
  }] } }));
  const canvas = await open(page);
  const label = page.locator('section.model app-parts-viewer .limit').first();
  await showView(page, 'Side'); // the camera looks along the width, from the limit's side
  await expect(label).toBeVisible();
  await zoomByGesture(canvas, isMobile, 0.2);
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(0.25, 6);
  await expect(label).toBeHidden();
  await press(reset(page), isMobile);
  await expect(label).toBeVisible();
});

test('CR21 build page controls support the keyboard and are hidden in print', async ({ page }, info) => {
  const canvas = await open(page, '/tote-wall/build');
  await expect(zoom(page).getByRole('button')).toHaveCount(3);
  await canvas.locator('..').locator('..').screenshot({ path: `test-results/shots/cr21-${info.project.name}-build.png` });
  await zoomIn(page).focus();
  await page.keyboard.press('Enter');
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(0.8, 4);
  await page.keyboard.press('Tab');
  await expect(zoomOut(page)).toBeFocused();
  await page.keyboard.press('Space');
  await expect.poll(async () => (await camera(canvas)).ratio).toBeCloseTo(1, 6);
  await page.emulateMedia({ media: 'print' });
  await expect(zoom(page)).toBeHidden();
});
