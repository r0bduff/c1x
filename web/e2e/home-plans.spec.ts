// EP-Home-and-About/ST-06: Home's plans section and About teaser, run as `phone` and `desktop`. Screenshots: test-results/shots/<size>-home-plans.png.
import { expect, test } from './fixtures';

test('ST06_AC1/AC2 plans section, About teaser and coffee card read as designed', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('#projects h2')).toHaveText('Projects to build with C1X');
  await expect(page.locator('#projects a[href="/plans"]')).toHaveText('All plans →');
  await expect(page.locator('#projects app-plan-card')).toHaveCount(1);
  await expect(page.locator('#projects app-plan-card')).toContainText('Free');
  await expect(page.locator('#about-c1x h2')).toHaveText('About');
  await expect(page.locator('#about-c1x .sign-off')).toHaveText('— Robert');
  await expect(page.locator('#about-c1x a[href="/about"]')).toHaveText('More about C1X →');
  await expect(page.locator('#about-c1x a[href="/about#coffee"]')).toHaveText('Buy me a coffee');
});

test('ST06_AC3 nothing retired is left on Home', async ({ page }) => {
  await page.goto('/');
  await expect(page.locator('#about-c1x')).toBeVisible();
  await expect(page.locator('main, app-home').first()).not.toContainText(/Built with C1X|Be the first|What you take to the shop|Measure twice/);
  await expect(page.locator('app-home a[href^="/share"]')).toHaveCount(0);
});

test('ST06_AC5 the default build is asked for once across the opener and the cards', async ({ page }) => {
  let configures = 0;
  // The default build is the call with no inputs; the hero's showcase asks for the other presets (ST-08).
  page.on('request', (r) => r.url().endsWith('/configure') && !r.postDataJSON()?.inputs && configures++);
  await page.goto('/');
  await page.locator('#projects app-plan-card canvas').scrollIntoViewIfNeeded(); // drawn once on screen
  await expect(page.locator('#projects app-plan-card canvas[data-ready]')).toHaveCount(1); // a still keeps its canvas hidden
  expect(configures).toBe(1);
});

test('ST06_AC6 layout, no sideways scroll, 44 px targets', async ({ page, isMobile }, info) => {
  await page.goto('/');
  await page.locator('#about-c1x').scrollIntoViewIfNeeded();
  const width = page.viewportSize()!.width;
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width);
  const story = (await page.locator('.about-story').boundingBox())!;
  const coffee = (await page.locator('.coffee-slot').boundingBox())!;
  if (isMobile) expect(coffee.y).toBeGreaterThanOrEqual(story.y + story.height);
  for (const link of ['#projects a[href="/plans"]', '#about-c1x a[href="/about"]', '#about-c1x a[href="/about#coffee"]']) {
    expect((await page.locator(link).boundingBox())!.height).toBeGreaterThanOrEqual(44);
  }
  await page.locator('#projects').screenshot({ path: `test-results/shots/${info.project.name}-home-plans.png` });
});
