import type { Page } from '@playwright/test';
import type { PlanDetail, PlanSummary } from '../src/app/api/models';
import build from '../src/testing/fixtures/tote-wall-default.json';
import detail from '../src/testing/fixtures/tote-wall-plan.json';
import plans from '../src/testing/fixtures/plans.json';
import { expect, test } from './fixtures';

const paid = {
  ...plans[0], id: 'paid-shelf', name: 'Paid shelf', access: 'paid',
  released: false, priceCents: 1500, priceNowCents: 750, build: 'firstBuild',
} as const satisfies PlanSummary;
const paidDetail: PlanDetail = {
  ...(detail as unknown as PlanDetail),
  ...paid,
  priceNotes: ["New project discount: half off until we've built it ourselves or 5 customers have."],
  includes: [{ figure: String(build.steps.length), text: 'steps' }],
  caution: { title: 'Check first', items: ['Measure your wall.'] },
};

async function servePaidPlan(page: Page) {
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
  await page.route('**/api/v1/plans/paid-shelf', (route) => route.fulfill({ json: paidDetail }));
  await page.route('**/api/v1/plans/paid-shelf/configure', (route) => route.fulfill({ json: build }));
}

test('CR09_AC7 Home, Plans, More plans and Your next build share the paid card', async ({ page, isMobile }, info) => {
  test.slow();
  await servePaidPlan(page);
  const screens = [
    ['/plans', 'plans', 'main'],
    ['/', 'home', '#projects'],
    ['/tote-wall', 'more', '[aria-labelledby="more-h"]'],
    ['/tote-wall/build', 'build', '.next'],
  ];
  for (const [route, name, section] of screens) {
    await page.goto(route);
    const card = page.locator(`${section} app-plan-card`).filter({ hasText: paid.name });
    const link = card.getByRole('link', { name: paid.name });
    await expect(link).toHaveAttribute('href', '/paid-shelf');
    await expect(link).toHaveAccessibleDescription(/\$7\.50 was \$15\.00 New project Unlock · \$7\.50/);
    await expect(card.locator('.pill > span')).toHaveText('$7.50');
    await expect(card.locator('del')).toHaveCSS('text-decoration-line', 'line-through');
    await expect(card.locator('.status')).toHaveText('New project');
    await expect(card.locator('.look')).toHaveText('Unlock · $7.50 →');
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
    expect((await link.boundingBox())?.height).toBeGreaterThanOrEqual(44);
    await card.scrollIntoViewIfNeeded();
    await expect(card.locator('app-parts-viewer img')).toBeVisible();
    await card.screenshot({ path: info.outputPath(`cr09-${name}.png`) });
  }
});

test('CR33_AC1 CR12_AC2 CR12_AC5 the buy panel shows the price charged now and the whole note',async ({ page }, info) => {
  await servePaidPlan(page);
  await page.goto('/paid-shelf');
  await expect(page.locator('.buy .price')).toHaveText('$7.50');
  await expect(page.getByRole('button', { name: 'Buy the plan · $7.50' })).toBeVisible();
  await expect(page.locator('.price-notes li')).toHaveText(paidDetail.priceNotes);
  const panel = (await page.locator('.buy').boundingBox())!;
  const note = (await page.locator('.price-notes li').boundingBox())!;
  expect(note.x + note.width).toBeLessThanOrEqual(panel.x + panel.width);
  expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)).toBe(0);
  await expect(page.locator('.caution li')).toHaveText(paidDetail.caution!.items);
  await expect(page.locator('.includes .big')).toHaveText(String(build.steps.length));
  await page.locator('.buy').screenshot({ path: info.outputPath('cr09-buy.png') });
});

test('CR09_AC6 a purchase listed for this device changes the card to Unlocked', async ({ page }, info) => {
  await servePaidPlan(page);
  await page.addInitScript(() => localStorage.setItem('c1x-device', 'test-device'));
  let owned = false;
  await page.route('**/api/v1/me', (route) => {
    expect(route.request().headers()['x-device-key']).toBe('test-device');
    return route.fulfill({ json: { plans: owned ? [{ planId: paid.id, orderNumber: 'C1X-1' }] : [], builds: [] } });
  });
  await page.goto('/plans');
  const card = page.locator('app-plan-card').filter({ hasText: paid.name });
  await expect(card.locator('.look')).toHaveText('Unlock · $7.50 →');

  owned = true;
  await page.reload();
  await expect(card.locator('.look')).toHaveText('Unlocked →');
  await card.scrollIntoViewIfNeeded();
  await expect(card.locator('app-parts-viewer img')).toBeVisible();
  await card.screenshot({ path: info.outputPath('cr09-unlocked.png') });
  await card.getByRole('link', { name: paid.name }).click();
  await expect(page).toHaveURL('/paid-shelf');
});

test('CR09_AC3 the shopping estimate and the UAT terms price range show cents', async ({ page }, info) => {
  await page.goto('/tote-wall');
  const shopping = page.locator('app-shopping-list');
  await expect(shopping.locator('.amount')).toHaveText('About $142.34');
  await expect(page.locator('.bar-amount')).toHaveText('About $142.34');
  await shopping.screenshot({ path: info.outputPath('cr09-shopping.png') });

  await servePaidPlan(page); // the Paid plans section shows when a paid plan is listed (EP-Paid-Plans/ST-05)
  await page.goto('/legal');
  const paidTerms = page.locator('#paid');
  await expect(paidTerms).toContainText('Other plans cost $5.00 to $15.00');
  await paidTerms.screenshot({ path: info.outputPath('cr09-terms.png') });
});

test('CR33_AC1 the finished step shows the price charged now', async ({ page }, info) => {
  test.slow();
  await servePaidPlan(page);
  await page.goto('/tote-wall/build/steps');
  const next = page.locator('.nav .btn-orange');
  await expect(next).toBeVisible();
  for (let i = 1; i < build.steps.length; i++) await page.keyboard.press('ArrowRight');
  await expect(next).toContainText('Finish');
  await next.click();
  await expect(page.locator('.next li > span')).toContainText(`${paid.name}, $7.50.`); // one run of text, not two lines
  await page.locator('.next').screenshot({ path: info.outputPath('cr09-steps.png') });
});
