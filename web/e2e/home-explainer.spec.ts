// EP-Home-and-About/ST-05: "How it works" and the Plan / Build band in a real browser, at both sizes. (Texts, rows and
// FIG_01's labels from the engine's text: home.spec.ts beside the page.)
import { expect, test } from './fixtures';

const phone = (page: { viewportSize(): { width: number } | null }) => (page.viewportSize()?.width ?? 1280) < 900;

test('ST05_AC7 Plan and Build lay out for the screen, the figures fit, targets are big enough and nothing scrolls sideways', async ({
  page,
}, info) => {
  await page.goto('/');
  const band = page.locator('app-home-explainer .band');
  await band.scrollIntoViewIfNeeded();
  await expect(page.locator('.half.plan svg').first()).toBeVisible();
  await expect(page.locator('.half.build app-cut-diagram svg').first()).toBeVisible();

  const box = async (selector: string) => (await page.locator(selector).first().boundingBox())!;
  const planText = await box('.half.plan .half-text');
  const planFig = await box('.half.plan .half-fig');
  const buildText = await box('.half.build .half-text');
  const buildFig = await box('.half.build .half-fig');

  if (phone(page)) {
    // Each half reads text, then its figure, in one column.
    expect(planFig.y).toBeGreaterThanOrEqual(planText.y + planText.height - 1);
    expect(buildFig.y).toBeGreaterThanOrEqual(buildText.y + buildText.height - 1);
    expect(Math.abs(planFig.x - planText.x)).toBeLessThan(2);
  } else {
    // Plan: text left, figure right. Build: figure left, text right.
    expect(planFig.x).toBeGreaterThan(planText.x + planText.width - 1);
    expect(buildFig.x + buildFig.width).toBeLessThanOrEqual(buildText.x + 1);
  }

  // No sideways scroll (360 as well as the project's own width), and the figures stay inside the page.
  for (const width of [360, page.viewportSize()!.width]) {
    await page.setViewportSize({ width, height: 812 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
    for (const fig of ['.half.plan app-figure-frame', '.half.build app-figure-frame']) {
      const b = await box(fig);
      expect(b.x + b.width).toBeLessThanOrEqual(width + 1);
    }
  }

  expect((await box('.half.plan .btn')).height).toBeGreaterThanOrEqual(44);
  await expect(page.locator('.half.plan .btn')).toHaveAttribute('href', '/plans');

  await band.screenshot({ path: `test-results/shots/${info.project.name}-home-plan-build.png` });
});

test('ST05_AC2 FIG_01 draws the default wall with the engine\'s width and height', async ({ page }) => {
  await page.goto('/');
  const fig = page.locator('.half.plan app-figure-frame');
  await fig.scrollIntoViewIfNeeded();
  await expect(fig.locator('svg')).toBeVisible();
  await expect(fig.locator('svg text', { hasText: '91 1/2"' })).toHaveCount(1);
  await expect(fig.locator('svg text', { hasText: '84 1/2"' })).toHaveCount(1);
  await expect(fig.locator('figcaption')).toHaveText('FIG_01 · overall elevation · redraws as you adjust');
});

test('ST05_AC4 a build that fails shows the quiet message in FIG_01 and FIG_02', async ({ page }) => {
  // The engine answers but with no model (an invalid build), which the page treats as a build it can't draw.
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ json: { outcome: 'invalid', parts: [], extent: null } }),
  );
  await page.goto('/');

  await expect(page.locator('.half.plan app-figure-frame')).toContainText('The drawing is taking a break.');
  await expect(page.locator('.half.build app-figure-frame')).toContainText('The drawing is taking a break.');
});

test('ST11_AC3 FIG_02 draws the default wall\'s boards from the response', async ({ page }, info) => {
  await page.goto('/');
  const fig = page.locator('.half.build app-figure-frame');
  await fig.scrollIntoViewIfNeeded();
  await expect(fig.locator('app-cut-diagram text', { hasText: 'A · 81 1/2"' }).first()).toBeAttached();
  await expect(fig.locator('.head', { hasText: 'Rail' }).first()).toContainText('× ');
  await fig.screenshot({ path: `test-results/shots/${info.project.name}-home-fig02.png` });
});

test('ST05_AC5 no element on the explainer says Soon', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('app-home-explainer dl .row')).toHaveCount(10);
  await expect(page.locator('app-home-explainer')).not.toContainText(/soon/i);
});

test('ST05_AC6 the Build half has no link or button and FIG_02 has the exact caption', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('.half.build a, .half.build button')).toHaveCount(0);
  await expect(page.locator('.half.build figcaption')).toHaveText('FIG_02 · cutting diagram · red dashes are your cuts');
});
