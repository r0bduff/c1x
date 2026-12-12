// EP-Site-Shell/ST-08: the page-not-found page in the built app, at phone and desktop size.
// Screenshots: test-results/shots/<size>-not-found.png.
import { expect, test } from './fixtures';

test('ST08_AC1_AC2_shows_in_the_shell_and_buttons_go_on', async ({ page }) => {
  await page.goto('/no-such-page');
  await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
  expect(new URL(page.url()).pathname).toBe('/no-such-page');
  await expect(page).toHaveTitle('Page not found · C1X');
  await expect(page.locator('app-site-header')).toBeVisible();
  await expect(page.locator('footer.site-footer')).toBeVisible();
  await expect(page.getByRole('img', { name: /dimension line labelled 404/ })).toBeVisible();
  await expect(page.locator('app-site-header [aria-current]')).toHaveCount(0);

  await page.getByRole('link', { name: 'Go home' }).click();
  expect(new URL(page.url()).pathname).toBe('/');
  await page.goBack();
  await page.getByRole('link', { name: 'See the plans' }).click();
  expect(new URL(page.url()).pathname).toBe('/plans');
});

test('ST08_AC3_deeper_unknown_addresses_show_it', async ({ page }) => {
  for (const path of ['/tote-wall/extra', '/legal/x', '/support/x']) {
    await page.goto(path);
    await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
  }
});

test('ST08_AC5_fits_without_sideways_scroll_and_buttons_are_tall', async ({ page }, info) => {
  await page.goto('/no-such-page');
  await expect(page.locator('h1')).toBeVisible();
  if (info.project.name === 'phone') await page.setViewportSize({ width: 360, height: 812 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  const frame = (await page.locator('.frame').boundingBox())!;
  const drawing = (await page.locator('svg.dimension').boundingBox())!;
  expect(drawing.x).toBeGreaterThanOrEqual(frame.x);
  expect(drawing.x + drawing.width).toBeLessThanOrEqual(frame.x + frame.width);
  for (const button of await page.locator('.actions a').all()) {
    expect((await button.boundingBox())!.height).toBeGreaterThanOrEqual(48);
  }
  await page.setViewportSize(info.project.use.viewport!);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-not-found.png`, fullPage: true });
});
