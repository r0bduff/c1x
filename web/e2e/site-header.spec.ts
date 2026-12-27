// EP-Site-Shell/ST-03, ink look (2026-12-26): the site header measured in the built app, at phone (375 × 812, touch) and
// desktop (1280 × 800). Which link is current and where the button goes are in site-header.spec.ts (unit).
// Screenshots: test-results/shots/<size>-site-header.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import plans from '../src/testing/fixtures/plans.json';

const header = (page: Page) => page.locator('app-site-header header');
const links = (page: Page) => header(page).getByRole('navigation', { name: 'Main' });
const planButton = (page: Page) => header(page).getByRole('link', { name: 'Plan your build' });

async function open(page: Page, path: string): Promise<void> {
  await page.goto(path);
  await expect(page.locator('app-env-banner')).toBeVisible(); // health has answered; layout is settled
  await expect(header(page)).toBeVisible();
}

test('ST03_AC1 the logo is left, Home, Plans and About right on one row, and nothing overflows at 360 px', async ({ page, isMobile }, info) => {
  await open(page, '/support');
  await expect(links(page).getByRole('link')).toHaveText(['Home', 'Plans', 'About']);
  await expect(planButton(page)).toHaveCount(0);
  if (isMobile) await page.setViewportSize({ width: 360, height: 812 });
  const logo = (await header(page).getByRole('link', { name: 'Cut Once' }).boundingBox())!;
  const bar = (await links(page).boundingBox())!;
  expect(bar.x).toBeGreaterThan(logo.x + logo.width);
  expect(Math.abs(bar.y + bar.height / 2 - (logo.y + logo.height / 2))).toBeLessThan(2);
  expect(bar.x + bar.width).toBeLessThanOrEqual(page.viewportSize()!.width - 16);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  for (const link of await links(page).getByRole('link').all()) {
    expect((await link.boundingBox())!.height).toBeGreaterThanOrEqual(isMobile ? 44 : 40);
  }
  await header(page).screenshot({ path: `test-results/shots/${info.project.name}-site-header.png` });
});

test('ST03_AC4 Home has the button, which goes to the one live plan; a phone shows it in place of the links', async ({ page, isMobile }) => {
  await open(page, '/');
  await expect(links(page)).toBeVisible({ visible: !isMobile });
  await planButton(page).click();
  await expect(page).toHaveURL(`/${plans[0].id}`);
});

test('ST03_AC5 on a plan page (with a query string) Plans is current and the header sits in the page', async ({ page }) => {
  await open(page, '/tote-wall?bays=6');
  await expect(links(page).locator('[aria-current]')).toHaveText('Plans');
  await expect(planButton(page)).toHaveCount(0);
  await expect(header(page)).toHaveCSS('position', 'static');
});

test('ST03_AC7 on an ink page the header floats over the page, below the UAT banner', async ({ page }) => {
  await open(page, '/legal');
  const banner = (await page.locator('app-env-banner').boundingBox())!;
  const main = (await page.locator('main').boundingBox())!;
  const bar = (await header(page).boundingBox())!;
  expect(bar.y).toBeCloseTo(banner.y + banner.height, 0);
  expect(main.y).toBeCloseTo(bar.y, 0);
  const title = (await page.locator('h1').boundingBox())!;
  expect(title.y).toBeGreaterThanOrEqual(bar.y + bar.height);
});

test('ST03_AC1 keyboard: Tab reaches the logo and links in reading order', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop only');
  await open(page, '/support');
  const order: string[] = [];
  for (let i = 0; i < 4; i++) {
    await page.keyboard.press('Tab');
    order.push(await page.evaluate(() => document.activeElement?.textContent?.trim() || 'logo'));
  }
  expect(order).toEqual(['logo', 'Home', 'Plans', 'About']);
});
