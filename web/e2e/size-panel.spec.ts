// EP-Plan-Page/CR-11: the size panel (common sizes, Segmented choices, warnings with fixes) in a real browser at phone
// (375 x 812, touch) and desktop (1280 x 800). Screenshots: test-results/shots/<size>-size-panel*.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import detail from '../src/testing/fixtures/tote-wall-plan.json';
import health from '../src/testing/fixtures/health.json';
import first from '../src/testing/fixtures/tote-wall-default.json';
import overHeight from '../src/testing/fixtures/tote-wall-over-height.json';

const panel = (page: Page) => page.locator('app-plan-settings');
const shot = (page: Page, name: string, info: { project: { name: string } }) =>
  panel(page).screenshot({ path: `test-results/shots/${info.project.name}-size-panel${name}.png` });

async function open(page: Page, query = '') {
  await page.goto('/tote-wall' + query);
  await expect(panel(page).locator('.control').first()).toBeVisible();
}

test('CR11_AC2 CR11_AC9 common sizes: two to a row on a phone, 44 px tall, and Closet sets only bays and rows', async ({ page, isMobile }, info) => {
  await open(page, '?gap=2'); // a non-default gap, so the address shows whether it was kept
  await expect(panel(page).getByRole('heading', { name: 'Size your tote wall' })).toBeVisible();
  const sizes = panel(page).locator('.size');
  await expect(sizes).toHaveCount(detail.commonSizes.length);
  const boxes = await sizes.evaluateAll((els) => els.map((e) => e.getBoundingClientRect().toJSON()));
  for (const b of boxes) expect(b.height).toBeGreaterThanOrEqual(44);
  if (isMobile) {
    expect(boxes[0].y).toBe(boxes[1].y); // two to a row
    expect(boxes[2].y).toBeGreaterThan(boxes[0].y);
    expect(boxes[2].y).toBe(boxes[3].y);
  }
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(page.viewportSize()!.width);
  await shot(page, '-common-sizes', info);

  await panel(page).getByRole('button', { name: 'Closet, 3 x 4, 12 totes' }).click();
  await expect(panel(page).locator('#value-bays')).toHaveValue('3');
  await expect(panel(page).locator('#value-rows')).toHaveValue('4');
  await expect(panel(page).getByRole('button', { name: /^Closet/ })).toHaveAttribute('aria-pressed', 'true');
  await expect(panel(page).locator('#value-gap')).toHaveValue('2'); // nothing else moved
  await expect(page).toHaveURL(/[?&]bays=3(&|$)/);
  const address = new URL(page.url()).searchParams;
  expect([address.get('rows'), address.get('gap')]).toEqual(['4', '2']);
});

test('CR11_AC1 UAT with no commonSizes draws the sample with its tag; production draws no row', async ({ page }, info) => {
  const empty = { ...detail, commonSizes: [] };
  await page.route('**/api/v1/plans/tote-wall', (route) => route.fulfill({ json: empty }));

  await page.route('**/api/v1/health', (route) => route.fulfill({ json: { ...health, environment: 'UAT' } }));
  await open(page);
  await expect(panel(page).locator('.size')).toHaveCount(4);
  await expect(panel(page).getByRole('note', { name: 'Sample data' })).toHaveText('Sample');
  await shot(page, '-sample', info);

  await page.unroute('**/api/v1/health');
  await page.route('**/api/v1/health', (route) => route.fulfill({ json: { ...health, environment: 'Production' } }));
  await open(page);
  await expect(panel(page).locator('.size')).toHaveCount(0);
  await expect(panel(page).getByText('Start from a common size')).toHaveCount(0);
});

test('CR11_AC3 CR11_AC5 the failing check shows in the panel with its fix; its pill sets the inputs', async ({ page }, info) => {
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ json: route.request().postDataJSON()?.inputs?.rows === '4' ? { ...overHeight, checks: overHeight.checks.map((c) => ({ ...c, status: 'ok', fix: null })) } : overHeight }),
  );
  await open(page);
  const rows = panel(page).locator('.warning');
  await expect(rows).toHaveCount(2);
  await expect(rows.nth(1)).toContainText('Too tall for your ceiling');
  await expect(rows.nth(1)).toContainText('12 1/2" over');
  await expect(rows.nth(1)).toContainText('Drop to 4 rows to clear your 72" ceiling.');
  await expect(rows.nth(0).getByRole('button')).toHaveCount(0); // no fix, no pill
  // Under the controls, top to bottom, and inside the panel's width.
  const last = (await panel(page).locator('.control').last().boundingBox())!;
  const first = (await rows.nth(0).boundingBox())!;
  const second = (await rows.nth(1).boundingBox())!;
  expect(first.y).toBeGreaterThan(last.y);
  expect(second.y).toBeGreaterThan(first.y);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(page.viewportSize()!.width);
  await shot(page, '-warnings', info);

  const pill = rows.nth(1).getByRole('button', { name: 'Drop a row' });
  expect((await pill.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  await pill.click();
  await expect(panel(page).locator('#value-rows')).toHaveValue('4');
  await expect(panel(page).locator('.warning')).toHaveCount(0);
});

test('CR11_AC4 a build with nothing to warn about shows no list', async ({ page }) => {
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ json: { ...first, checks: first.checks.map((c) => ({ ...c, status: 'ok' })) } }),
  );
  await open(page);
  await expect(panel(page).locator('.warnings')).toHaveCount(0);
});

test('CR11_AC6 Mounting is a Segmented control with the current segment pressed', async ({ page }, info) => {
  await open(page);
  await panel(page).getByRole('button', { name: 'More options, Build' }).click();
  const mounting = panel(page).locator('[data-key="mounting"] .segmented');
  const segments = mounting.getByRole('button');
  await expect(segments).toHaveText(['Free-standing, braced', 'Screwed to the wall']);
  await expect(segments.nth(0)).toHaveAttribute('aria-pressed', 'true');
  for (const b of await segments.evaluateAll((els) => els.map((e) => e.getBoundingClientRect().toJSON()))) {
    expect(b.height).toBeGreaterThanOrEqual(44);
  }
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(page.viewportSize()!.width);
  await segments.nth(1).click();
  await expect(segments.nth(1)).toHaveAttribute('aria-pressed', 'true');
  await expect(segments.nth(0)).toHaveAttribute('aria-pressed', 'false');
  await shot(page, '-segmented', info);
});

test('CR11_AC8 the tote’s line is the response’s facts and note; a custom size shows none', async ({ page }) => {
  await open(page);
  const tote = panel(page).locator('[data-key="tote"]');
  await expect(tote.locator('.facts')).toContainText('Rim width 20 1/4"');
  await expect(tote.locator('.facts')).toContainText('Height with lid 14 1/2"');
  await expect(tote).toContainText('Measured from a real tote');
  await tote.getByRole('combobox').selectOption('custom');
  await expect(tote.locator('.facts')).toHaveCount(0);
});
