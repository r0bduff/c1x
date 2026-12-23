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

test('CR11_AC3 layout: phone stacks story, photo, questions; desktop has the photo beside the story, questions full width below', async ({ page }) => {
  await page.goto('/about');
  await expect(page.locator('h1')).toBeVisible();
  const box = async (sel: string) => (await page.locator(sel).boundingBox())!;
  const [story, photo, questions] = [await box('.story-block'), await box('.photo'), await box('.questions')];
  const label = page.locator('.photo-label');
  await expect(label).toHaveText('The first tote wall');
  expect(Math.abs(photo.width / photo.height - 4 / 3)).toBeLessThan(0.02);
  if (page.viewportSize()!.width < 900) {
    expect(photo.y).toBeGreaterThanOrEqual(story.y + story.height);
    expect(questions.y).toBeGreaterThanOrEqual(photo.y + photo.height);
  } else {
    expect(photo.x).toBeGreaterThanOrEqual(story.x + story.width);
    expect(Math.abs(photo.y - story.y)).toBeLessThan(photo.height); // the same row
    expect(questions.y).toBeGreaterThanOrEqual(Math.max(story.y + story.height, photo.y + photo.height));
    expect(Math.abs(questions.x - story.x)).toBeLessThan(1);
    expect(Math.abs(questions.x + questions.width - (photo.x + photo.width))).toBeLessThan(1);
  }
  const width = page.viewportSize()!.width;
  expect(await page.evaluate((w) => Math.max(0, document.documentElement.scrollWidth - w), width)).toBe(0);
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-about.png`, fullPage: true });
});

test('ST02_AC6 holds at 360 px wide', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await page.goto('/about');
  await expect(page.locator('h1')).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);
});
