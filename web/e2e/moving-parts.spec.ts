// EP-Model-Viewer/CR-17: Open and Close on the plan page, at phone (375 x 812, touch) and desktop (1280 x 800). The
// configure answer is the endpoint's recording of the engine's moving-parts test plan (a hinged lid and a drawer).
// The exact poses are measured in viewer/moving-parts.spec.ts.
import type { Locator, Page } from '@playwright/test';
import { join } from 'node:path';
import { expect, savedAs, test } from './fixtures';
import { modelBounds, settled, showView } from './helpers';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

const open = (page: Page) => page.getByRole('button', { name: 'Open', exact: true });
const close = (page: Page) => page.locator('.watch').getByRole('button', { name: 'Close', exact: true });

/** The plan page drawing the test plan, turned to the 3D view so the spin has stopped. */
async function openPage(page: Page, reduced = false) {
  await page.emulateMedia({ reducedMotion: reduced ? 'reduce' : 'no-preference' });
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ path: join(__dirname, '../src/testing/fixtures/moving-parts.json') }),
  );
  await page.goto('/tote-wall');
  // The UAT bar sticks to the top and would sit over the canvas pictures the in-frame check reads.
  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
  const canvas = page.locator('section.model canvas[data-ready]');
  await canvas.scrollIntoViewIfNeeded();
  await expect(open(page)).toBeVisible();
  await showView(page, '3D');
  await settled(canvas);
  return canvas;
}

/** Where each part is on the canvas, to the nearest pixel. */
async function placesOf(canvas: Locator) {
  await settled(canvas);
  const places: Record<string, string> = {};
  for (const id of ['back', 'lid', 'drawer']) {
    await canvas.evaluate((el, part) => el.dispatchEvent(new CustomEvent('c1x:locate', { detail: part })), id);
    const [x, y] = (await canvas.getAttribute('data-at'))!.split(',').map(Number);
    places[id] = `${Math.round(x)},${Math.round(y)}`;
  }
  return places;
}

/** Every part is back where it was. The camera eases in ever smaller steps, so a place on a rounding edge can read 1 px off. */
async function expectBack(canvas: Locator, closed: Record<string, string>) {
  const now = await placesOf(canvas);
  for (const id of Object.keys(closed)) {
    const [x, y] = now[id].split(',').map(Number);
    const [wasX, wasY] = closed[id].split(',').map(Number);
    expect(Math.max(Math.abs(x - wasX), Math.abs(y - wasY)), `${id}: ${closed[id]} then ${now[id]}`).toBeLessThanOrEqual(1);
  }
}

async function expectInFrame(canvas: Locator, picture?: Buffer) {
  const b = await modelBounds(canvas, picture);
  expect(b.x0).toBeGreaterThan(0);
  expect(b.y0).toBeGreaterThan(0);
  expect(b.x1).toBeLessThan(1);
  expect(b.y1).toBeLessThan(1);
}

test('CR17_AC1 AC2 AC3 AC7: Open swings the lid and pulls the drawer, Close puts every part back', async ({ page }, info) => {
  test.slow();
  const canvas = await openPage(page);
  expect((await open(page).boundingBox())!.height).toBeGreaterThanOrEqual(44); // a full-size tap target
  const closed = await placesOf(canvas);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-moving-closed.png`, fullPage: true });

  await open(page).click();
  await expectInFrame(canvas); // on the way
  await expect(close(page)).toBeVisible();
  const opened = await placesOf(canvas);
  expect(opened['back']).not.toBe(closed['back']); // the camera pulls back to hold what opened (CR-20)
  expect(opened['lid']).not.toBe(closed['lid']);
  expect(opened['drawer']).not.toBe(closed['drawer']);
  await expectInFrame(canvas);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-moving-open.png`, fullPage: true });

  await close(page).click();
  await expect(open(page)).toBeVisible();
  await expectBack(canvas, closed);
});

test('CR17_AC5 AC7: with reduced motion the press jumps to the other pose', async ({ page }) => {
  const canvas = await openPage(page, true);
  const closed = await placesOf(canvas);

  await open(page).click();
  await expect(close(page)).toBeVisible();
  const first = await canvas.screenshot();
  await page.waitForTimeout(300);
  expect((await canvas.screenshot()).equals(first)).toBe(true); // no movement left
  expect((await placesOf(canvas))['drawer']).not.toBe(closed['drawer']);
  await expectInFrame(canvas);

  await close(page).click();
  await expectBack(canvas, closed);
});

test('CR17_AC6: Watch it build from the open pose closes the moving parts first', async ({ page }) => {
  const canvas = await openPage(page);
  const closed = await placesOf(canvas);
  await open(page).click();
  await expect(close(page)).toBeVisible();

  await page.getByRole('button', { name: 'Watch it build' }).click();
  await expect(open(page)).toBeHidden(); // no Open or Close while it plays
  await page.getByRole('button', { name: 'Skip to the end' }).click();

  await expect(open(page)).toBeVisible();
  await expectBack(canvas, closed);
});

test('CR17_AC2 the build page has the same button under its model', async ({ page }, info) => {
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ path: join(__dirname, '../src/testing/fixtures/moving-parts.json') }),
  );
  await savedAs(page, 'moving-parts');
  await page.emulateMedia({ reducedMotion: 'reduce' }); // no spin, so the picture settles
  await page.goto('/tote-wall/build');
  const canvas = page.locator('section.model canvas[data-ready]');
  await page.locator('section.model canvas').scrollIntoViewIfNeeded();
  await expect(canvas).toBeVisible();
  expect((await open(page).boundingBox())!.height).toBeGreaterThanOrEqual(44);
  await open(page).click();
  await expect(page.locator('section.model').getByRole('button', { name: 'Close', exact: true })).toBeVisible();
  await settled(canvas);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-moving-build.png` });
});

test('CR17_AC4: the tote wall has no Open button', async ({ page }) => {
  await page.goto('/tote-wall');
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded();
  await expect(page.getByRole('button', { name: 'Watch it build' })).toBeVisible();
  await expect(open(page)).toHaveCount(0);
});
