// EP-Site-Shell/ST-09, ST-17 Req 11: with no paid plan listed (the recorded list is the tote wall only), /share is the
// 404 page. Run at phone and desktop size.
import { expect, test } from './fixtures';

test('ST09_AC1_share_shows_the_404_page_and_keeps_its_address', async ({ page }) => {
  await page.goto('/share');
  await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
  expect(new URL(page.url()).pathname).toBe('/share');
});

test('ST09_AC4_no_header_or_footer_link_goes_to_share', async ({ page, isMobile }) => {
  await page.goto('/');
  if (isMobile) await page.getByRole('button', { name: /menu/i }).click(); // the phone menu lists its links too
  await expect(page.locator('app-site-header a[href^="/share"], footer.site-footer a[href^="/share"]')).toHaveCount(0);
});
