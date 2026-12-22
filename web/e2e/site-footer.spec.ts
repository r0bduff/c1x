// EP-Site-Shell/ST-05: the site footer in the built app, at phone and desktop size.
// Screenshots: test-results/shots/<size>-site-footer.png.
import { expect, test } from './fixtures';

test('ST05_AC1 the footer shows the brand block, four columns in order, and the bottom line', async ({ page, isMobile }) => {
  await page.goto('/about');
  const footer = page.locator('footer.site-footer');
  await footer.scrollIntoViewIfNeeded();
  await expect(footer.locator('.brand-logo img')).toHaveAttribute('alt', 'C1X');
  await expect(footer.getByRole('link', { name: 'Buy me a coffee' })).toBeVisible();
  const labels = footer.locator('.col h2');
  await expect(labels).toHaveText(['Plans', 'Site', 'Help', 'Legal']);

  const box = async (selector: string) => (await footer.locator(selector).first().boundingBox())!;
  const [brand, plans, legal, bottom] = [
    await box('.brand'),
    await box('.col'),
    await box('.col:last-child'),
    await box('.bottom'),
  ];
  expect(bottom.y).toBeGreaterThan(legal.y + legal.height - 1);
  if (isMobile) {
    // One column: each block starts below the one before.
    expect(plans.y).toBeGreaterThanOrEqual(brand.y + brand.height);
    expect(legal.y).toBeGreaterThan(plans.y);
  } else {
    // Brand block about twice a link column, then the columns left to right on one row.
    expect(brand.width / plans.width).toBeGreaterThan(1.7);
    expect(brand.width / plans.width).toBeLessThan(2.3);
    expect(legal.x).toBeGreaterThan(plans.x);
    expect(Math.abs(legal.y - plans.y)).toBeLessThan(2);
    expect(plans.x).toBeGreaterThan(brand.x + brand.width - 1);
  }
  await expect(footer.locator('.bottom')).toContainText('© 2026 C1X · Cut Once');
  await expect(footer.locator('.bottom')).toContainText('Build safely: check every measurement and anchor tall builds.');
  await expect(footer.locator('.bottom').getByRole('link', { name: 'Safety notes' })).toHaveAttribute('href', '/legal#safety');
});

test('ST05_AC2 the recorded plan list shows as a link, in the API order, with All plans', async ({ page }) => {
  await page.goto('/about');
  const links = page.locator('footer.site-footer .col').first().locator('li');
  await expect(links).toHaveText(['Tote storage wall', 'All plans →']);
  await expect(links.first().locator('a')).toHaveAttribute('href', '/tote-wall');
});

test('ST05_AC3 the footer links go to their pages', async ({ page }) => {
  await page.goto('/about');
  const footer = page.locator('footer.site-footer');
  await expect(footer.getByRole('link', { name: 'support@cutonce.build' })).toHaveAttribute('href', 'mailto:support@cutonce.build');
  await footer.getByRole('link', { name: 'Terms' }).click();
  await expect(page).toHaveURL(/\/legal#terms$/);
  await footer.getByRole('link', { name: 'Support', exact: true }).click();
  await expect(page).toHaveURL(/\/support$/);
});

test('ST05_AC5 links are tall enough, nothing scrolls sideways, and it fits', async ({ page, isMobile }, info) => {
  await page.goto('/about');
  const footer = page.locator('footer.site-footer');
  await footer.scrollIntoViewIfNeeded();
  const min = isMobile ? 44 : 36;
  // The phone rule covers every footer link; on desktop the 36 px rule is for the column links.
  for (const link of await footer.locator(isMobile ? 'a' : '.col a').all()) {
    const height = (await link.boundingBox())!.height;
    expect(height, await link.innerText()).toBeGreaterThanOrEqual(min - 0.5);
  }
  if (isMobile) await page.setViewportSize({ width: 360, height: 812 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.setViewportSize(info.project.use.viewport!);
  await footer.screenshot({ path: `test-results/shots/${info.project.name}-site-footer.png` });
});

test('ST05_AC6 the footer has no "Show us your build"', async ({ page }) => {
  await page.goto('/about');
  await expect(page.locator('footer.site-footer')).not.toContainText(/show us your build/i);
});

test('CR15_AC1 the footer discloses AI help and fits a narrow phone', async ({ page, isMobile }, info) => {
  await page.goto('/about');
  const footer = page.locator('footer.site-footer');
  const notice = footer.locator('.bottom p').filter({ hasText: 'Designed by our team' });
  const link = notice.getByRole('link', { name: 'How we use AI', exact: true });
  await expect(notice).toHaveText('Designed by our team, built and maintained with the help of AI. How we use AI');
  await expect(link).toHaveAttribute('href', '/legal#ai');
  await link.scrollIntoViewIfNeeded();
  await expect(notice).toBeInViewport({ ratio: 1 });
  await footer.screenshot({ path: `test-results/shots/${info.project.name}-cr15-footer.png` });

  if (isMobile) {
    await page.setViewportSize({ width: 360, height: 812 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);
  }
});

test('CR15_AC2 the footer keeps the safety wording and link', async ({ page }) => {
  await page.goto('/about');
  const safety = page.locator('footer.site-footer .bottom .safety');
  await expect(safety).toHaveText('Build safely: check every measurement and anchor tall builds. Safety notes');
  await expect(safety.getByRole('link', { name: 'Safety notes', exact: true })).toHaveAttribute('href', '/legal#safety');
});
