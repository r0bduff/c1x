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
const sessionId = 'cs_test_return';
const orderNumber = 'C1X-12345';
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
    expect(inputs?.session_id).toBeUndefined();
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
const buyButton = (page: Page) => page.getByRole('button', { name: 'Buy the plan · $7.50' });

async function modelReady(page: Page) {
  const model = page.locator('.model canvas');
  await model.scrollIntoViewIfNeeded();
  await expect(page.locator('.model canvas[data-ready]')).toBeVisible();
}

test('ST03_AC1 checkout receives the displayed size and opens the returned address', async ({ page }) => {
  await servePaidPlan(page);
  const stripe = 'https://checkout.stripe.com/c/pay/cs_test_fixture';
  await page.route(stripe, (route) => route.fulfill({ body: 'Hosted checkout fixture' }));
  await page.route(planApi + '/checkout', async (route) => {
    expect(route.request().postDataJSON()).toEqual({ query: 'bays=5' });
    await expect(buyButton(page)).toBeDisabled();
    await expect(page.locator('.buy-message')).toHaveText('Opening checkout…');
    await route.fulfill({ json: { url: stripe } });
  });
  await page.goto(planPath + '?bays=5');
  await buyButton(page).click();
  await expect(page).toHaveURL(stripe);
});

test('ST03_AC2 claim waits, saves the key, opens the same size and starts the owned build', async ({ page }, info) => {
  await servePaidPlan(page);
  let attempts = 0;
  await page.route('**/api/v1/purchases/claim', (route) => {
    expect(route.request().postDataJSON()).toEqual({ sessionId });
    attempts++;
    if (attempts === 1) return route.fulfill({ status: 202 });
    return route.fulfill({ json: { planId, orderNumber, deviceKey } });
  });
  await page.route('**/api/v1/me', (route) => {
    expect(route.request().headers()['x-device-key']).toBe(deviceKey);
    return route.fulfill({ json: { plans: [{ planId: 'another-plan', orderNumber: 'C1X-2' }, { planId, orderNumber }], builds: [] } });
  });

  await page.goto(planPath + '?bays=5&session_id=' + sessionId);
  await expect(page.locator('.buy-message')).toHaveText('Confirming your payment…');
  await expect(page).toHaveURL(/\/power-wall\?bays=5$/);
  await expect(page.locator('.claim-note')).toHaveText("You own this plan. We've emailed your link too. Order " + orderNumber);
  expect(attempts).toBe(2);
  expect(await page.evaluate(() => localStorage.getItem('c1x-device'))).toBe(deviceKey);
  await expect(buyButton(page)).toHaveCount(0);
  await expect(page.locator('.preview-note')).toHaveCount(0);
  await expect(startBuilding(page)).toHaveAttribute('href', planPath + '/build?bays=5');
  await expect(page.locator('app-shopping-list')).toBeVisible();

  await modelReady(page);
  await page.screenshot({ path: info.outputPath('owned.png'), fullPage: true });
  await page.reload();
  await expect(page.locator('.owned-line')).toHaveText('You own this plan.');
  await expect(startBuilding(page)).toHaveAttribute('href', planPath + '/build?bays=5');
  await startBuilding(page).click();
  // The software 3D drawing can hold the main thread past 5 s before the saved-build lookup is painted.
  await expect(page.getByText('Order ' + orderNumber, { exact: true })).toBeVisible({ timeout: 20_000 });
  await expect(page.getByRole('heading', { name: 'Cut list', exact: true })).toBeVisible();
  await modelReady(page);
  await page.screenshot({ path: info.outputPath('build.png'), fullPage: true });
});

test('ST03_AC2 Share excludes the return session while the first claim is pending', async ({ page, isMobile }, info) => {
  await servePaidPlan(page);
  let release!: () => void;
  const pending = new Promise<void>((resolve) => { release = resolve; });
  await page.route('**/api/v1/purchases/claim', async (route) => {
    await pending;
    await route.fulfill({ json: { planId, orderNumber, deviceKey } });
  });
  const returnPath = planPath + '?bays=5&session_id=' + sessionId;
  await page.goto(returnPath);
  const address = page.locator(isMobile ? 'dialog .address' : '#share-build .address');
  const designAddress = new URL(planPath + '?bays=5', page.url()).href;
  try {
    await expect(page.locator('#share-build .address')).toBeAttached();
    await page.getByRole('button', { name: 'Share link' }).click();
    await expect(page).toHaveURL(returnPath);
    await expect(address).toHaveText(designAddress);
    await page.screenshot({ path: info.outputPath('share-while-claiming.png') });
  } finally {
    release();
  }
  await expect(page).toHaveURL(designAddress);
  await expect(page.locator('.claim-note')).toContainText(orderNumber);
});

test('ST03_AC2 claim polling ends after 30 seconds', async ({ page }) => {
  await page.clock.install();
  await servePaidPlan(page);
  await page.route('**/api/v1/purchases/claim', (route) => route.fulfill({ status: 202 }));
  await page.goto(planPath + '?bays=5&session_id=' + sessionId);
  await expect(page.locator('.buy-message')).toHaveText('Confirming your payment…');
  await page.clock.fastForward(30_000);
  await expect(page.locator('.buy-message')).toHaveText("Your payment is still confirming. Your link is on its way by email.");
  await expect(page).toHaveURL(/\/power-wall\?bays=5$/);
});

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

test('ST03_AC3 the claimed key also works when the browser blocks writing it', async ({ page }) => {
  await servePaidPlan(page);
  await page.addInitScript(() => {
    const setItem = Storage.prototype.setItem;
    Storage.prototype.setItem = function (key, value) {
      if (key === 'c1x-device') throw new DOMException('Storage is blocked', 'SecurityError');
      setItem.call(this, key, value);
    };
  });
  await page.route('**/api/v1/purchases/claim', (route) =>
    route.fulfill({ json: { planId, orderNumber, deviceKey } }),
  );
  await page.goto(planPath + '?session_id=' + sessionId);
  await expect(page.locator('.claim-note')).toContainText(orderNumber);
  await expect(startBuilding(page)).toBeVisible();
  expect(await page.evaluate(() => localStorage.getItem('c1x-device'))).toBeNull();
});

test('ST03_AC4 a fresh device can resize the locked preview without a lock error', async ({ page, isMobile }, info) => {
  await servePaidPlan(page);
  await page.goto(planPath);
  await expect(page.locator('.preview-note')).toHaveText('Buy the plan for the cut list and build steps at this size.');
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
  await expect(page.locator('.buy [aria-label="Sample data"], .caution [aria-label="Sample data"], .includes [aria-label="Sample data"]')).toHaveCount(0);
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

test('ST03_AC6 production shows the live paid plan without the draft route or toggle', async ({ page }, info) => {
  await servePaidPlan(page);
  await page.route('**/api/v1/health', (route) => route.fulfill({
    json: { status: 'ok', environment: 'Production', version: '0.6.0', commit: 'abc1234', builtAt: '2026-12-15T00:00:00Z' },
  }));
  await page.goto(planPath);
  await expect(buyButton(page)).toBeEnabled();
  await expect(page.getByRole('button', { name: 'Sample owned' })).toHaveCount(0);
  await page.goto('/drafts/paid-plan');
  await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
  await expect(page.locator('.buy')).toHaveCount(0);
  await page.screenshot({ path: info.outputPath('removed-draft.png') });
});
