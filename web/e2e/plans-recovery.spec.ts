import type { Page, TestInfo } from '@playwright/test';
import plans from '../src/testing/fixtures/plans.json';
import savedSize from '../src/testing/fixtures/tote-wall-3x4.json';
import { expect, test } from './fixtures';

const token = 'fixture-email-link';
const unlock = `/unlock/${token}`;
const email = 'builder@example.com';
const deviceKey = 'fixture-device-key';
const checkUrl = '**/api/v1/unlock/check';
const confirmUrl = '**/api/v1/unlock/confirm';
const snapshot = (page: Page, info: TestInfo, name: string) =>
  page.screenshot({ path: `test-results/shots/${info.project.name}-st08-${name}.png`, fullPage: true });

async function confirm(page: Page) {
  await page.getByLabel('Your email').fill(email);
  await page.getByRole('button', { name: 'Unlock my plans' }).click();
}

test('ST08_AC1 the emailed token leaves the address and the browser history', async ({ page, isMobile }, info) => {
  await page.route(checkUrl, (route) => {
    expect(route.request().postDataJSON()).toEqual({ token });
    return route.fulfill({ json: { joined: false } });
  });
  await page.goto('/legal');
  await page.goto(`${unlock}?from=email#link`);
  await expect(page).toHaveURL(/\/unlock$/);
  const field = page.getByLabel('Your email');
  await expect(field).toBeVisible();
  const button = page.getByRole('button', { name: 'Unlock my plans' });
  expect((await button.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  if (isMobile) expect((await button.boundingBox())!.width).toEqual((await field.boundingBox())!.width);
  await snapshot(page, info, 'confirm');
  if (isMobile) {
    await page.setViewportSize({ width: 360, height: 812 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);
  }
  await page.goBack();
  await expect(page).toHaveURL(/\/legal$/);
  await page.goForward();
  await expect(page).toHaveURL(/\/unlock$/);
});

test('ST08_AC2 an already joined device goes straight to You’re in', async ({ page }) => {
  await page.addInitScript((key) => localStorage.setItem('c1x-device', key), deviceKey);
  await page.route(checkUrl, (route) => {
    expect(route.request().headers()['x-device-key']).toBe(deviceKey);
    return route.fulfill({ json: { joined: true } });
  });
  await page.goto(unlock);
  await expect(page.getByText("You're in. Your plans are open on this device.")).toBeVisible();
  await expect(page.getByLabel('Your email')).toHaveCount(0);
});

test('ST08_AC3 a match saves the device key and Go to my plans sends it to /me', async ({ page }, info) => {
  await page.route(checkUrl, (route) => route.fulfill({ json: { joined: false } }));
  await page.route(confirmUrl, (route) => {
    expect(route.request().postDataJSON()).toEqual({ token, email });
    return route.fulfill({ json: { deviceKey } });
  });
  await page.route('**/api/v1/me', (route) => {
    expect(route.request().headers()['x-device-key']).toBe(deviceKey);
    return route.fulfill({ json: { plans: [{ planId: plans[0].id, orderNumber: 'C1X-123' }], builds: [] } });
  });
  await page.goto(unlock);
  await confirm(page);
  await expect(page.getByText("You're in. Your plans are open on this device.")).toBeVisible();
  expect(await page.evaluate(() => localStorage.getItem('c1x-device'))).toBe(deviceKey);
  await snapshot(page, info, 'confirmed');
  await page.getByRole('link', { name: 'Go to my plans →' }).click();
  await expect(page).toHaveURL(/\/plans$/);
  await expect(page.getByRole('region', { name: 'My plans' }).getByText('Free plan')).toBeVisible();
});

test('ST08_AC4 five misses lock the device until one hour after the first miss, including after reload', async ({ page }, info) => {
  const minute = 60_000;
  await page.clock.install();
  await page.route(checkUrl, (route) => route.fulfill({ json: { joined: false } }));
  await page.route(confirmUrl, (route) => route.fulfill({ json: { matched: false } }));
  await page.goto(unlock);
  await confirm(page);
  await expect(page.getByRole('status')).toHaveText("That email doesn't open this link. Check the spelling, or try another address you use. 4 tries left on this device.");
  await snapshot(page, info, 'wrong-email');
  await page.clock.fastForward(10 * minute);
  for (const left of [3, 2, 1]) {
    await confirm(page);
    await expect(page.getByRole('status')).toContainText(`${left} ${left === 1 ? 'try' : 'tries'} left`);
  }
  await confirm(page);
  const locked = page.getByRole('status').filter({ hasText: 'Too many tries on this device' });
  await expect(locked.getByRole('link', { name: 'Get my plans back' })).toHaveAttribute('href', '/resend');
  await expect(page.getByLabel('Your email')).toHaveCount(0);
  await snapshot(page, info, 'locked');
  await page.reload();
  await expect(locked).toBeVisible();
  await page.goto(unlock);
  await page.clock.fastForward(49 * minute);
  await expect(locked).toBeVisible();
  await page.clock.fastForward(minute);
  await expect(page.getByLabel('Your email')).toBeVisible();
  await confirm(page);
  await expect(page.getByRole('status')).toContainText('4 tries left');
});

for (const body of ['', '{"sent":false}']) {
  test(`ST08_AC5 recovery sends one request and shows the same confirmation with ${body ? 'a response body' : 'an empty response'}`, async ({ page }, info) => {
    const requests: unknown[] = [];
    await page.route('**/api/v1/plans-back', (route) => {
      requests.push(route.request().postDataJSON());
      return route.fulfill({ status: 202, contentType: 'application/json', body });
    });
    await page.goto('/resend');
    await expect(page.getByRole('heading', { name: 'Get my plans back' })).toBeVisible();
    await expect(page.getByRole('link', { name: 'Support', exact: true }).first()).toHaveAttribute('href', '/support');
    if (!body) await snapshot(page, info, 'resend');
    await page.getByLabel('Your email').fill(email);
    await page.getByRole('button', { name: 'Send me my link' }).click();
    await expect(page.getByRole('status')).toHaveText('If that address has plans or a saved build here, a link is on the way. It can take a few minutes, and it sometimes lands in spam or promotions.');
    expect(requests).toEqual([{ email }]);
    if (!body) await snapshot(page, info, 'resend-done');
  });
}

test('ST08_AC6 My plans precedes the catalog, with the owned plan first and the saved build at its size', async ({ page }, info) => {
  const tote = plans[0];
  const paid = { ...tote, id: 'power-wall', name: 'Power tool and battery wall', access: 'paid' };
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [tote, paid] }));
  await page.route('**/api/v1/plans/power-wall/configure', (route) => route.fulfill({ json: savedSize }));
  let me = {
    plans: [{ planId: paid.id, orderNumber: 'C1X-123' }],
    builds: [{ buildId: 'fixture-build', planId: tote.id, version: savedSize.plan.version, query: 'bays=3&rows=4',
      updated: '2020-01-01T00:00:00Z', progress: { have: [], done: [], last: 8 } }],
  };
  await page.route('**/api/v1/me', (route) => route.fulfill({ json: me }));

  await page.goto('/plans');
  const mine = page.getByRole('region', { name: 'My plans' });
  const cards = mine.getByRole('listitem');
  await expect(cards).toHaveCount(2);
  await expect(cards.nth(0)).toContainText('Purchased');
  await expect(cards.nth(0).getByRole('link')).toHaveAttribute('href', '/power-wall');
  await expect(cards.nth(1)).toContainText(`You're on step 8 of ${savedSize.steps.length}`);
  const build = cards.nth(1).getByRole('link', { name: /Keep building/ });
  await expect(build).toHaveAttribute('href', '/tote-wall/build?bays=3&rows=4');
  await expect(page.locator('section.mine + ul.cards')).toBeAttached();
  await expect(page.locator('.cards .card').first().getByRole('img')).toBeVisible();
  await snapshot(page, info, 'my-plans');
  await build.click();
  await expect(page).toHaveURL(/\/tote-wall\/build\?bays=3&rows=4$/);
  await expect(page.getByRole('heading', { name: /^Build guide:/ })).toBeVisible();

  me = { plans: [], builds: [] };
  const response = page.waitForResponse('**/api/v1/me');
  await page.goto('/plans');
  await response;
  await expect(page.getByRole('region', { name: 'Previously purchased or saved plans?' }).getByRole('link', { name: 'Get my plans back' })).toHaveAttribute('href', '/resend');
  await expect(mine).toHaveCount(0);
  const footer = page.locator('footer.site-footer');
  await footer.screenshot({ path: `test-results/shots/${info.project.name}-st08-footer.png` });
  await footer.getByRole('link', { name: 'Get my plans back' }).click();
  await expect(page).toHaveURL(/\/resend$/);
});
