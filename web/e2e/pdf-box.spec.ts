// EP-Builds-and-Guide/ST-13: the plan page's PDF box, at phone (375 x 812, touch) and desktop (1280 x 800).
// Screenshots: test-results/shots/<size>-pdf-box-*.png.
import type { Page, TestInfo } from '@playwright/test';
import { expect, test } from './fixtures';
import detail from '../src/testing/fixtures/tote-wall-plan.json';
import plans from '../src/testing/fixtures/plans.json';
import defaults from '../src/testing/fixtures/tote-wall-default.json';

const email = 'builder@example.com';
const key = 'fixture-device-key';
const size = { version: defaults.plan.version, inputs: defaults.inputs };
const downloading = 'Your PDF is downloading: this size, the shopping list, the cut list and the build steps.';

const box = (page: Page) => page.locator('.pdf');
const field = (page: Page) => box(page).locator('input');
const message = (page: Page) => box(page).getByRole('status');
const download = (page: Page) => box(page).getByRole('button', { name: 'Download the PDF' });
const shot = async (page: Page, info: TestInfo, name: string) => {
  await box(page).scrollIntoViewIfNeeded();
  await box(page).screenshot({ path: `test-results/shots/${info.project.name}-pdf-box-${name}.png` });
};

/** Answers the two PDF calls: `statuses` for each download in turn, and a new device key for each email. */
async function servePdf(page: Page, planId: string, statuses: number[], emailStatus = 202) {
  const calls: { path: string; body: unknown; key: string | undefined }[] = [];
  await page.route(`**/api/v1/plans/${planId}/pdf`, (route) => {
    calls.push({ path: 'pdf', body: route.request().postDataJSON(), key: route.request().headers()['x-device-key'] });
    const status = statuses.shift() ?? 200;
    return route.fulfill(status === 200
      ? { body: '%PDF-1.4', contentType: 'application/pdf' }
      : { status, json: { status, code: status === 403 ? 'PDF_NEEDS_EMAIL' : undefined } });
  });
  await page.route(`**/api/v1/plans/${planId}/pdf/email`, (route) => {
    calls.push({ path: 'email', body: route.request().postDataJSON(), key: route.request().headers()['x-device-key'] });
    return route.fulfill({ status: emailStatus, json: emailStatus === 202 ? { deviceKey: key } : { status: emailStatus } });
  });
  return calls;
}

async function open(page: Page, path = '/tote-wall') {
  await page.goto(path);
  await expect(box(page)).toBeVisible();
}

test('ST13_AC1 production and the tote wall: the box shows with no Sample tag, and 44 px targets', async ({ page, isMobile }, info) => {
  await page.route('**/api/v1/health', (route) => route.fulfill({ json: { status: 'ok', environment: 'Production', version: '0.7.0' } }));
  await open(page);
  await expect(page.locator('app-plan-tail .sample-tag')).toHaveCount(0);
  for (const target of await box(page).locator('button, input').all()) {
    expect((await target.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  }
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
  await shot(page, info, 'free');
});

test.describe('the free plan with no saved build', () => {
  test.use({ expectedError: 'status of 403' });

  test('ST13_AC2 an empty email field: the email is not sent and the box asks for one', async ({ page }, info) => {
    const calls = await servePdf(page, 'tote-wall', [403]);
    await open(page);
    await download(page).click();
    await expect(message(page)).toHaveText('Enter your email to get the PDF.');
    await expect(field(page)).toBeFocused();
    expect(calls.map((c) => c.path)).toEqual(['pdf']);
    await shot(page, info, 'needs-email');
  });

  test('ST13_AC3 an email typed: it is sent once, the key is stored, and the file downloads', async ({ page }) => {
    const calls = await servePdf(page, 'tote-wall', [403]);
    await open(page);
    await field(page).fill(email);
    const file = page.waitForEvent('download');
    await download(page).click();
    expect((await file).suggestedFilename()).toBe('cutonce-tote-wall.pdf');
    await expect(message(page)).toHaveText(downloading);
    expect(calls).toEqual([
      { path: 'pdf', body: size, key: undefined },
      { path: 'email', body: { ...size, email }, key: undefined },
      { path: 'pdf', body: size, key },
    ]);
    expect(await page.evaluate(() => localStorage.getItem('c1x-device'))).toBe(key);
  });

  test('ST13_AC8 403 before and after the email: one email, two downloads, and the box says it was emailed', async ({ page }, info) => {
    const calls = await servePdf(page, 'tote-wall', [403, 403]);
    await open(page);
    await field(page).fill(email);
    await download(page).click();
    await expect(message(page)).toHaveText('We’ve emailed it to you. Check your inbox.');
    expect(calls.map((c) => c.path)).toEqual(['pdf', 'email', 'pdf']);
    await shot(page, info, 'emailed');
  });
});

test('ST13_AC4 Email it sends once and the line names the email; a bad address sends nothing', async ({ page }, info) => {
  const calls = await servePdf(page, 'tote-wall', []);
  await open(page);
  const send = box(page).getByRole('button', { name: 'Email it' });
  await field(page).fill('name@');
  await send.click();
  await expect(message(page)).toHaveText('Enter an email address like name@example.com.');
  await expect(field(page)).toHaveAttribute('aria-invalid', 'true');
  expect(calls).toEqual([]);

  await field(page).fill(email);
  await field(page).press('Enter');
  await expect(message(page)).toHaveText(`On its way to ${email}: the PDF and a link to your build.`);
  expect(calls).toEqual([{ path: 'email', body: { ...size, email }, key: undefined }]);
  await shot(page, info, 'sent');

  // An address wider than the phone wraps inside the box.
  const long = `${'builder'.repeat(8)}@example.com`;
  await field(page).fill(long);
  await send.click();
  await expect(message(page)).toContainText(long);
  expect(await message(page).evaluate((el) => el.scrollWidth <= el.clientWidth)).toBe(true);
});

for (const [status, line, emailed] of [
  [429, 'Too many tries. Try again in an hour.', 'Too many tries. Try again in an hour.'],
  [500, 'The PDF couldn’t be made just now. Try Email it to me instead.', 'That didn’t send. Try again.'],
] as const) {
  test.describe(`a ${status}`, () => {
    test.use({ expectedError: `status of ${status}` });
    test(`ST13_Req5 ${status} on the download and on the email`, async ({ page }) => {
      await servePdf(page, 'tote-wall', [status], status);
      await open(page);
      await download(page).click();
      await expect(message(page)).toHaveText(line);
      await field(page).fill(email);
      await box(page).getByRole('button', { name: 'Email it' }).click();
      await expect(message(page)).toHaveText(emailed);
    });
  });
}

const paid = { ...plans[0], id: 'power-wall', name: 'Power tool and battery wall', access: 'paid', build: 'firstBuild', priceCents: 1500, priceNowCents: 750 };

async function servePaid(page: Page, owned: boolean) {
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
  await page.route('**/api/v1/plans/power-wall', (route) => route.fulfill({ json: { ...detail, ...paid, owned } }));
  await page.route('**/api/v1/plans/power-wall/configure', (route) =>
    route.fulfill({ json: { ...defaults, locked: !owned, plan: { ...defaults.plan, id: paid.id, name: paid.name } } }));
}

test('ST13_AC5 an owned paid plan: no email field, and Email it to me sends no email address', async ({ page }, info) => {
  await servePaid(page, true);
  const calls = await servePdf(page, 'power-wall', []);
  await open(page, '/power-wall');
  await expect(field(page)).toHaveCount(0);
  const file = page.waitForEvent('download');
  await download(page).click();
  expect((await file).suggestedFilename()).toBe('cutonce-power-wall.pdf');
  await box(page).getByRole('button', { name: 'Email it to me' }).click();
  await expect(message(page)).toHaveText('On its way to the email you bought with: the PDF and the link to this build.');
  expect(calls.map((c) => c.body)).toEqual([size, size]);
  await shot(page, info, 'owned');
});

test('ST13_AC6 a paid plan that is not owned has no box', async ({ page }) => {
  await servePaid(page, false);
  await page.goto('/power-wall');
  await expect(page.locator('#share-build')).toBeVisible();
  await expect(box(page)).toHaveCount(0);
});
