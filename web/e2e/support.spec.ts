// EP-Site-Shell/ST-07: the Support page, run as `phone` and `desktop`. Screenshots: test-results/shots/<size>-support.png.
// The form is EP-Paid-Plans/ST-05's: <size>-support-refund.png and -support-sent.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import plans from '../src/testing/fixtures/plans.json';

const addresses = ['support@cutonce.build', 'robert@cutonce.build', 'info@cutonce.build'];
const purposes = [
  'Questions, something wrong in a plan, or a bug',
  'Feedback, ideas for plans, or anything personal',
  'General and business questions',
];

test('ST07_AC1 shows the eyebrow, heading and each address as a mail link with its purpose', async ({ page }) => {
  await page.goto('/support');
  await expect(page).toHaveTitle('Support · C1X');
  await expect(page.locator('.eyebrow')).toHaveText('Help');
  await expect(page.locator('h1')).toHaveText('Support');
  for (const [i, address] of addresses.entries()) {
    await expect(page.locator(`main a[href="mailto:${address}"]`)).toHaveText(address);
    await expect(page.locator('.contacts li').nth(i)).toContainText(purposes[i]);
  }
});

test('ST07_AC2 lists the four things to include and links safety notes to /legal#safety', async ({ page }) => {
  await page.goto('/support');
  await expect(page.locator('#include li')).toHaveCount(4);
  await expect(page.locator('#include')).toContainText('The page address.');
  await expect(page.locator('#include')).toContainText('A photo, if it is about a build or a cut.');
  await expect(page.locator('main').getByRole('link', { name: 'safety notes' })).toHaveAttribute('href', '/legal#safety');
});

test('ST07_AC4 one column, no sideways scroll, address rows at least 44 px tall', async ({ page }) => {
  await page.goto('/support');
  await expect(page.locator('h1')).toBeVisible();
  const width = page.viewportSize()!.width;
  expect(await page.evaluate((w) => Math.max(0, document.documentElement.scrollWidth - w), width)).toBe(0);
  expect((await page.locator('main').boundingBox())!.width).toBeLessThanOrEqual(760);
  for (const address of addresses) {
    expect((await page.locator(`main a[href="mailto:${address}"]`).boundingBox())!.height).toBeGreaterThanOrEqual(44);
  }
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-support.png`, fullPage: true });
});

test('ST07_AC4 holds at 360 px wide', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await page.goto('/support');
  await expect(page.locator('h1')).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);
});

test('ST07_AC5 /support opens and no header link is marked current', async ({ page }) => {
  await page.goto('/support');
  await expect(page.locator('h1')).toHaveText('Support');
  await expect(page.locator('app-site-header [aria-current="page"]')).toHaveCount(0);
});

const paid = (id: string, name: string, released = true) => ({ ...plans[0], id, name, access: 'paid', released });

/** A site key, a stand-in for Turnstile's script that passes as its test key does, and every post that goes out. */
async function form(page: Page) {
  const posts: unknown[] = [];
  await page.route('**/api/v1/plans', (route) =>
    route.fulfill({ json: [...plans, paid('cold-frame', 'Cold frame'), paid('not-yet', 'Not yet', false)] }),
  );
  await page.route('**/api/v1/support/config', (route) => route.fulfill({ json: { turnstileSiteKey: '1x00000000000000000000AA' } }));
  await page.route('https://challenges.cloudflare.com/turnstile/**', (route) =>
    route.fulfill({
      contentType: 'text/javascript',
      body: "window.turnstile = { render(el, o) { el.textContent = 'Success'; el.dataset.size = o.size; this.pass = o.callback; o.callback('test-token'); return 'w'; }, reset() { this.pass('fresh-token'); }, remove() {} };",
    }),
  );
  await page.route('**/api/v1/support', (route) => {
    posts.push(route.request().postDataJSON());
    return route.fulfill({ status: 202, json: { message: 'Sent. The reply comes from support@cutonce.build, usually within a couple of days.' } });
  });
  await page.goto('/support');
  await expect(page.getByRole('group', { name: 'Spam check' })).toHaveText('Success');
  return posts;
}

const shot = (page: Page, name: string) =>
  page.screenshot({ path: `test-results/shots/${test.info().project.name}-${name}.png`, fullPage: true });

test('ST05_AC1 a filled form with a passing spam check posts once with the token and shows the done line', async ({ page }) => {
  const posts = await form(page);
  await expect(page.getByLabel('What is it about?')).toHaveValue('question');
  await page.getByLabel('Your email').fill('builder@example.com');
  await page.getByLabel('Message').fill('How wide is it?');
  await shot(page, 'support');
  for (const control of [page.getByLabel('What is it about?'), page.getByLabel('Your email'), page.getByRole('button', { name: 'Send' })]) {
    expect((await control.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  }
  await page.getByRole('button', { name: 'Send' }).click();
  await expect(page.getByRole('status')).toHaveText('Sent. The reply comes from support@cutonce.build, usually within a couple of days.');
  expect(posts).toEqual([
    { topic: 'question', email: 'builder@example.com', planId: null, message: 'How wide is it?', turnstileToken: 'test-token' },
  ]);
  await shot(page, 'support-sent');
});

test('ST05_AC1 the spam check fills the card, and is compact on a 360 px phone', async ({ page }) => {
  await form(page);
  const check = page.getByRole('group', { name: 'Spam check' });
  await expect(check).toHaveAttribute('data-size', 'flexible');
  await page.setViewportSize({ width: 360, height: 800 });
  await page.reload();
  await expect(check).toHaveAttribute('data-size', 'compact');
});

test('ST05_AC2 a refund shows the plan select, listing only released paid plans, and the 30-day line', async ({ page }) => {
  const posts = await form(page);
  await expect(page.getByLabel('Plan you bought')).toHaveCount(0);
  await page.getByLabel('What is it about?').selectOption('refund');
  await expect(page.getByLabel('Plan you bought').locator('option')).toHaveText(['Cold frame']);
  await expect(page.getByText('Full refund within 30 days of buying.')).toBeVisible();
  await expect(page.getByLabel('Your email')).toHaveAccessibleDescription('Use the email you paid with, so the right order is found.');
  await shot(page, 'support-refund');
  await page.getByLabel('Your email').fill('buyer@example.com');
  await page.getByLabel('Message').fill('It did not open.');
  await page.getByRole('button', { name: 'Send' }).click();
  await expect(page.getByRole('status')).toBeVisible();
  expect(posts).toMatchObject([{ topic: 'refund', planId: 'cold-frame' }]);
});

test.describe('when the send fails', () => {
test.use({ expectedError: 'status of 503' });

test('CR14_AC5 a failed send keeps every field, shows the server words, and a second try sends', async ({ page }) => {
  const posts = await form(page);
  const words = "That didn't send. Your message is still here. Try again in a minute.";
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  // Added after form()'s route, so it answers the first post; fallback() hands the second one back to it.
  let failed: unknown;
  await page.route('**/api/v1/support', async (route) => {
    if (failed) return route.fallback();
    failed = route.request().postDataJSON();
    await held;
    return route.fulfill({ status: 503, contentType: 'application/problem+json', body: JSON.stringify({ detail: words }) });
  });
  await page.getByLabel('What is it about?').selectOption('refund');
  await page.getByLabel('Your email').fill('buyer@example.com');
  await page.getByLabel('Message').fill('It did not open.');
  const send = page.getByRole('button', { name: 'Send' });
  await send.click();
  await expect(send).toBeDisabled();
  release();

  await expect(page.getByRole('status')).toHaveText(words);
  await expect(page.getByLabel('What is it about?')).toHaveValue('refund');
  await expect(page.getByLabel('Your email')).toHaveValue('buyer@example.com');
  await expect(page.getByLabel('Plan you bought')).toHaveValue('cold-frame');
  await expect(page.getByLabel('Message')).toHaveValue('It did not open.');
  await shot(page, 'support-failed');
  await send.click();
  await expect(page.getByRole('status')).toHaveText('Sent. The reply comes from support@cutonce.build, usually within a couple of days.');
  expect(failed).toMatchObject({ turnstileToken: 'test-token' });
  expect(posts).toMatchObject([{ message: 'It did not open.', turnstileToken: 'fresh-token' }]);
});
});
