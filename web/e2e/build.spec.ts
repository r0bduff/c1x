// EP-Builds-and-Guide/ST-01: the build page in a real browser at phone (375 x 812, touch) and desktop (1280 x 800).
// The fixtures answer as UAT (health.json), so the draft sections show here. Screenshots: test-results/shots/<size>-build.png.
import type { Page } from '@playwright/test';
import powerWall from '../../docs/requirements/EP-Power-Wall/golden-cases.json';
import recorded from '../src/testing/fixtures/tote-wall-default.json';
import { expect, test } from './fixtures';

async function open(page: Page, path = '/tote-wall/build') {
  await page.goto(path);
  await expect(page.locator('app-env-banner')).toBeVisible();
  await expect(page.locator('.cut tbody tr').first()).toBeVisible();
}
const box = async (page: Page, selector: string) => (await page.locator(selector).first().boundingBox())!;

test('ST01_AC8 the sections follow the board order, nothing is wider than the screen and targets are 44 px', async ({ page, isMobile }, info) => {
  await open(page);
  const width = isMobile ? 375 : 1280;
  // Top to bottom: the top row, the title, the model, Before you start, the cut list, the cutting diagram.
  const order = ['.top', 'h1', '.model', '.before', '.cut', '.diagram'];
  const ys = (await Promise.all(order.map((s) => box(page, s)))).map((b) => b.y);
  expect(ys).toEqual([...ys].sort((a, b) => a - b));
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);

  await expect(page.getByRole('heading', { name: 'Before you start' })).toBeVisible();
  await expect(page.getByText('Do you have everything?')).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Cut list' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Cutting diagram' })).toBeVisible();
  await expect(page.locator('.draft:has(#diagram)')).toHaveCount(0);

  for (const target of ['.build .top a', '.build .top button', '.buy label', '.shop-note a']) {
    const heights = await page.locator(target).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().height));
    expect(heights.length, target).toBeGreaterThan(0);
    for (const h of heights) expect(h, target).toBeGreaterThanOrEqual(44);
  }
  await page.screenshot({ path: `test-results/shots/${info.project.name}-build.png`, fullPage: true }); // for the PR
});

test('ST01_AC8 phone: each part is a stacked row, no table scrolling', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await open(page);
  const wrap = page.locator('.table-wrap');
  expect(await wrap.evaluate((e) => e.scrollWidth <= e.clientWidth)).toBe(true);
  const first = await box(page, '.cut tbody tr:nth-child(1)');
  const second = await box(page, '.cut tbody tr:nth-child(2)');
  expect(second.y).toBeGreaterThanOrEqual(first.y + first.height - 1);
  expect(first.height).toBeGreaterThan(100);
});

test('ST01_AC2 the build page carries the plan page\'s size, and Edit plan goes back to it', async ({ page }) => {
  await open(page, '/tote-wall/build?bays=3');
  await page.getByRole('link', { name: '← Edit plan' }).click();
  await expect(page).toHaveURL(/\/tote-wall\?(.*&)?bays=3/);
});

test('ST01_AC5 ticks survive a reload', async ({ page }) => {
  await open(page);
  const boxes = page.locator('.buy input');
  for (let i = 0; i < 3; i++) await boxes.nth(i).check();
  const total = await boxes.count();
  await expect(page.locator('.count')).toHaveText(`3 of ${total} ready`);
  await page.reload();
  await expect(page.locator('.cut tbody tr').first()).toBeVisible();
  await expect(page.locator('.buy input:checked')).toHaveCount(3);
  await expect(page.locator('.count')).toHaveText(`3 of ${total} ready`);
});

test('ST01_AC6 an unknown plan id shows the 404 page', async ({ page }) => {
  await page.goto('/not-a-plan/build');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Measured twice. Still not here.');
});

test('DF007_AC2 the cutting diagram print tip shows where the diagram does; ST11_AC5 production draws it', async ({ page }) => {
  await open(page);
  await expect(page.locator('.print-tip')).toHaveCount(1);
  await page.route('**/api/v1/health', (route) => route.fulfill({ json: { status: 'ok', version: '0.5.0', commit: 'abc1234', builtAt: '2026-12-16T00:00:00Z', environment: 'Production' } }));
  await page.goto('/tote-wall/build');
  await expect(page.getByRole('button', { name: 'Print this page' })).toBeVisible();
  await expect(page.locator('#diagram svg').first()).toBeVisible();
  await expect(page.locator('.print-tip')).toContainText('The diagram is not full size.');
  await expect(page.locator('.print-tip')).toHaveCount(1);
});

test('ST11_AC1 ST11_AC6 the diagram draws boards and ripped rails, scrolling in itself on a phone', async ({ page, isMobile }, info) => {
  await open(page);
  const diagram = page.locator('#diagram');
  await expect(diagram.locator('text', { hasText: 'A · 81 1/2"' }).first()).toBeAttached();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
  await diagram.screenshot({ path: `test-results/shots/${info.project.name}-build-diagram.png` });
});

test('CR14_AC1 a sheet cut across first draws its strips upright, inside the screen', async ({ page, isMobile }, info) => {
  const { sheets } = powerWall.cases.find((c) => c.id === 'PW-GC-01')!.expected as unknown as {
    sheets: { stock: string; cutFirst: string; layout: unknown[] };
  };
  const sheetLayout = [
    { stock: sheets.stock, cutFirst: sheets.cutFirst, width: 48, length: 96, sheetCount: 1, sheets: sheets.layout.map((strips) => ({ strips })) },
  ];
  // The recorded tote wall build with the power wall's golden sheet and no boards: no recorded answer has sheets.
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({ json: { ...recorded, boardLayout: [], sheetLayout } }));
  await open(page);
  const diagram = page.locator('#diagram');
  await expect(diagram.locator('text[transform]', { hasText: 'C · 27"' })).toBeAttached();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
  await diagram.screenshot({ path: `test-results/shots/${info.project.name}-build-diagram-across.png` });
});

test('CR15_AC1 CR15_AC2 the cut note wraps under its part name, inside the screen, and prints', async ({ page, isMobile }, info) => {
  await open(page);
  const notes = page.locator('.cut .cut-note');
  await expect(notes).toHaveCount(1); // TW-GC-01: the braces
  await expect(notes).toHaveText(/^Miter both ends at /);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
  await page.locator('#cut').screenshot({ path: `test-results/shots/${info.project.name}-build-cut-list.png` });
  await page.emulateMedia({ media: 'print' });
  await expect(notes).toBeVisible();
});

test('CR27_AC1 Before you start shows the plan tools and People fact without Sample tags', async ({ page }) => {
  await open(page, '/tote-wall/build?mounting=wall');
  const people = page.locator('.before .fact').filter({ has: page.locator('dt', { hasText: /^people$/i }) });
  await expect(people).toContainText('before you screw the rack to the wall.');
  await expect(people.locator('[role="note"]')).toHaveCount(0);
  const tools = page.locator('.before .tools');
  await expect(tools).toContainText('Saw for crosscuts');
  await expect(tools).toContainText('A circular saw and a speed square will do the same job.');
  await expect(page.locator('.before .draft:has(.tools) [role="note"]')).toHaveCount(0);
});
