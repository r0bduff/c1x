// EP-Site-Shell/CR-13: draft sections and draft pages (UAT only) and garage mode, in the built app at both sizes.
// /draft-test is a draft page holding one draft section with no live value and one with a live value.
// Screenshots: test-results/shots/<size>-drafts.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';

/** Answers the health call as this environment; `gate` holds the answer back until it is resolved. */
async function health(page: Page, environment: string, gate?: Promise<void>) {
  await page.route('**/api/v1/health', async (route) => {
    await gate;
    await route.fulfill({ json: { status: 'ok', environment, version: '0.5.0', commit: 'abc1234', builtAt: '2026-12-15T00:00:00Z' } });
  });
}

test('CR13_AC4_UAT_draws_the_sample_with_a_Sample_tag', async ({ page }, info) => {
  await health(page, 'UAT');
  await page.goto('/draft-test');
  const section = page.locator('#sample-section');
  await expect(section).toContainText('Sample words');
  const tag = page.getByRole('note', { name: 'Sample data' });
  await expect(tag).toHaveText('Sample');
  await expect(page.locator('#live-section')).toContainText('Live words'); // AC5: the live value, no tag
  await expect(tag).toHaveCount(1);
  // CR-13 req 6: the tag sits above the heading, never over it, and the page doesn't scroll sideways
  const t = (await tag.boundingBox())!;
  const h = (await section.locator('h2').boundingBox())!;
  expect(t.y + t.height).toBeLessThanOrEqual(h.y);
  expect(t.x + t.width).toBeLessThanOrEqual(page.viewportSize()!.width);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-drafts.png`, fullPage: true });
});

test('CR13_AC3_AC7_production_draws_nothing_and_the_draft_route_is_a_404', async ({ page }) => {
  await health(page, 'Production');
  await page.goto('/draft-test');
  await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
  await expect(page.locator('app-draft-section')).toHaveCount(0);
});

test('CR13_AC6_AC7_until_health_answers_nothing_is_drawn_then_the_draft_page_shows_in_UAT', async ({ page }) => {
  let answer!: () => void;
  await health(page, 'UAT', new Promise<void>((resolve) => (answer = resolve)));
  await page.goto('/draft-test');
  await page.waitForTimeout(300);
  await expect(page.locator('app-draft-section')).toHaveCount(0); // not matched yet: no draft flashes
  await expect(page.locator('h1')).toHaveCount(0);
  answer();
  await expect(page.locator('#sample-section')).toBeVisible(); // a deep link in UAT isn't turned away
});

test('CR13_AC2_garage_mode_uses_the_garage_colours', async ({ page }) => {
  await health(page, 'UAT');
  await page.goto('/draft-test');
  await expect(page.locator('#sample-section')).toBeVisible();
  const colours = () =>
    page.evaluate(() => ({
      background: getComputedStyle(document.body).backgroundColor,
      text: getComputedStyle(document.body).color,
    }));
  expect(await colours()).toEqual({ background: 'rgb(251, 251, 248)', text: 'rgb(0, 0, 0)' });
  await page.evaluate(() => document.documentElement.setAttribute('data-theme', 'dark'));
  expect(await colours()).toEqual({ background: 'rgb(35, 35, 37)', text: 'rgb(251, 251, 248)' });
});
