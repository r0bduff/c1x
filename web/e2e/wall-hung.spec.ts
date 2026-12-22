// EP-Builds-and-Guide/ST-10: wall-hung plans, at phone (375 x 812, touch) and desktop (1280 x 800).
// No wall-hung plan is recorded, so the tote wall's answers are marked as one here. Screenshots: test-results/shots/<size>-wall-hung-*.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import detail from '../src/testing/fixtures/tote-wall-plan.json';
import build from '../src/testing/fixtures/tote-wall-default.json';

const notice = "Check that your wall, studs and fasteners can hold this build and everything you put on it. C1X doesn't rate or promise how much any build holds.";

async function wallHung(page: Page) {
  await page.route('**/api/v1/plans/tote-wall', (route) => route.fulfill({ json: { ...detail, wallHung: true, wallHungNotice: notice } }));
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ json: { ...build, steps: build.steps.map((s) => ({ ...s, anchor: s.number === 7 })) } }),
  );
}

const sideways = (page: Page) => page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);

test('ST10_AC4 the plan page shows the notice', async ({ page }, info) => {
  await wallHung(page);
  await page.goto('/tote-wall');
  await expect(page.locator('.wall-notice')).toHaveText(notice);
  expect(await sideways(page)).toBeLessThanOrEqual(0);
  await page.locator('.wall-notice').scrollIntoViewIfNeeded();
  await page.screenshot({ path: `test-results/shots/${info.project.name}-wall-hung-plan.png` });
});

test('ST10_AC1 ST10_AC4 the build page shows the badge, the 44 px tick and the notice, and prints the box empty', async ({ page }, info) => {
  await wallHung(page);
  await page.goto('/tote-wall/build');
  const card = page.locator('#step-7');
  await expect(card.locator('.anchor-badge')).toHaveText('Into the studs');
  await expect(page.locator('.wall-notice')).toHaveText(notice);
  expect((await card.locator('.anchor-tick').boundingBox())!.height).toBeGreaterThanOrEqual(44);
  await card.getByRole('checkbox').check();
  expect(await sideways(page)).toBeLessThanOrEqual(0);
  await card.screenshot({ path: `test-results/shots/${info.project.name}-wall-hung-build-step.png` });
  await page.emulateMedia({ media: 'print' });
  await expect(card.locator('.anchor-badge')).toBeVisible();
  await expect(card.getByRole('checkbox')).toBeVisible();
  await expect(card.getByRole('checkbox')).toHaveCSS('appearance', 'none');
});

test('ST10_AC2 the player holds Next on the anchoring step until its box is ticked', async ({ page }, info) => {
  await wallHung(page);
  await page.goto('/tote-wall/build/steps');
  await expect(page.locator('.player')).toBeVisible();
  for (let i = 0; i < 6; i++) await page.keyboard.press('ArrowRight');
  await expect(page.locator('.anchor-badge')).toHaveText('Into the studs');
  await expect(page.locator('.card .wall-notice')).toHaveText(notice);
  const next = page.locator('.nav .btn-orange');
  await expect(next).toBeDisabled();
  expect((await page.locator('.anchor-tick').boundingBox())!.height).toBeGreaterThanOrEqual(44);
  expect(await sideways(page)).toBeLessThanOrEqual(0);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-wall-hung-player.png`, fullPage: true });
  await page.getByRole('checkbox', { name: "I checked it's in the studs" }).check();
  await expect(next).toBeEnabled();
  await next.click();
  await expect(page.locator('h1')).toHaveText(build.steps[7].title);
});
