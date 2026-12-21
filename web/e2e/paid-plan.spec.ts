// EP-Plan-Page/CR-14: a paid plan's page (the buy panel, the preview limits, the owned state) in a real browser at phone
// (375 x 812, touch) and desktop (1280 x 800). No paid plan is served yet, so these open the draft page /drafts/paid-plan,
// which draws the first live plan as if it cost a sample price. The fixtures answer as UAT (health.json).
// Screenshots: ../.uat/screenshots/366/<size>-paid-plan.png and <size>-paid-plan-owned.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import wider from '../src/testing/fixtures/tote-wall-5x5.json';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

async function open(page: Page) {
  await page.goto('/drafts/paid-plan');
  await expect(page.locator('app-env-banner')).toBeVisible();
  await expect(page.locator('.buy')).toBeVisible();
}
async function modelReady(page: Page) {
  await page.locator('.model canvas').scrollIntoViewIfNeeded();
  await expect(page.locator('.model canvas[data-ready]')).toBeVisible();
}

const box = async (page: Page, selector: string) => (await page.locator(selector).first().boundingBox())!;

test('CR15_AC1 CR14_AC2 AC7 the paid preview has the full size panel and buy panel in the Phone board order', async ({
  page,
  isMobile,
}, info) => {
  await open(page);
  const width = isMobile ? 375 : 1280;

  await expect(page.locator('.buy h2')).toHaveText('The plan');
  await expect(page.locator('.buy .price')).toHaveText('$10.00');
  await expect(page.getByRole('button', { name: 'Buy the plan · $10.00' })).toBeVisible();
  await expect(page.locator('.buy')).toContainText('Stripe sells the plan for C1X');
  await expect(page.getByRole('link', { name: 'Resend my link' })).toHaveAttribute('href', '/resend');
  await expect(page.locator('main').getByRole('link', { name: 'Corrections' })).toHaveAttribute('href', /\/corrections#/);
  await expect(page.getByRole('heading', { name: "What's in the plan" })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Check first' })).toBeVisible();

  const settings = page.locator('app-plan-settings');
  await expect(settings.locator('.size-grid .size').first()).toBeVisible();
  await expect(settings.getByRole('button', { name: 'Increase Bays' })).toBeVisible();
  await expect(settings.locator('.preview-note')).toHaveText('Buy the plan for the cut list and build steps at this size.');
  const more = settings.getByRole('button', { name: /More options/ }).first();
  await expect(more).toBeVisible();
  await more.click();
  await expect(more).toHaveAttribute('aria-expanded', 'true');
  const controls = await settings.getByRole('button').allTextContents();
  await expect(page.getByRole('link', { name: /Start building/ })).toHaveCount(0);
  expect(await page.locator('body').innerText()).not.toMatch(/coming soon/i);
  await expect(page.getByRole('heading', { name: /cut list|ready to build/i })).toHaveCount(0); // the cut list lives on the build page
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);

  if (isMobile) {
    // The Phone board: the model, the size panel, its corrections line, the buy panel, Check first, What's in the plan, then Dimensions.
    const order = ['.model', 'app-plan-settings', '.corrections', '.buy', '.caution', '.includes', '.dimensions'];
    const ys = (await Promise.all(order.map((s) => box(page, s)))).map((b) => b.y);
    expect(ys).toEqual([...ys].sort((a, b) => a - b));
  } else {
    // Desktop: the buy panel sits beside the model, in the right column under the size panel.
    const model = await box(page, '.model');
    const buy = await box(page, '.buy');
    expect(buy.x).toBeGreaterThanOrEqual(model.x + model.width);
    expect(buy.y).toBeGreaterThan((await box(page, 'app-plan-settings')).y);
  }

  for (const target of ['.buy-button', '.owned-toggle', '.corrections a', '.buy a', '.more', '.stepper .step']) {
    const heights = await page.locator(target).evaluateAll((els) => els.filter((e) => e.getClientRects().length > 0).map((e) => e.getBoundingClientRect().height));
    expect(heights.length, target).toBeGreaterThan(0);
    for (const h of heights) expect(h, target).toBeGreaterThanOrEqual(44);
  }
  await modelReady(page);
  await page.screenshot({ path: `../.uat/screenshots/366/${info.project.name}-paid-plan.png`, fullPage: true });
  await page.getByRole('button', { name: 'Sample owned' }).click();
  expect(await settings.getByRole('button').allTextContents()).toEqual(controls);
});

test('CR14_AC5 the buy button sends nothing and says Coming in a later release', async ({ page }) => {
  await open(page);
  const sent: string[] = [];
  page.on('request', (r) => r.method() !== 'GET' && sent.push(`${r.method()} ${r.url()}`));

  await page.getByRole('button', { name: /^Buy the plan/ }).click();

  await expect(page.locator('.buy-message')).toHaveText('Coming in a later release');
  expect(sent).toEqual([]);
});

test('CR14_AC6 Sample owned shows the owned line and Start building, hides the buy panel and opens the size panel', async ({ page }, info) => {
  await open(page);

  await page.getByRole('button', { name: 'Sample owned' }).click();

  await expect(page.locator('.buy')).toHaveText('You own this plan.');
  await expect(page.locator('.buy-button')).toHaveCount(0);
  await expect(page.locator('app-plan-settings .stepper').first()).toBeVisible();
  await expect(page.locator('.preview-note')).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Start building →' }).first()).toBeAttached();
  await expect(page.locator('.includes')).toHaveCount(0);
  await modelReady(page);
  await page.screenshot({ path: `../.uat/screenshots/366/${info.project.name}-paid-plan-owned.png`, fullPage: true });
});

test('CR15_AC2 a paid preview resizes its model, dimensions, shopping list and URL', async ({ page, isMobile }, info) => {
  await open(page);
  await modelReady(page);
  const step = page.getByRole('button', { name: 'Increase Bays' });
  if (isMobile) await step.tap();
  else await step.click();

  await modelReady(page);
  await expect(page.locator('.model .dimension').first()).toHaveText(wider.extent.widthText);
  await expect(page.locator('.summary')).toContainText(wider.extent.widthText);
  await expect(page.locator('.dimensions dd').first()).toHaveText(wider.extent.widthText);
  await expect(page.locator('app-shopping-list')).toContainText(wider.shopping.groups[0].lines[0].item);
  await expect(page).toHaveURL(/\?bays=5$/);
  await page.reload();
  await expect(page.locator('#value-bays')).toHaveValue('5');
  await expect(page.locator('.dimensions dd').first()).toHaveText(wider.extent.widthText);
  await modelReady(page);
  await page.screenshot({ path: `../.uat/screenshots/366/${info.project.name}-paid-plan-resized.png`, fullPage: true });
});

test('CR15_AC3 CR14_AC4 the resized preview shows only overall dimensions and plays only two steps', async ({ page }) => {
  await page.goto('/drafts/paid-plan?bays=5');
  await expect(page.locator('.dimensions dt')).toHaveText(['Wide', 'Tall', 'Deep']);
  await expect(page.locator('.dimensions svg .size text').first()).toBeAttached();
  await expect(page.locator('.dimensions svg g:not(.size) text')).toHaveCount(0);
  await expect(page.locator('.model .popup .type-dimension')).toHaveCount(0);
  await expect(page.locator('.steps a')).toHaveCount(0);
  await expect(page.getByRole('link', { name: /Start building/ })).toHaveCount(0);
  await expect(page.getByRole('heading', { name: /cut list|ready to build/i })).toHaveCount(0);
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
  const watch = page.getByRole('button', { name: 'Watch it build' });
  await expect(watch).toBeVisible();

  await watch.click();
  await expect(page.locator('app-watch-build span')).toHaveText(/^Step 1 of 15: /);
  await expect(page.locator('app-watch-build span')).toHaveText(/^Step 2 of 15: /, { timeout: 20_000 });
  await expect(page.locator('app-watch-build span')).toHaveText('Buy the plan to see every step.', { timeout: 20_000 });
  await expect(page.getByRole('button', { name: 'Watch it build' })).toBeVisible();
});

test('CR14_AC6 production: the draft page is the 404 page', async ({ page }) => {
  await page.route('**/api/v1/health', (route) =>
    route.fulfill({ json: { status: 'ok', environment: 'Production', version: '0.5.0', commit: 'abc1234', builtAt: '2026-12-15T00:00:00Z' } }),
  );
  await page.goto('/drafts/paid-plan');

  await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
  await expect(page.locator('.buy, .owned-toggle')).toHaveCount(0);
});

test('CR15_AC4 the free tote wall keeps its sizing and build controls', async ({ page }, info) => {
  await page.goto('/tote-wall');
  await expect(page.getByRole('button', { name: 'Increase Bays' })).toBeVisible();
  await expect(page.getByRole('button', { name: /More options/ }).first()).toBeVisible();
  await expect(page.locator('.preview-note, .buy, .owned-toggle')).toHaveCount(0);
  await expect(page.getByRole('link', { name: /Start building/ }).first()).toBeVisible();
  await expect(page.locator('.dimensions svg .mark text').first()).toBeAttached();
  await modelReady(page);
  await page.screenshot({ path: `../.uat/screenshots/366/${info.project.name}-free-plan.png`, fullPage: true });
});
