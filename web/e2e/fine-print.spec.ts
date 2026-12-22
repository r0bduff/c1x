// Privacy and Corrections after EP-Paid-Plans/ST-05, and Get my plans back (EP-Site-Shell/CR-14), at phone (375×812,
// touch) and desktop (1280×800). The recorded health answer is UAT; production is set per test.
// Screenshots: test-results/shots/<size>-privacy.png.
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';

/** Answers the health call as this environment. */
async function health(page: Page, environment: 'UAT' | 'Production') {
  await page.route('**/api/v1/health', (route) =>
    route.fulfill({ json: { status: 'ok', environment, version: '0.6.0', commit: 'abc1234', builtAt: '2026-12-22T00:00:00Z' } }),
  );
}

for (const environment of ['UAT', 'Production'] as const) {
  for (const path of ['/privacy', '/legal#privacy']) {
    test(`ST05_AC3 ${environment}: ${path} lands on the Privacy section of Legal`, async ({ page }, info) => {
      await health(page, environment);
      await page.goto(path);
      await expect(page).toHaveURL(/\/legal#privacy$/);
      await expect(page.locator('#privacy-h')).toBeInViewport({ ratio: 1 });
      await page.screenshot({ path: `test-results/shots/${info.project.name}-privacy.png` });
    });
  }

  test(`ST05_AC3 ${environment}: /corrections is the 404 page and nothing links to it`, async ({ page }) => {
    await health(page, environment);
    await page.goto('/corrections');
    await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
    await expect(page.locator('a[href^="/corrections"], a[href^="/privacy"]')).toHaveCount(0);
  });
}

test('ST08 an empty or malformed address is not sent', async ({ page }) => {
  await health(page, 'UAT');
  await page.goto('/resend');
  await page.getByRole('button', { name: 'Send me my link' }).click();
  await expect(page.getByRole('status')).toHaveCount(0);
  await page.getByLabel('Your email').fill('not-an-address');
  await page.getByRole('button', { name: 'Send me my link' }).click();
  await expect(page.getByRole('status')).toHaveCount(0);
});

/** The height and width of what a finger can hit on `el`: its box, grown by an invisible ::after area if it has one. */
const reach = (el: Locator) =>
  el.evaluate((node) => {
    const box = node.getBoundingClientRect();
    const after = getComputedStyle(node, '::after');
    const grows = after.content !== 'none' && after.position === 'absolute';
    const n = (value: string) => (grows ? parseFloat(value) || 0 : 0);
    return {
      height: box.height - n(after.top) - n(after.bottom),
      width: box.width - n(after.left) - n(after.right),
    };
  });

for (const path of ['/legal', '/resend', '/support']) {
  test(`CR14_AC8 ${path}: nothing scrolls sideways at 360 px, and every link and button has a 44 px touch area`, async ({ page, isMobile }) => {
    await health(page, 'UAT');
    if (isMobile) await page.setViewportSize({ width: 360, height: 812 });
    await page.goto(path);
    await expect(page.locator('h1')).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    for (const target of await page.locator('main a[href], main button').all()) {
      const { height, width } = await reach(target);
      const name = (await target.textContent())?.trim();
      expect(height, `${name} is tall enough`).toBeGreaterThanOrEqual(43.5);
      expect(width, `${name} is wide enough`).toBeGreaterThanOrEqual(43.5);
    }
  });
}

test('CR14_AC8 /resend on a phone: the email field and button are as wide as the card', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await health(page, 'UAT');
  await page.goto('/resend');
  const card = (await page.locator('section.card').boundingBox())!;
  for (const control of [page.getByLabel('Your email'), page.getByRole('button', { name: 'Send me my link' })]) {
    const box = (await control.boundingBox())!;
    expect(card.width - box.width).toBeLessThan(2 * 24 + 2); // the card's padding, no more
  }
});
