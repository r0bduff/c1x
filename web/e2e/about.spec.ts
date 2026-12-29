// EP-Home-and-About/ST-02: the About page, run as `phone` and `desktop`. Screenshots: test-results/shots/<size>-about.png.
import { expect, test } from './fixtures';

test('ST02_AC1 tab title, one h1 "About", Robert\'s story and sign-off', async ({ page }) => {
  await page.goto('/about');
  await expect(page).toHaveTitle('About · Cut Once');
  await expect(page.locator('h1')).toHaveCount(1);
  await expect(page.locator('h1')).toHaveText('About');
  await expect(page.locator('main')).not.toContainText('Measure twice');
  await expect(page.locator('.story.lead')).toContainText('C1X started with one wall of tote shelving');
  await expect(page.locator('.sign-off')).toHaveText(/Thanks,\s*Robert/);
  await expect(page.locator('main')).not.toContainText('— Robert');
  await expect(page.locator('.story a')).toHaveAttribute('href', 'mailto:robert@cutonce.build');
  await expect(page.locator('app-site-header [aria-current="page"]')).toHaveText('About');
});

test('ST02_AC4 the support address is a mailto link at least 44 px tall', async ({ page }) => {
  await page.goto('/about');
  const link = page.locator('main a[href="mailto:support@cutonce.build"]');
  await expect(link).toHaveText('support@cutonce.build');
  expect((await link.boundingBox())!.height).toBeGreaterThanOrEqual(44);
});

test('ST02_AC5 headings are h1 then h2, and no placeholder text', async ({ page }) => {
  await page.goto('/about');
  await expect(page.locator('main h1, main h2, main h3')).toHaveText(['About', 'Questions or a plan idea?']);
  expect(await page.locator('main h1, main h2, main h3').evaluateAll((h) => h.map((e) => e.tagName))).toEqual(['H1', 'H2']);
  await expect(page.locator('main')).not.toContainText('[Your tip link]');
});

test('HA_D20 the wall is drawn beside the words, where it stays, or above them on a phone', async ({ page, isMobile }) => {
  await page.goto('/about');
  const wall = page.locator('.wall');
  await expect(wall.locator('canvas')).toBeVisible();
  await expect(wall.locator('figcaption')).toHaveText('The first tote wall model');
  const box = async (sel: string) => (await page.locator(sel).boundingBox())!;
  const [drawing, words] = [await box('.wall'), await box('.words')];
  if (isMobile) expect(words.y).toBeGreaterThanOrEqual(drawing.y + drawing.height);
  else expect(drawing.x).toBeGreaterThanOrEqual(words.x + words.width - 1);

  await page.locator('.story').nth(2).evaluate((p) => p.scrollIntoView({ block: 'center', behavior: 'instant' }));
  if (!isMobile) await expect(wall).toBeInViewport({ ratio: 0.7 });
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-about.png` });
});

test('HA_D20 without 3D About shows a picture of the wall', async ({ page }) => {
  await page.addInitScript(() => {
    const getContext = HTMLCanvasElement.prototype.getContext;
    HTMLCanvasElement.prototype.getContext = function (type: string, ...rest: never[]) {
      return /webgl/.test(type) ? null : (getContext as (...a: unknown[]) => unknown).call(this, type, ...rest);
    } as typeof getContext;
  });
  await page.goto('/about');
  await expect(page.getByRole('img', { name: 'Ink drawing of the first tote wall' })).toBeVisible();
});

test('ST02_AC6 holds at 360 px wide', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await page.goto('/about');
  await expect(page.locator('h1')).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);
});
