// EP-Plan-Page/CR-14: a paid plan's page (the buy panel, the preview limits, the owned state) in a real browser at phone
// (375 x 812, touch) and desktop (1280 x 800). No paid plan is served yet, so these open the draft page /drafts/paid-plan,
// which draws the first live plan as if it cost a sample price. The fixtures answer as UAT (health.json).
// Screenshots: test-results/shots/<size>-paid-plan.png and <size>-paid-plan-owned.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

async function open(page: Page) {
  await page.goto('/drafts/paid-plan');
  await expect(page.locator('app-env-banner')).toBeVisible();
  await expect(page.locator('.buy')).toBeVisible();
}
const box = async (page: Page, selector: string) => (await page.locator(selector).first().boundingBox())!;

test('CR14_AC2 AC3 AC7 the paid preview: the buy panel, common sizes only, no Start building, in the Phone board order', async ({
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

  await expect(page.locator('.size-grid .size').first()).toBeVisible(); // the common sizes
  await expect(page.locator('.preview-note')).toHaveText('Buy the plan to size it to your space.');
  await expect(page.locator('app-plan-settings .stepper')).toHaveCount(0);
  await expect(page.getByRole('button', { name: /More options/ })).toHaveCount(0);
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

  for (const target of ['.buy-button', '.owned-toggle', '.corrections a', '.buy a']) {
    const heights = await page.locator(target).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().height));
    expect(heights.length, target).toBeGreaterThan(0);
    for (const h of heights) expect(h, target).toBeGreaterThanOrEqual(44);
  }
  await page.screenshot({ path: `test-results/shots/${info.project.name}-paid-plan.png`, fullPage: true }); // for the PR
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
  await page.screenshot({ path: `test-results/shots/${info.project.name}-paid-plan-owned.png`, fullPage: true });
});

test('CR14_AC4 before buying Watch it build plays two steps, then says to buy the plan', async ({ page }) => {
  await open(page);
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
  const watch = page.getByRole('button', { name: 'Watch it build' });
  await expect(watch).toBeVisible();

  await watch.click();
  await expect(page.locator('app-watch-build span')).toHaveText(/^Step 1 of 15: /);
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
