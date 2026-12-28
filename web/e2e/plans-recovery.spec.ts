import type { Page, TestInfo } from '@playwright/test';
import plans from '../src/testing/fixtures/plans.json';
import savedSize from '../src/testing/fixtures/tote-wall-3x4.json';
import { expect, test } from './fixtures';

const token = 'fixture-email-link';
const unlock = `/unlock/${token}`;
const email = 'builder@example.com';
const deviceKey = 'fixture-device-key';
const confirmUrl = '**/api/v1/unlock/confirm';
const snapshot = (page: Page, info: TestInfo, name: string) =>
  page.screenshot({ path: `test-results/shots/${info.project.name}-st08-${name}.png`, fullPage: true });

test('ST08_AC1 the emailed token leaves the address, and the link lands on the plan with nothing to type', async ({ page }) => {
  await page.route(confirmUrl, (route) => {
    expect(route.request().postDataJSON()).toEqual({ token });
    return route.fulfill({ json: { deviceKey, planId: plans[0].id } });
  });
  await page.goto('/legal');
  await page.goto(`${unlock}?from=email#link`);
  await expect(page).toHaveURL(new RegExp(`/${plans[0].id}(\\?|$)`));
  expect(await page.evaluate(() => localStorage.getItem('c1x-device'))).toBe(deviceKey);
  await page.goBack();
  await expect(page).toHaveURL(/\/legal$/);
});

test('ST08_AC3 a saved build’s link opens the build page at its size', async ({ page }) => {
  await page.route(confirmUrl, (route) => route.fulfill({
    json: { planId: plans[0].id, query: 'bays=3&rows=4', version: plans[0].version },
  }));
  await page.route('**/api/v1/me', (route) => route.fulfill({ json: { plans: [], builds: [] } }));
  await page.goto(unlock);
  await expect(page).toHaveURL(new RegExp(`/${plans[0].id}/build\\?bays=3&rows=4$`));
});

test('ST08_AC2 a link that opens nothing is the 404', async ({ page }) => {
  await page.route(confirmUrl, (route) => route.fulfill({ json: { matched: false } }));
  await page.goto(unlock);
  await expect(page).toHaveTitle('Page not found · Cut Once');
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
  const paid = { ...tote, id: 'power-wall', name: 'Power tool shelf', access: 'paid' };
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [tote, paid] }));
  await page.route('**/api/v1/plans/power-wall/configure', (route) => route.fulfill({ json: savedSize }));
  let me = {
    plans: [{ planId: paid.id, orderNumber: 'C1X-123' }],
    builds: [{ buildId: 'fixture-build', planId: tote.id, version: savedSize.plan.version, query: 'bays=3&rows=4',
      updated: '2020-01-01T00:00:00Z', progress: { have: [], done: [1, 2, 3], last: 8 } }],
  };
  await page.route('**/api/v1/me', (route) => route.fulfill({ json: me }));

  await page.goto('/plans');
  const mine = page.getByRole('region', { name: 'My plans' });
  const cards = mine.getByRole('listitem');
  await expect(cards).toHaveCount(2);
  await expect(cards.nth(0)).toContainText('Purchased, not started yet');
  await expect(cards.nth(0).getByRole('link')).toHaveAttribute('href', '/power-wall');
  await expect(cards.nth(1)).toContainText(`Free plan, 3 of ${savedSize.steps.length} steps done`);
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
