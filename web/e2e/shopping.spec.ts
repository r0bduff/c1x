// EP-Plan-Page/CR-12: the shopping list and the estimate bar, in a real browser at phone (375 x 812, touch) and
// desktop (1280 x 800). The sums and the storage are tested in plan.spec.ts; here: layout, targets, the bar's places.
import type { Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { expect, test } from './fixtures';

test.describe.configure({ timeout: 60_000 }); // software WebGL (parts-viewer.spec.ts)

async function open(page: Page) {
  await page.goto('/tote-wall');
  await expect(page.locator('app-shopping-list')).toBeAttached();
  await page.evaluate(() => scrollTo(0, 0));
}

const height = async (page: Page, selector: string) =>
  (await page.locator(selector).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().height))).map(Math.round);

test('CR12_AC1 the list is in the page without sideways scroll, with 44 px targets, and is photographed', async ({ page, isMobile }, info) => {
  await open(page);
  const list = page.locator('app-shopping-list');
  await list.scrollIntoViewIfNeeded();

  await expect(list.getByRole('heading', { level: 2 })).toHaveText('Shopping list');
  await expect(list.locator('table')).toHaveCount(2);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
  for (const selector of ['.segmented button', 'td.price input', 'td.link a']) {
    for (const h of await height(page, `app-shopping-list ${selector}`)) expect(h, selector).toBeGreaterThanOrEqual(44);
  }
  await expect(list.locator('td.price input').first()).toHaveAttribute('inputmode', 'decimal');
  // Phone: each line is stacked (the item above its price row); desktop: one row with the item beside the quantity.
  const row = list.locator('tbody tr').first();
  const item = (await row.locator('td.item').boundingBox())!;
  const price = (await row.locator('td.price').boundingBox())!;
  if (isMobile) expect(price.y).toBeGreaterThan(item.y + item.height - 1);
  else expect(Math.abs(price.y + price.height / 2 - (item.y + item.height / 2))).toBeLessThan(item.height);

  await list.screenshot({ path: `test-results/shots/${info.project.name}-plan-shopping.png` });
});

test('CR37_AC6 a line with no price shows its feet and link, no price box, and leaves the estimate alone', async ({ page }, info) => {
  const build = JSON.parse(readFileSync(join(__dirname, '../src/testing/fixtures/tote-wall-default.json'), 'utf8'));
  const materials = build.shopping.groups[0].lines;
  materials.push({ ...materials.at(-1), id: 'foam-weatherstrip', item: 'Foam weatherstrip', use: 'Lid seal', quantity: 18, unit: 'ft', priceEach: null });
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({ json: build }));
  await open(page);

  const row = page.locator('app-shopping-list tbody tr', { hasText: 'Foam weatherstrip' });
  await row.scrollIntoViewIfNeeded();
  await expect(row.locator('td.qty')).toHaveText('18 ft');
  await expect(row.locator('input')).toHaveCount(0);
  await expect(row.locator('td.total')).toHaveText('');
  await expect(row.locator('td.link a')).toBeVisible();
  await expect(page.locator('app-shopping-list .amount')).toHaveText('About $142.34');
  await page.locator('app-shopping-list').screenshot({ path: `test-results/shots/${info.project.name}-plan-shopping-no-price.png` });
});

test('CR12_AC2 the store switch changes the links', async ({ page }) => {
  await open(page);
  const first = page.locator('app-shopping-list td.link a').first();
  await expect(first).toHaveAttribute('href', 'https://hd.test/item');
  await page.getByRole('button', { name: "Lowe's" }).click();
  await expect(first).toHaveAttribute('href', 'https://lowes.test/item');
  await page.reload();
  await expect(page.getByRole('button', { name: "Lowe's" })).toHaveAttribute('aria-pressed', 'true');
});

test('CR12_AC3 a changed price moves the line total and the estimate', async ({ page }) => {
  await open(page);
  const box = page.locator('app-shopping-list td.price input').first();
  await box.fill('0');
  await box.press('Tab');
  await expect(page.locator('app-shopping-list td.total').first()).toHaveText(/\$0\.00/);
  await expect(page.locator('app-shopping-list .amount')).toHaveText('About $41.54');
});

test('CR12_AC7 phone: the bar shows once the model is scrolled off and hides while a size input has focus', async ({ page, isMobile }, info) => {
  test.skip(!isMobile, 'phone only');
  await open(page);
  const bar = page.locator('.estimate-bar');
  await expect(bar).toBeHidden(); // the model is on screen

  await page.locator('app-shopping-list').scrollIntoViewIfNeeded();
  await expect(bar).toBeVisible();
  const at = (await bar.boundingBox())!;
  expect(Math.round(at.y + at.height)).toBe(812); // fixed to the bottom
  await expect(bar).toContainText('Your estimate');
  await expect(bar).toContainText('About $142.34');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-estimate-bar.png` });

  const input = page.locator('app-plan-settings input').first();
  await input.scrollIntoViewIfNeeded();
  await input.focus();
  await expect(bar).toBeHidden();
  await input.blur();
  await page.locator('app-shopping-list').scrollIntoViewIfNeeded(); // the model is off the top again
  await expect(bar).toBeVisible();
});

test('CR12_AC7 desktop: the bar sits at the end of the right column', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop only');
  await open(page);
  const bar = page.locator('.estimate-bar');
  await expect(bar).toBeVisible();
  const column = (await page.locator('app-plan-settings').boundingBox())!;
  const at = (await bar.boundingBox())!;
  expect(at.y).toBeGreaterThan(column.y + column.height - 1);
  expect(Math.abs(at.x - column.x)).toBeLessThan(2);
});
