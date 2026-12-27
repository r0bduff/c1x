// EP-Home-and-About/ST-03 and CR-07: the Plans page and its cards in a real browser, run as `phone` and `desktop`.
// The shared plans.json holds one plan, so tests that need more answer the list themselves.
// Screenshots: test-results/shots/<size>-plans.png.
import type { Page } from '@playwright/test';
import build from '../src/testing/fixtures/tote-wall-default.json';
import plans from '../src/testing/fixtures/plans.json';
import { expect, test } from './fixtures';

const tote = plans[0];
const more = (id: string, name: string, area: string, extra = {}) => ({ ...tote, id, name, area, ...extra });
const fourPlans = [
  tote,
  more('second-plan', 'Second plan', 'garage-and-home', { access: 'paid', priceCents: 1500, priceNowCents: 750, build: 'firstBuild' }),
  more('third-plan', 'Third plan', 'workshop', { access: 'paid', priceCents: 500, priceNowCents: 500 }),
  more('fourth-plan', 'Fourth plan', 'garden-and-yard', { access: 'paid', priceCents: 500, priceNowCents: 500 }),
];

/** Opens /plans with the API listing `list`; every plan's default build is the recorded TW-GC-01. */
async function open(page: Page, list: unknown[] = plans) {
  const asked: string[] = [];
  page.on('request', (r) => r.method() === 'POST' && asked.push(new URL(r.url()).pathname));
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: list }));
  await page.route('**/api/v1/plans/*/configure', (route) => route.fulfill({ json: build }));
  await page.goto('/plans');
  await expect(page.locator('.cards .card').first()).toBeVisible();
  return asked;
}

/** Scrolls each card into view in turn (a picture loads only once its card is near) until its picture is there. */
async function drawAll(page: Page) {
  for (const card of await page.locator('.cards .card').all()) {
    await card.scrollIntoViewIfNeeded();
    await expect(card.locator('img')).toBeVisible();
  }
}

const sidewaysScroll = (page: Page) =>
  page.evaluate((w) => Math.max(0, document.documentElement.scrollWidth - w), page.viewportSize()!.width);

test('ST03_AC1 HA-D19 the tote wall card shows its label, drawing, name, blurb, skill and time and button; the page its title and header link', async ({ page }) => {
  await open(page);
  const card = page.locator('.cards .card').first();
  await expect(page).toHaveTitle('Woodworking Plans · Cut Once');
  await expect(page.locator('app-site-header [aria-current="page"]')).toHaveText('Plans');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Plans');
  for (const words of ['Free plan', tote.summary, 'Beginner · One weekend', 'Plan this project']) {
    await expect(card.getByText(words, { exact: true })).toBeVisible();
  }
  await expect(page.getByRole('link', { name: tote.name, exact: true })).toHaveAttribute('href', '/tote-wall');
  await expect(card.getByRole('img', { name: 'Drawing of the tote storage wall' })).toHaveJSProperty('naturalWidth', 1600);
  await expect(page.getByRole('group', { name: 'Show plans for' })).toHaveCount(0);
});

test('ST03_AC2 CR07_AC4 a click on the picture opens the plan page', async ({ page }) => {
  await open(page);
  await drawAll(page);
  await page.locator('.cards .card img').click();
  await expect(page).toHaveURL(/\/tote-wall$/);
});

test('ST03_AC3 the area buttons: pressing one shows only that area', async ({ page }) => {
  await open(page, fourPlans);
  const buttons = page.getByRole('group', { name: 'Show plans for' }).getByRole('button');

  await expect(buttons).toHaveText(['All plans', 'Garage and home', 'Workshop', 'Garden and yard']);
  await expect(buttons.first()).toHaveAttribute('aria-pressed', 'true');
  await expect(page.getByText('Showing all 4 plans')).toBeAttached();
  await buttons.nth(2).click();
  await expect(page.locator('.cards .card')).toHaveCount(1);
  await expect(page.getByText('Showing 1 workshop plan')).toBeAttached();
  await expect(buttons.nth(2)).toHaveAttribute('aria-pressed', 'true');
});

test('HA-D19 only a plan with no drawing asks for its default build, once', async ({ page }) => {
  const asked = await open(page, fourPlans);
  await drawAll(page);
  expect(asked.filter((path) => path.endsWith('/configure')).sort()).toEqual(fourPlans.slice(1).map((p) => `/api/v1/plans/${p.id}/configure`).sort());
});

test('ST01_AC6 with four cards, none of the pictures keeps a 3D drawing surface (at most one is allowed)', async ({ page }) => {
  await open(page, fourPlans);
  await drawAll(page);

  await expect(page.locator('.cards .card img')).toHaveCount(4);
  const held = await page.locator('.cards .card canvas').evaluateAll(
    (canvases) =>
      canvases.filter((c) => {
        const gl = (c as HTMLCanvasElement).getContext('webgl2'); // the one it was drawn with, or null if it never had one
        return gl && !gl.isContextLost();
      }).length,
  );
  expect(held).toBeLessThanOrEqual(1);
});

test('ST03_AC6 CR07_AC7 layout: three across under a free card as wide as the page, or one column; buttons, no sideways scroll', async ({
  page,
  isMobile,
}, info) => {
  await open(page, fourPlans);
  await drawAll(page);
  await page.evaluate(() => scrollTo(0, 0));
  const cards = await page.locator('.cards .card').all();
  const boxes = await Promise.all(cards.map(async (c) => (await c.boundingBox())!));
  const width = page.viewportSize()!.width;

  if (isMobile) {
    expect(new Set(boxes.map((b) => Math.round(b.x))).size).toBe(1); // one column
    expect(boxes[1].y).toBeGreaterThan(boxes[0].y + boxes[0].height - 1);
    const row = page.getByRole('group', { name: 'Show plans for' });
    expect(await row.evaluate((e) => e.scrollWidth > e.clientWidth)).toBe(true); // the row scrolls inside itself
  } else {
    expect(boxes[0].width).toBeGreaterThan(boxes[2].width * 3); // the free plan's, with the other three under it
    expect(new Set(boxes.slice(1).map((b) => Math.round(b.y))).size).toBe(1);
  }
  for (const b of boxes) expect(b.x + b.width).toBeLessThanOrEqual(width);
  for (const card of cards) expect((await card.locator('.btn').boundingBox())!.height).toBeGreaterThanOrEqual(44);
  expect(await sidewaysScroll(page)).toBe(0);
  for (const button of await page.getByRole('group', { name: 'Show plans for' }).getByRole('button').all()) {
    expect((await button.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  }
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plans.png`, fullPage: true });
});

test('ST03_AC6 phone: nothing is wider than the screen at 360 and 375', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  for (const width of [375, 360]) {
    await page.setViewportSize({ width, height: 812 });
    await open(page, fourPlans);
    await drawAll(page);
    expect(await sidewaysScroll(page)).toBe(0);
    await page.unrouteAll();
  }
});
