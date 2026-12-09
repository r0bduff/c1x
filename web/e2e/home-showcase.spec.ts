// EP-Model-Viewer/ST-08: the home hero cycles the tote wall's four showcase builds, answered from the recorded responses.
import { expect, test } from './fixtures';
import { swipe } from './helpers';

test.describe.configure({ timeout: 60_000 }); // four builds at 6 s each, with software WebGL in CI

const builds = ['Default', 'Three by four', 'Five wide', 'On the wall'];
const TWO_LINES = 2 * 20 + 2 + 1; // two 20px lines, the 1px border top and bottom, and a pixel of rounding

test('ST08_AC5 the caption changes with each build, fits the screen, and the page has no console errors', async ({
  page,
}) => {
  await page.goto('/');
  const caption = page.locator('.build-caption');
  const viewport = page.viewportSize()!;
  const seen: string[] = [];

  for (const name of builds) {
    // The first needs the plan and the model to load; each later one is 6 s on (the cycle's own timer).
    await expect(caption).toHaveText(new RegExp(`^${name} · `), { timeout: 15_000 });
    seen.push((await caption.textContent())!);

    const box = (await caption.boundingBox())!;
    expect(box.x, `${name}: left edge`).toBeGreaterThanOrEqual(0);
    expect(box.x + box.width, `${name}: right edge`).toBeLessThanOrEqual(viewport.width);
    expect(box.height, `${name}: one or two lines`).toBeLessThanOrEqual(TWO_LINES);
    expect(await page.evaluate(() => document.documentElement.scrollWidth), `${name}: no sideways scroll`).toBe(
      viewport.width,
    );

  }

  // Four different builds, each named, each with the plan's own size text.
  expect(new Set(seen).size).toBe(4);
  expect(seen[0]).toBe('Default · 91 1/2" wide · 20 totes');
  expect(seen[2]).toContain('25 totes');

  // The narrowest phone: the same four captions, set in place, still take one or two lines inside the screen.
  await page.setViewportSize({ width: 360, height: 812 });
  for (const text of seen) {
    await caption.evaluate((el, t) => (el.textContent = t), text);
    const box = (await caption.boundingBox())!;
    expect(box.x + box.width, `360px: ${text}`).toBeLessThanOrEqual(360);
    expect(box.height, `360px: ${text}`).toBeLessThanOrEqual(TWO_LINES);
  }
});

// Not a check: two builds' pictures for the PR (e2e/README.md). Its own test, so a slow screenshot under load
// can't make the caption test above miss a build; it waits for each build by name, and the cycle comes round.
test('screenshot home showcase', async ({ page }, info) => {
  test.setTimeout(120_000);
  await page.goto('/');
  for (const name of ['Default', 'Five wide']) {
    await expect(page.locator('.build-caption')).toHaveText(new RegExp(`^${name} · `), { timeout: 40_000 });
    await page.waitForTimeout(1500); // let the model settle into the new build
    // The cycle can move on while a slow machine takes the picture, so the file is named for what is showing now.
    const shown = (await page.locator('.build-caption').textContent())!.split(' · ')[0];
    await page.locator('.opener').screenshot({
      path: `test-results/shots/${info.project.name}-home-showcase-${shown.toLowerCase().replaceAll(' ', '-')}.png`,
    });
  }
});

test('ST08_AC5 phone: a vertical swipe over the hero scrolls the page', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await page.goto('/');
  await expect(page.locator('.build-caption')).toBeVisible();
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
  const caption = page.locator('.build-caption');
  await expect(caption).toHaveText(/^Default · /);

  await page.waitForTimeout(7000); // longer than one 6 s turn
  await expect(caption).toHaveText(/^Default · /);
  expect(configures, 'only the default build was asked for').toBe(1);
});
