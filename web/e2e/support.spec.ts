// EP-Site-Shell/ST-07: the Support page, run as `phone` and `desktop`. Screenshots: test-results/shots/<size>-support.png.
import { expect, test } from './fixtures';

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

test('ST07_AC3 the page has no form, input or script of its own', async ({ page }) => {
  await page.goto('/support');
  await expect(page.locator('h1')).toBeVisible();
  const count = await page
    .locator('app-support')
    .evaluate((el) => el.querySelectorAll('form, input, textarea, select, script').length);
  expect(count).toBe(0);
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
