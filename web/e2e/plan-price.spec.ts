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
  priceNotes: ['Half off until the first build is done'],
  includes: [{ figure: String(build.steps.length), text: 'steps' }],
  caution: { title: 'Check first', items: ['Measure your wall.'] },
};

async function servePaidPlan(page: Page) {
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
  await page.route('**/api/v1/plans/paid-shelf', (route) => route.fulfill({ json: paidDetail }));
  await page.route('**/api/v1/plans/paid-shelf/configure', (route) => route.fulfill({ json: build }));
}

test('CR33_AC1 cards and the buy panel show the price charged now', async ({ page }, info) => {
  await servePaidPlan(page);
  for (const [route, name] of [['/', 'home'], ['/plans', 'plans']]) {
    await page.goto(route);
    const card = page.locator('app-plan-card').filter({ hasText: paid.name });
    await expect(card.getByText('$7.50', { exact: true })).toBeVisible();
    await card.screenshot({ path: `test-results/shots/${info.project.name}-cr33-${name}.png` });
  }

  await page.goto('/paid-shelf');
  await expect(page.locator('.buy .price')).toHaveText('$7.50');
  await expect(page.getByRole('button', { name: 'Buy the plan · $7.50' })).toBeVisible();
  await expect(page.locator('.price-notes li')).toHaveText(paidDetail.priceNotes);
  await expect(page.locator('.caution li')).toHaveText(paidDetail.caution!.items);
  await expect(page.locator('.includes .big')).toHaveText(String(build.steps.length));
  await page.locator('.buy').screenshot({ path: `test-results/shots/${info.project.name}-cr33-buy.png` });

  await page.goto('/tote-wall');
  const more = page.locator('[aria-labelledby="more-h"]');
  await expect(more).toContainText('$7.50');
  await more.screenshot({ path: `test-results/shots/${info.project.name}-cr33-more.png` });
});

test('CR33_AC1 the build guide and finished step show the price charged now', async ({ page }, info) => {
  test.slow();
  await servePaidPlan(page);

  await page.goto('/tote-wall/build');
  await expect(page.locator('.next li')).toContainText('$7.50');
  await page.locator('.next').screenshot({ path: `test-results/shots/${info.project.name}-cr33-build.png` });

  await page.goto('/tote-wall/build/steps');
  const next = page.locator('.nav .btn-orange');
  await expect(next).toBeVisible();
  for (let i = 1; i < build.steps.length; i++) await page.keyboard.press('ArrowRight');
  await expect(next).toContainText('Finish');
  await next.click();
  await expect(page.locator('.next li > span')).toContainText(`${paid.name}, $7.50.`); // one run of text, not two lines
  await page.locator('.next').screenshot({ path: `test-results/shots/${info.project.name}-cr33-steps.png` });
});
