// EP-Model-Viewer/ST-08 and CR-15: the home hero cycles the tote wall's four showcase builds, answered from the
// recorded responses, with no caption naming them.
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { swipe } from './helpers';

test.describe.configure({ timeout: 60_000 }); // four builds at 6 s each, with software WebGL in CI

/** Each showcase build's name and the overall size its recorded response gives (width, height, depth). */
const builds = (
  [
    ['Default', 'default'],
    ['Three by four', '3x4'],
    ['Five wide', '5x5'],
    ['On the wall', 'on-the-wall'],
  ] as const
).map(([name, file]) => {
  const { extent } = JSON.parse(
    readFileSync(join(__dirname, `../src/testing/fixtures/tote-wall-${file}.json`), 'utf8'),
  );
  return { name, size: [extent.widthText, extent.heightText, extent.depthText] as string[] };
});

/**
 * Waits until the model in the hero is this build. The viewer's size labels (only the width shows on the home page)
 * read the extent it was handed, and no two showcase builds share all three sizes.
 */
const showing = (page: Page, build: (typeof builds)[number], timeout = 15_000) =>
  expect(page.locator('.stage .dimension')).toHaveText(build.size, { timeout });

test('CR15_AC2 the model changes with each build, no caption names it, and the page has no console errors', async ({
  page,
}) => {
  expect(new Set(builds.map((b) => b.size.join())).size, 'the four builds can be told apart').toBe(4);
  await page.goto('/');

  for (const build of builds) {
    // The first needs the plan and the model to load; each later one is 6 s on (the cycle's own timer).
    await showing(page, build);
    // CR15_AC1: no per-build caption, at this size, while it cycles.
    await expect(page.locator('.build-caption')).toHaveCount(0);
    await expect(page.locator('.opener')).not.toContainText(build.name);
  }
  // CR15_AC3 in the browser: the plan switcher's own caption is still there.
  await expect(page.locator('.switcher .caption')).toHaveText('01 / 03 · Tote storage wall');
});

// Not a check: two builds' pictures for the PR (e2e/README.md). Its own test, so a slow screenshot under load
// can't make the test above miss a build; it waits for each build by size, and the cycle comes round.
test('screenshot home showcase', async ({ page }, info) => {
  test.setTimeout(120_000);
  await page.goto('/');
  for (const build of [builds[0], builds[2]]) {
    await showing(page, build, 40_000);
    await page.waitForTimeout(1500); // let the model settle into the new build
    await page.locator('.opener').screenshot({
      path: `test-results/shots/${info.project.name}-home-showcase-${build.name.toLowerCase().replaceAll(' ', '-')}.png`,
    });
  }
});

test('ST08_AC5 phone: a vertical swipe over the hero scrolls the page', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await page.goto('/');
  await showing(page, builds[0]);
  await page.locator('.stage').scrollIntoViewIfNeeded();
  const from = await page.evaluate(() => scrollY);
  const stage = (await page.locator('.stage').boundingBox())!;
  const x = stage.x + stage.width / 2;

  await swipe(page, { x, y: stage.y + stage.height * 0.8 }, { x, y: stage.y + stage.height * 0.1 });

  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(from);
});

test('ST08_AC4 reduced motion: the first build stays, nothing changes', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  let configures = 0;
  page.on('request', (r) => r.url().endsWith('/configure') && configures++);
  await page.goto('/');
  await showing(page, builds[0]);

  await page.waitForTimeout(7000); // longer than one 6 s turn
  await showing(page, builds[0]);
  expect(configures, 'only the default build was asked for').toBe(1);
});
