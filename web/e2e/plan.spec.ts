// EP-Plan-Page/ST-01: the plan page frame, in a real browser at phone (375 x 812, touch) and desktop (1280 x 800).
// The drag-turns-it and swipe-scrolls halves of AC5 are the /tote-wall tests in parts-viewer.spec.ts; the
// dimension lines and tap-a-tote half of AC6 is dimension-lines.spec.ts and tote-pull.spec.ts (their view buttons
// are now the canvas's c1x:set-view event: showView in helpers.ts).
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';

test.describe.configure({ timeout: 60_000 }); // software WebGL screenshots (parts-viewer.spec.ts)

async function open(page: Page) {
  await page.goto('/tote-wall');
  await expect(page.locator('app-env-banner')).toBeVisible();
  await page.locator('.frame canvas').scrollIntoViewIfNeeded();
  const canvas = page.locator('.frame canvas[data-ready]');
  await expect(canvas).toBeVisible();
  await page.evaluate(() => scrollTo(0, 0));
  return canvas;
}

const box = async (page: Page, selector: string) => (await page.locator(selector).boundingBox())!;

test('ST01_AC1 the page shows the back link, the steps, the model, its hint and the summary', async ({ page }) => {
  await open(page);

  await expect(page.getByRole('link', { name: '← See all plans' })).toHaveAttribute('href', '/plans');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Tote Wall');
  await expect(page.locator('ol li')).toHaveText(['1 Plan', '2 Build Coming soon']);
  await expect(page.locator('ol li[aria-current="step"]')).toHaveText('1 Plan');
  await expect(page.locator('ol a')).toHaveCount(0); // Build is not a link yet
  await expect(page.locator('.frame-hint')).toHaveText('Drag to turn');
  await expect(page.locator('.summary')).toHaveText('91 1/2" Wide · 20 Totes · 84 1/2" Tall · 31 1/2" Deep · 8\' Boards'); // feet and inches since EP-Plan-Engine/CR-13
  await expect(page.getByRole('button', { name: /^(3D|Front|Side)$/ })).toHaveCount(0);
  await expect(page).toHaveTitle('Tote Wall · C1X');
});

test('ST01_AC2 an address that is not a plan shows the 404 and asks for no plan', async ({ page }) => {
  const asked: string[] = [];
  page.on('request', (r) => /\/api\/v1\/plans\/./.test(r.url()) && asked.push(r.url()));
  for (const path of ['/no-such-page', '/share']) {
    await page.goto(path);
    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Measured twice. Still not here.');
    await expect(page.locator('app-parts-viewer')).toHaveCount(0);
  }
  expect(asked).toEqual([]);
  await expect(page).toHaveTitle('Page not found · C1X');
});

test('ST01_AC5 phone: one column, model first, square, no sideways scroll, 44 px targets', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  for (const width of [375, 360]) {
    await page.setViewportSize({ width, height: 812 });
    await open(page);
    const order = ['a.back', 'h1', '.model', '.summary'];
    const boxes = await Promise.all(order.map((s) => box(page, s)));
    expect(boxes[1].y, 'h1 below the top row').toBeGreaterThanOrEqual(boxes[0].y + boxes[0].height);
    expect(boxes[2].y, 'model below h1').toBeGreaterThanOrEqual(boxes[1].y + boxes[1].height);
    const frame = await box(page, '.frame');
    expect(frame.width / frame.height).toBeCloseTo(1, 1);
    expect(frame.width).toBeGreaterThan(width - 40); // as wide as the column
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
    for (const target of ['a.back', 'ol li']) {
      for (const b of await page.locator(target).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().height))) {
        expect(b, target).toBeGreaterThanOrEqual(44);
      }
    }
  }
});

test('ST01_AC5 desktop: the model on the left, a column for the settings on the right', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop only');
  await open(page);
  const model = await box(page, '.model');
  const frame = await box(page, '.frame');
  const side = await box(page, '.layout > .column:last-child');

  expect(side.x).toBeGreaterThanOrEqual(model.x + model.width);
  expect(side.width).toBeGreaterThan(300);
  expect(side.y).toBe(model.y);
  expect(frame.width / frame.height).toBeCloseTo(16 / 9, 1);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(1280);
});

test('ST07_AC4 Shopping list card and Save design note are in place and readable, no sideways scroll', async ({
  page,
  isMobile,
}, info) => {
  await open(page);
  const card = page.locator('section.shopping');
  await expect(card.getByRole('heading', { name: 'Shopping list' })).toBeVisible();
  await expect(card.getByText('Coming soon')).toBeVisible();
  await expect(card.locator('.outline')).toBeVisible();

  expect((await box(page, 'button.pill')).height).toBeGreaterThanOrEqual(44);
  await expect(page.locator('.save-note')).toHaveCount(0);
  await page.getByRole('button', { name: 'Save design' }).click();
  await expect(page.locator('.save-note')).toHaveText(/^\s*Saving designs is coming in the next release\./);
  const pill = await box(page, 'button.pill');
  expect((await box(page, '.save-note')).y).toBeGreaterThanOrEqual(pill.y + pill.height); // under the button
  expect(await page.locator('body').innerText()).not.toContain('$');

  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
  const model = await box(page, '.model');
  const shopping = await box(page, '.shopping');
  if (isMobile) expect(shopping.y).toBeGreaterThanOrEqual(model.y + model.height); // below the model
  else expect(shopping.x).toBeGreaterThanOrEqual(model.x + model.width); // right column
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-save-note.png`, fullPage: true }); // for the PR
});
