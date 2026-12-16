// EP-Site-Shell/CR-14: Privacy, Resend and Corrections, and what Legal and the footer show in production and in UAT,
// at phone (375×812, touch) and desktop (1280×800). The recorded health answer is UAT; production is set per test.
// Screenshots: test-results/shots/<size>-privacy.png, -resend.png, -resend-sent.png, -corrections.png.
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';

/** Answers the health call as this environment. */
async function health(page: Page, environment: 'UAT' | 'Production') {
  await page.route('**/api/v1/health', (route) =>
    route.fulfill({ json: { status: 'ok', environment, version: '0.5.0', commit: 'abc1234', builtAt: '2026-12-15T00:00:00Z' } }),
  );
}

const sampleTags = (page: Page) => page.getByRole('note', { name: 'Sample data' });
const footerLegal = (page: Page) => page.locator('footer.site-footer .col').filter({ hasText: 'Legal' });

const analytics =
  "I count visits with Umami, which runs on my own server at stats.cutonce.build. It sets no cookies and doesn't follow you to other sites. It also makes heat maps of where people click and scroll on a page, so I can find what's confusing and fix it. It doesn't record visits or what you type. C1X uses no advertising cookies.";

test('CR14_AC1 production: Privacy shows the board sections and the traffic-stats wording, and nothing about email or saved builds', async ({ page }) => {
  await health(page, 'Production');
  await page.goto('/privacy');
  await expect(page.locator('h1')).toHaveText('Privacy');
  await expect(page).toHaveTitle('Privacy · Cut Once');
  await expect(page.locator('main h2')).toHaveText([
    'What C1X collects',
    'What C1X doesn’t collect',
    'Cookies and store links',
    'Services C1X uses',
    'How long it’s kept',
    'Your data',
    'Children',
    'Changes',
    'Contact',
  ]);
  await expect(page.locator('.jump-pill')).toHaveText(['Collects', 'Doesn’t collect', 'Cookies', 'Services', 'How long', 'Your data', 'Children', 'Changes', 'Contact']);
  await expect(page.locator('#services h3', { hasText: 'Analytics' }).locator('+ p')).toHaveText(analytics);
  await expect(page.locator('#services')).toContainText('Hosted on a server I run, behind Cloudflare. Server logs are kept for 60 days.');
  const text = await page.locator('main').innerText();
  expect(text).not.toMatch(/email address|saved build|Stripe|unsubscribe|\[|\]/i);
  expect(text.toLowerCase()).not.toContain('no analytics');
  await expect(sampleTags(page)).toHaveCount(0);
});

test('CR14_AC2 UAT: the email and saved-build paragraphs show with a Sample tag', async ({ page }, info) => {
  await health(page, 'UAT');
  await page.goto('/privacy');
  await expect(page.getByText('Your email address, if you save a build, ask for a PDF or join the email list.')).toBeVisible();
  await expect(page.getByText('The size settings of a build you save')).toBeVisible();
  await expect(page.locator('#collect').getByRole('note', { name: 'Sample data' }).first()).toHaveText('Sample');
  expect(await sampleTags(page).count()).toBeGreaterThan(5);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-privacy.png`, fullPage: true });
});

test('CR14_AC3 production: Legal shows Safety, Terms, the Privacy pointer and Contact, and no draft sections', async ({ page }) => {
  await health(page, 'Production');
  await page.goto('/legal');
  await expect(page.locator('main h2')).toHaveText(['Safety', 'Terms of use', 'Contact']);
  await expect(page.locator('.jump-pill')).toHaveText(['Safety', 'Terms', 'Contact']);
  await expect(page.locator('.intro').getByRole('link', { name: 'Privacy page' })).toHaveAttribute('href', '/privacy');
  const text = await page.locator('main').innerText();
  expect(text).not.toMatch(/Paid plans|Store links|Stripe|commission|unsubscribe/);
  await expect(sampleTags(page)).toHaveCount(0);
  await page.locator('.intro').getByRole('link', { name: 'Privacy page' }).click();
  await expect(page).toHaveURL(/\/privacy$/);
});

for (const environment of ['UAT', 'Production'] as const) {
  for (const hash of ['#privacy-h', '#privacy']) {
    test(`CR14_AC4 ${environment}: /legal${hash} opens /privacy`, async ({ page }) => {
      await health(page, environment);
      await page.goto(`/legal${hash}`);
      await expect(page.locator('h1')).toHaveText('Privacy');
      expect(new URL(page.url()).pathname).toBe('/privacy');
    });
  }
}

test('CR14_AC5 production: /resend and /corrections are the 404 page, and the footer links to neither', async ({ page }) => {
  await health(page, 'Production');
  for (const path of ['/resend', '/corrections']) {
    await page.goto(path);
    await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
  }
  await expect(footerLegal(page).locator('a')).toHaveText(['Safety', 'Terms', 'Privacy']);
  await expect(footerLegal(page).getByRole('link', { name: 'Privacy' })).toHaveAttribute('href', '/privacy');
  await expect(page.locator('footer.site-footer a[href="/resend"], footer.site-footer a[href="/corrections"]')).toHaveCount(0);
});

test('CR14_AC5 UAT: the footer links to both draft pages, and they open', async ({ page }) => {
  await health(page, 'UAT');
  await page.goto('/privacy');
  await expect(footerLegal(page).locator('a')).toHaveText(['Safety', 'Terms', 'Privacy', 'Resend my unlock link', 'Corrections']);
  await footerLegal(page).getByRole('link', { name: 'Resend my unlock link' }).click();
  await expect(page.locator('h1')).toHaveText('Resend my unlock link');
  await expect(page).toHaveTitle('Resend my unlock link · Cut Once');
  await footerLegal(page).getByRole('link', { name: 'Corrections' }).click();
  await expect(page.locator('h1')).toHaveText('Corrections');
  await expect(page).toHaveTitle('Corrections · Cut Once');
});

test('CR14_AC6 UAT: Send it again shows the confirmation and nothing leaves the page', async ({ page }, info) => {
  await health(page, 'UAT');
  await page.goto('/resend');
  await expect(page.locator('h1')).toHaveText('Resend my unlock link');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-resend.png`, fullPage: true });

  const sent: string[] = [];
  page.on('request', (request) => sent.push(`${request.method()} ${request.url()}`));
  await page.getByLabel('Email you used at checkout').fill('buyer@example.com');
  await page.getByRole('button', { name: 'Send it again' }).click();
  const confirmation = page.getByRole('status');
  await expect(confirmation).toHaveText(/^If that address bought a plan here, its unlock link is on the way\./);
  await expect(page.getByLabel('Email you used at checkout')).toHaveCount(0);
  expect(new URL(page.url()).pathname).toBe('/resend');
  expect(sent).toEqual([]);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-resend-sent.png`, fullPage: true });
});

test('CR14_AC6 UAT: an empty or malformed address is not sent', async ({ page }) => {
  await health(page, 'UAT');
  await page.goto('/resend');
  await page.getByRole('button', { name: 'Send it again' }).click();
  await expect(page.getByRole('status')).toHaveCount(0);
  await page.getByLabel('Email you used at checkout').fill('not-an-address');
  await page.getByRole('button', { name: 'Send it again' }).click();
  await expect(page.getByRole('status')).toHaveCount(0);
});

test('CR14_AC7 UAT: the sample plans show under a Sample tag', async ({ page }, info) => {
  await health(page, 'UAT');
  await page.goto('/corrections');
  await expect(page.getByRole('note', { name: 'Sample data' })).toHaveText('Sample');
  await expect(page.locator('.list h3')).toHaveText(['Tote storage wall', 'Power tool and battery wall', 'File cabinet workbench']);
  await expect(page.getByText('No corrections yet.')).toHaveCount(3);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-corrections.png`, fullPage: true });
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

for (const path of ['/legal', '/privacy', '/resend', '/corrections']) {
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
  for (const control of [page.getByLabel('Email you used at checkout'), page.getByRole('button', { name: 'Send it again' })]) {
    const box = (await control.boundingBox())!;
    expect(card.width - box.width).toBeLessThan(2 * 24 + 2); // the card's padding, no more
  }
});
