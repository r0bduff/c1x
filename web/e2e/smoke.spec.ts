// EP-Model-Viewer/ST-05: first checks of every page, run once as `phone` and once as `desktop`.
import { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';

const routes = ['/', '/tote-wall', '/tote-wall/build/save'];

async function open(page: Page, path: string): Promise<void> {
  await page.goto(path);
  await expect(page.locator('h1')).toBeVisible();
  await expect(page.locator('app-env-banner')).toBeVisible(); // health has answered; layout is settled
  // Home's handle only exists once the plan and its build have answered.
  if (path === '/') await expect(page.getByRole('slider', { name: 'Bays' })).toBeVisible();
}

/** How far the page is wider than the screen, in px. 0 = no sideways scroll. */
const sidewaysScroll = (page: Page) =>
  page.evaluate(
    (width) => Math.max(0, document.documentElement.scrollWidth - width),
    page.viewportSize()!.width,
  );

/** Visible buttons and links smaller than 44 × 44 px. */
const smallTargets = (within: Page | Locator) =>
  within.locator('a[href], button').evaluateAll((all) =>
    all
      .filter((el) => el.checkVisibility())
      .map((el) => ({ el, box: el.getBoundingClientRect() }))
      .filter(({ box }) => box.width < 43.5 || box.height < 43.5)
      .map(
        ({ el, box }) =>
          `${el.getAttribute('aria-label') ?? el.textContent?.trim()}: ${box.width} × ${box.height}`,
      ),
  );

for (const path of routes) {
  test.describe(path, () => {
    test('ST05_AC2 loads with no console errors', async ({ page }) => {
      await open(page, path); // fixtures.ts fails the test on any console error
    });

    test('ST05_AC2 header shows the phone menu on a phone, the pill bar on desktop', async ({
      page,
      isMobile,
    }) => {
      await open(page, path);
      const header = page.locator('app-site-header header');
      await expect(header.getByRole('button', { name: 'Menu' })).toBeVisible({ visible: isMobile });
      await expect(header.getByRole('navigation', { name: 'Main' })).toBeVisible({
        visible: !isMobile,
      });
    });

    test('ST05_AC2 no sideways scroll at 375 and 360', async ({ page, isMobile }) => {
      test.skip(!isMobile, 'phone only');
      for (const width of [375, 360]) {
        await page.setViewportSize({ width, height: 812 });
        await open(page, path);
        expect(await sidewaysScroll(page), `extra width at ${width}`).toBe(0);
      }
    });

    test('ST05_AC2 every button and link is at least 44 × 44', async ({ page, isMobile }) => {
      test.skip(!isMobile, 'phone only');
      await open(page, path);
      expect(await smallTargets(page)).toEqual([]);
    });
  });
}

test('ST05_AC2 phone menu: every button and link is at least 44 × 44', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await open(page, '/');
  await page.getByRole('button', { name: 'Menu' }).tap();
  const menu = page.locator('#site-menu'); // opens under the header bar (EP-Site-Shell/ST-03)
  await expect(menu).toBeVisible();
  expect(await smallTargets(menu)).toEqual([]);
});

test('ST05_AC2 home on a phone: words, model and caption stack without overlapping', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  await open(page, '/');
  const [words, model, under] = await Promise.all(
    ['.opener-text', '.stage', '.under'].map(async (s) => (await page.locator(s).boundingBox())!),
  );
  expect(model.y).toBeGreaterThanOrEqual(words.y + words.height);
  expect(under.y).toBeGreaterThanOrEqual(model.y + model.height);
});

test('ST05_AC3 a 500px wide element fails the sideways-scroll check', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  await open(page, '/support');
  await page.evaluate(() => {
    const wide = document.createElement('div');
    wide.style.cssText = 'min-width: 500px; height: 10px'; // min-width: a flex row can't shrink it
    document.querySelector('main')!.append(wide);
  });
  expect(await sidewaysScroll(page)).toBeGreaterThan(0);
});

test('ST05_AC4 the test browser has no network', async ({ browser }) => {
  const page = await browser.newPage(); // none of the fixtures' answers, so this would really go out
  await expect(page.goto('https://example.com/')).rejects.toThrow('ERR_NAME_NOT_RESOLVED');
  await page.close();
});
