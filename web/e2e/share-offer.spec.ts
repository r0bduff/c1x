// EP-Site-Shell/ST-19: the "Show us your build" offer around the site, at phone (375 x 812, touch) and desktop (1280 x 800).
// Screenshots: test-results/shots/<size>-offer-<page>.png.
import type { Page, TestInfo } from '@playwright/test';
import { expect, test } from './fixtures';
import detail from '../src/testing/fixtures/tote-wall-plan.json';
import plans from '../src/testing/fixtures/plans.json';
import defaults from '../src/testing/fixtures/tote-wall-default.json';

const WORDS = "Show us your build and we'll give you a code for 50% off your next purchase!";
const paid = { ...plans[0], id: 'power-wall', name: 'Power Tool and Battery Wall Plans', access: 'paid', priceCents: 1500, priceNowCents: 750 };
const me = { plans: [{ planId: plans[0].id, orderNumber: 'C1X-123' }], builds: [] };

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

async function serve(page: Page, withPaid: boolean) {
  if (withPaid) {
    await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
    await page.route('**/api/v1/plans/power-wall', (route) => route.fulfill({ json: { ...detail, ...paid } }));
    await page.route('**/api/v1/plans/power-wall/configure', (route) => route.fulfill({ json: defaults }));
  }
  // Only My plans gets this answer; the build page keeps the fixtures' saved build.
  await page.route('**/api/v1/me', (route) =>
    new URL(route.request().frame().url()).pathname === '/plans' ? route.fulfill({ json: me }) : route.fallback(),
  );
}

async function shot(page: Page, info: TestInfo, selector: string, name: string) {
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.locator(selector).screenshot({ path: `test-results/shots/${info.project.name}-offer-${name}.png` });
}

async function tall(page: Page, selector: string) {
  expect((await page.locator(selector).boundingBox())!.height).toBeGreaterThanOrEqual(44);
}

test('ST19_AC2 the finish line has the offer card above "Your next build", carrying the plan and the build', async ({ page }, info) => {
  await serve(page, true);
  await page.goto('/tote-wall/build?bays=5');
  const card = page.locator('#finish app-share-offer');
  await expect(card.locator('h3')).toHaveText(WORDS, { timeout: 30_000 });
  await expect(card.locator('app-code-ticket')).toContainText('Built one?');
  await expect(page.getByRole('link', { name: 'Built it? Send a photo' })).toHaveCount(0);
  await card.scrollIntoViewIfNeeded();
  const next = (await page.locator('#finish .next').boundingBox())!;
  const offer = (await card.boundingBox())!;
  expect(offer.y + offer.height).toBeLessThanOrEqual(next.y);
  await tall(page, '#finish app-share-offer .btn');
  await shot(page, info, '#finish app-share-offer', 'finish');
  const href = new URL((await card.locator('.btn').getAttribute('href'))!, page.url());
  expect(href.pathname).toBe('/share');
  expect(href.searchParams.get('plan')).toBe('tote-wall');
  expect(href.searchParams.get('build')).toBe(page.url());
});

test('ST19_AC1 Home, My plans, About and the footer link to /share in the same words', async ({ page }, info) => {
  await serve(page, true);

  await page.goto('/');
  const card = page.locator('app-home app-share-offer');
  await expect(card.locator('h2')).toHaveText(WORDS);
  await expect(card.locator('.btn')).toHaveAttribute('href', '/share');
  await card.scrollIntoViewIfNeeded();
  const [plansBox, offer, about] = await Promise.all(
    ['#projects', 'app-home app-share-offer', '#about-c1x'].map(async (s) => (await page.locator(s).boundingBox())!),
  );
  expect(offer.y).toBeGreaterThanOrEqual(plansBox.y + plansBox.height);
  expect(about.y).toBeGreaterThanOrEqual(offer.y + offer.height);
  await shot(page, info, 'app-home app-share-offer', 'home');
  const footer = page.locator('footer.site-footer');
  await expect(footer.getByRole('link', { name: 'Show us your build' })).toHaveAttribute('href', '/share');
  await expect(footer.locator('.col li')).toContainText(['All plans', 'Home', 'About', 'Show us your build']);
  await shot(page, info, 'footer.site-footer', 'footer');

  await page.goto('/plans');
  const line = page.locator('.mine .offer-line a');
  await expect(line).toHaveText(WORDS);
  await expect(line).toHaveAttribute('href', '/share');
  await tall(page, '.mine .offer-line a');
  await shot(page, info, '.mine', 'my-plans');

  await page.goto('/about');
  const link = page.locator('.story a[href="/share"]');
  await expect(link).toHaveText('share your build form on the website');
  await expect(page.locator('.story').last()).toContainText('or fill out the share your build form on the website!');
  await expect(page.locator('app-about')).not.toContainText('50% off');
  await shot(page, info, '.story-block', 'about');
});

test('ST19_AC3 with only the tote wall listed no page links to /share and the finish line keeps its email', async ({ page }) => {
  await serve(page, false);
  for (const [path, ready] of [['/', '#about-c1x'], ['/plans', '.mine'], ['/about', '.story']]) {
    await page.goto(path);
    await expect(page.locator(ready).first()).toBeVisible();
    await expect(page.locator('a[href^="/share"]')).toHaveCount(0);
  }
  await expect(page.locator('.story').last()).toContainText('or fill out the share your build form on the website!');
  await page.goto('/tote-wall/build');
  await expect(page.getByRole('link', { name: 'Built it? Send a photo' })).toHaveAttribute('href', /^mailto:/, { timeout: 30_000 });
  await expect(page.locator('a[href^="/share"]')).toHaveCount(0);
});

test('ST19_AC4 with no plans on the device neither My plans nor its line shows', async ({ page }) => {
  await serve(page, true);
  await page.route('**/api/v1/me', (route) => route.fulfill({ json: { plans: [], builds: [] } }));
  await page.goto('/plans');
  await expect(page.locator('app-plan-card').first()).toBeVisible();
  await expect(page.locator('.mine, .offer-line')).toHaveCount(0);
});

test('ST19_AC5 the header has no "Show us your build"', async ({ page }) => {
  await serve(page, true);
  await page.goto('/about');
  await expect(page.locator('.story a[href="/share"]')).toBeVisible();
  await expect(page.locator('app-site-header a[href^="/share"]')).toHaveCount(0);
});
