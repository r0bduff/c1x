// EP-Builds-and-Guide/ST-02: the build page's steps, finish line and print rules, at phone (375 x 812, touch) and desktop (1280 x 800).
// The fixtures answer as UAT, with captions and a board layout. Screenshots: test-results/shots/<size>-build-steps.png, -build-finish.png, -build-print.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import build from '../src/testing/fixtures/tote-wall-default.json';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

const steps = build.steps.length;

async function open(page: Page, path = '/tote-wall/build') {
  await page.goto(path);
  await expect(page.locator('app-env-banner')).toBeVisible();
  // The page draws every step's still in one go, which holds it up for over 5 s on a slow runner.
  await expect(page.locator('.step-card').first()).toBeVisible({ timeout: 30_000 });
}

/** Every step's still is taken and kept as an image once its picture is drawn. */
async function stillsDrawn(page: Page) {
  await expect(page.locator('.step-card img.still')).toHaveCount(steps, { timeout: 30_000 });
}

test('ST02_AC1 every step sits in its phase, nothing is wider than the screen and targets are 44 px', async ({ page, isMobile }, info) => {
  await open(page);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(isMobile ? 375 : 1280);
  await expect(page.locator('.phase-chip')).toHaveCount(5);
  await expect(page.locator('.step-card')).toHaveCount(steps);
  await expect(page.locator('.phase')).toHaveCount(5);
  for (const target of ['.phase-chip', '.player .btn', '.step-card a.report', '#finish a']) {
    const heights = await page.locator(target).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().height));
    expect(heights.length, target).toBeGreaterThan(0);
    for (const h of heights) expect(h, target).toBeGreaterThanOrEqual(44);
  }
  // A chip jumps to its phase.
  await page.locator('.phase-chip').nth(2).click();
  await expect(page).toHaveURL(/#phase-3$/);
  await stillsDrawn(page);
  await page.locator('#steps').scrollIntoViewIfNeeded();
  await page.screenshot({ path: `test-results/shots/${info.project.name}-build-steps.png`, fullPage: true });
});

test('ST02_AC2 the two-person step says "2 people" and the check and caution lines show', async ({ page }) => {
  await open(page);
  await expect(page.locator('#step-9 .people')).toHaveText('2 people');
  await expect(page.locator('#step-1 .check')).toContainText('Check:');
  await expect(page.locator('#step-13 .caution')).toContainText('Caution:');
  await expect(page.locator('#step-6 .pill.mono')).toHaveText('Step 1 of 3 in this phase');
});

test('ST02_AC5 print: no site frame, buttons or 3D canvas, and every step prints its still as an image', async ({ page }, info) => {
  await open(page);
  await stillsDrawn(page);
  await page.emulateMedia({ media: 'print' });
  for (const hidden of ['app-env-banner', 'app-site-header', 'app-site-footer', '.top', '.model', '.noprint', '#finish']) {
    for (const el of await page.locator(hidden).all()) await expect(el, hidden).toBeHidden();
  }
  // Each step's picture is an image, and the page address is on the first page.
  for (const img of await page.locator('.step-card img.still').all()) await expect(img).toBeVisible();
  await expect(page.locator('.print-only')).toBeVisible();
  // The cut list starts a page of its own, and a step is kept whole.
  expect(await page.locator('.cut').evaluate((e) => getComputedStyle(e).breakBefore)).toBe('page');
  expect(await page.locator('.step-card').first().evaluate((e) => getComputedStyle(e).breakInside)).toBe('avoid');
  const colour = await page.locator('.build').evaluate((e) => getComputedStyle(e).color);
  expect(colour).toBe('rgb(0, 0, 0)');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-build-print.png`, fullPage: true });
});

test('ST02_AC7 with reduced motion the step stills are images, drawn once', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await open(page);
  await stillsDrawn(page);
  await expect(page.locator('.step-card canvas:visible')).toHaveCount(0);
});

test('ST02_AC4 AC9 the report and photo links are emails to the support address', async ({ page }, info) => {
  await open(page);
  const report = await page.locator('#step-4 a.report').getAttribute('href');
  expect(report).toMatch(/^mailto:support@cutonce\.build\?subject=Tote%20storage%20wall%2C%20step%204/);
  const photo = await page.getByRole('link', { name: 'Built it? Send a photo' }).getAttribute('href');
  expect(photo).toMatch(/^mailto:support@cutonce\.build\?subject=.*%2C%20my%20build&body=/);
  expect(decodeURIComponent(photo!)).toContain('/tote-wall/build');
  await page.locator('#finish').scrollIntoViewIfNeeded();
  await page.screenshot({ path: `test-results/shots/${info.project.name}-build-finish.png` });
});

test('ST02_AC6 the finish line words are tagged Sample on UAT', async ({ page }) => {
  await open(page);
  await expect(page.locator('#finish .draft [role="note"]').first()).toHaveText('Sample');
});
