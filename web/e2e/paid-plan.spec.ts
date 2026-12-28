import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import detail from '../src/testing/fixtures/tote-wall-plan.json';
import plans from '../src/testing/fixtures/plans.json';
import defaults from '../src/testing/fixtures/tote-wall-default.json';
import wider from '../src/testing/fixtures/tote-wall-5x5.json';

const planId = 'power-wall';
const planPath = '/' + planId;
const planApi = '**/api/v1/plans/' + planId;
const deviceKey = 'fixture-device-key';
const paid = {
  ...plans[0], id: planId, name: 'Power Tool and Battery Wall Plans', access: 'paid',
  build: 'firstBuild', priceCents: 1500, priceNowCents: 750,
};
const paidDetail = {
  ...detail, ...paid,
  priceNotes: ["New project discount: half off until we've built it ourselves or 5 customers have."],
  includes: [{ figure: '15', text: 'build steps' }],
  caution: { title: 'Check first', items: ['Measure your wall.'] },
};

test.describe.configure({ timeout: 60_000 }); // the browser draws models with software WebGL

async function servePaidPlan(page: Page) {
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
  await page.route(planApi, (route) => route.fulfill({
    json: { ...paidDetail, owned: route.request().headers()['x-device-key'] === deviceKey },
  }));
  await page.route(planApi + '/configure', (route) => {
    const { inputs } = route.request().postDataJSON();
    const answer = inputs?.bays === '5' ? wider : defaults;
    const locked = route.request().headers()['x-device-key'] !== deviceKey;
    return route.fulfill({
      json: {
        ...answer, locked, plan: { ...answer.plan, id: planId, name: paid.name },
        ...(locked ? {
          steps: answer.steps.map((step) => ({ ...step, caption: null })),
          boardLayout: [], sheetLayout: [],
        } : {}),
      },
    });
  });
}

const startBuilding = (page: Page) => page.getByRole('link', { name: 'Start building →' }).first();
const buyButton = (page: Page) => page.getByRole('button', { name: 'Add to cart' });

async function modelReady(page: Page) {
  const model = page.locator('.model canvas');
  await model.scrollIntoViewIfNeeded();
  await expect(page.locator('.model canvas[data-ready]')).toBeVisible();
}

test('ST03_AC3 the stored key goes to every API request and stays out of page addresses', async ({ page }) => {
  await servePaidPlan(page);
  await page.addInitScript((key) => localStorage.setItem('c1x-device', key), deviceKey);
  const requests = new Map<string, string | undefined>();
  page.on('request', (request) => {
    const url = new URL(request.url());
    if (url.pathname.startsWith('/api/v1/')) requests.set(url.pathname, request.headers()['x-device-key']);
    expect(url.href).not.toContain(deviceKey);
  });
  await page.goto(planPath + '?bays=5');
  await expect(page.locator('.owned-line')).toHaveText('You own this plan.');
  expect(requests).toEqual(new Map([
    ['/api/v1/health', deviceKey], ['/api/v1/plans', deviceKey],
    ['/api/v1/plans/' + planId, deviceKey], ['/api/v1/plans/' + planId + '/configure', deviceKey],
  ]));
  await expect(startBuilding(page)).toHaveAttribute('href', planPath + '/build?bays=5');
});

test('ST03_AC4 a fresh device can resize the locked preview without a lock error', async ({ page, isMobile }, info) => {
  await servePaidPlan(page);
  await page.goto(planPath);
  await expect(page.locator('.preview-note')).toHaveText('Get the plan for the cut list and build steps at this size.');
  const step = page.getByRole('button', { name: 'Increase Bays' });
  if (isMobile) await step.tap();
  else await step.click();
  await expect(page.locator('.dimensions dt')).toHaveText(['Wide', 'Tall', 'Deep']);
  await expect(page.locator('.dimensions dd').first()).toHaveText(wider.extent.widthText);
  await expect(page.locator('.model .dimension').first()).toHaveText(wider.extent.widthText);
  await expect(page.locator('app-shopping-list')).toContainText(wider.shopping.groups[0].lines[0].item);
  await expect(page.locator('.model [role="alert"]')).toHaveCount(0);
  await expect(startBuilding(page)).toHaveCount(0);
  await expect(page).toHaveURL(/\/power-wall\?bays=5$/);
  await page.reload();
  await expect(page.locator('#value-bays')).toHaveValue('5');
  await expect(page.locator('.dimensions dd').first()).toHaveText(wider.extent.widthText);
  await modelReady(page);
  await page.screenshot({ path: info.outputPath('resized-preview.png'), fullPage: true });
});

test('ST03_AC5 the buy panel shows current and full prices and the plan facts', async ({ page, isMobile }, info) => {
  await servePaidPlan(page);
  await page.goto(planPath);
  await expect(buyButton(page)).toBeVisible();
  await expect(page.locator('.buy .price')).toHaveText('$7.50');
  await expect(page.locator('.buy del')).toHaveText('$15.00');
  await expect(page.locator('.buy del')).toHaveCSS('text-decoration-line', 'line-through');
  await expect(page.locator('.price-notes li')).toHaveText(paidDetail.priceNotes);
  await expect(page.locator('.caution li')).toHaveText(paidDetail.caution.items);
  await expect(page.locator('.includes li')).toContainText('build steps');
  const resend = page.locator('.buy').getByRole('link', { name: 'Get my plans back' });
  await expect(resend).toHaveAttribute('href', '/resend');
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
  for (const target of [buyButton(page), resend]) expect((await target.boundingBox())?.height).toBeGreaterThanOrEqual(44);
  const buy = (await page.locator('.buy').boundingBox())!;
  const model = (await page.locator('.model').boundingBox())!;
  if (isMobile) {
    expect(buy.y).toBeGreaterThan((await page.locator('app-plan-settings').boundingBox())!.y);
    expect(buy.y).toBeLessThan((await page.locator('.dimensions').boundingBox())!.y);
  } else {
    expect(buy.x).toBeGreaterThanOrEqual(model.x + model.width);
  }
  await modelReady(page);
  await page.screenshot({ path: info.outputPath('buy-preview.png'), fullPage: true });
});

test('ST03_AC6 production shows the live paid plan without the toggle', async ({ page }) => {
  await servePaidPlan(page);
  await page.route('**/api/v1/health', (route) => route.fulfill({
    json: { status: 'ok', environment: 'Production', version: '0.6.0', commit: 'abc1234', builtAt: '2026-12-15T00:00:00Z' },
  }));
  await page.goto(planPath);
  await expect(buyButton(page)).toBeEnabled();
  await expect(page.getByRole('button', { name: 'Sample owned' })).toHaveCount(0);
});
