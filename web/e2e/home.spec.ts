// EP-Home-and-About/HA-D20: Home in a real browser at both sizes: the scroll through one tote wall, the plans at the end,
// and the page without 3D. (How the plans slide: plan-loop.spec.ts; the words and prices: home.spec.ts beside the page.)
import type { Page } from '@playwright/test';
import plans from '../src/testing/fixtures/plans.json';
import build from '../src/testing/fixtures/tote-wall-default.json';
import { expect, test } from './fixtures';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the viewer specs

const paid = {
  ...plans[0], id: 'paid-shelf', name: 'Paid shelf', access: 'paid', area: 'workshop', build: 'firstBuild', priceCents: 1000, priceNowCents: 500,
};

async function open(page: Page, several = true) {
  if (several) {
    await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
    await page.route('**/api/v1/plans/paid-shelf/configure', (route) => route.fulfill({ json: build }));
  }
  await page.goto('/');
  await expect(page.locator('.story .canvas canvas')).toBeVisible();
}
/** Scrolls to a share of the story: 0 the top, 1 its last slide. */
const to = (page: Page, share: number) =>
  page.evaluate((at) => {
    const story = document.querySelector<HTMLElement>('.scroller')!;
    scrollTo({ top: (story.offsetHeight - innerHeight) * at, behavior: 'instant' });
  }, share);
const slide = (page: Page) => page.locator('.chapter.on');

test('HA_D20 Home opens on the wall and the words, and scrolling reaches every plan', async ({ page, isMobile }, info) => {
  await open(page);
  await expect(page).toHaveTitle('Woodworking Plans, Drawn to Your Numbers · Cut Once');
  await expect(page.locator('h1')).toHaveText('Build it to fit.');
  await expect(page.locator('app-site-header .logo-link img')).toBeVisible();
  await expect(page.locator('.c1 .btn')).toHaveAttribute('href', '/plans');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-home.png` });

  await to(page, 0.3);
  await expect(slide(page)).toContainText('Customize your plan for your space, needs, and wants.');
  await expect(page.locator('app-site-header header')).toBeHidden();
  await to(page, 1);
  await expect(slide(page)).toContainText('Everything you can build with Cut Once.');
  await expect(page.locator('app-site-header header')).toBeVisible();

  // The plan in the middle is named, priced and linked, and an arrow brings the next one.
  const shelf = page.locator('.shelf');
  await expect(shelf.locator('.btn')).toBeVisible();
  const middle = async () => (await shelf.locator('p').textContent())!.trim();
  const first = await middle();
  await shelf.getByRole('button', { name: 'Next plan' }).click();
  await expect.poll(middle).not.toBe(first);
  expect([first, await middle()].sort()).toEqual(['Paid shelf $5', 'Tote storage wall Free']);
  for (const target of await shelf.locator('button, .btn').all()) {
    expect((await target.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  }
  if (isMobile) await page.setViewportSize({ width: 360, height: 740 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(page.viewportSize()!.width);
});

test('HA_D20 with one plan listed the story ends on it, with no price and nothing to slide', async ({ page }) => {
  await open(page, false);
  await to(page, 1);
  await expect(slide(page)).toContainText('This one’s free.');
  await expect(page.locator('main')).not.toContainText(/Plans start at|Everything you can build/);
  await expect(page.locator('.pin')).toHaveCount(0);
});

test('HA_D20 the down button goes slide by slide', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' }); // it jumps there
  await open(page);
  await page.getByRole('button', { name: 'Next slide' }).click();
  await expect(slide(page)).toContainText('Customize your plan');
  await page.getByRole('button', { name: 'Next slide' }).click();
  await expect(slide(page)).toContainText('Download your custom cut list');
});

test('HA_D20 without 3D the same words come with pictures and links', async ({ page }) => {
  await page.addInitScript(() => {
    const getContext = HTMLCanvasElement.prototype.getContext;
    HTMLCanvasElement.prototype.getContext = function (type: string, ...rest: never[]) {
      return /webgl/.test(type) ? null : (getContext as (...a: unknown[]) => unknown).call(this, type, ...rest);
    } as typeof getContext;
  });
  await page.goto('/');
  await expect(page.locator('main.plain h1')).toHaveText('Build it to fit.');
  await expect(page.locator('main.plain img').first()).toBeVisible();
  await expect(page.locator('main.plain li a')).toHaveAttribute('href', '/tote-wall');
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(page.viewportSize()!.width);
});
