// EP-Site-Shell/ST-06: the Legal page, at phone (375×812, touch) and desktop (1280×800).
// Screenshots: test-results/shots/<size>-legal.png (top) and <size>-legal-privacy.png (/legal#privacy).
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';

const open = async (page: Page, hash = '') => {
  await page.goto(`/legal${hash}`);
  await expect(page.locator('h1')).toHaveText('Legal');
};

test('ST06_AC1 the eyebrow, heading, date, three pills and three sections in order', async ({ page }) => {
  await open(page);
  await expect(page).toHaveTitle('Legal · C1X');
  await expect(page.locator('.eyebrow')).toHaveText('The fine print');
  await expect(page.locator('.text-page-meta')).toHaveText(/^Effective \w+ \d{1,2}, \d{4}$/);
  await expect(page.locator('.jump-pill')).toHaveText(['Safety', 'Terms', 'Privacy']);
  await expect(page.locator('main h2')).toHaveText(['Safety', 'Terms of use', 'Privacy']);
  await expect(page.locator('main section')).toHaveCount(3);
  for (const id of ['safety', 'terms', 'privacy']) {
    await expect(page.locator(`section#${id}`)).toHaveAttribute('aria-labelledby', `${id}-h`);
    await expect(page.locator(`section#${id} p`).first()).toBeVisible();
  }
  await expect(page.locator('section#privacy')).toContainText('A share link only holds your plan’s settings');
  await expect(page.locator('section#privacy')).toContainText('Server logs are kept for 60 days.');
  await expect(page.locator('section#privacy')).not.toContainText('saved designs');
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-legal.png`, fullPage: true });
});

test('CR12_AC1 the Analytics and cookies paragraph names the stats and heat maps; AC2 no "no analytics" anywhere', async ({ page, isMobile }) => {
  if (isMobile) await page.setViewportSize({ width: 360, height: 812 });
  await open(page, '#privacy');
  const text = "I count visits with Umami, which runs on my own server at stats.cutonce.build. It sets no cookies and doesn't follow you to other sites. It also makes heat maps of where people click and scroll on a page, so I can find what's confusing and fix it. It doesn't record visits or what you type. C1X uses no advertising cookies.";
  await expect(page.locator('#privacy h3', { hasText: 'Analytics and cookies' }).locator('+ p')).toHaveText(text);
  expect((await page.locator('main').innerText()).toLowerCase()).not.toContain('no analytics');
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
});

/** The heading is inside the window and the thing at its centre point is the heading (nothing covers it). */
async function headingUncovered(page: Page, id: string) {
  const heading = page.locator(`#${id}-h`);
  await expect(heading).toBeInViewport({ ratio: 1 });
  const box = (await heading.boundingBox())!;
  const covered = await heading.evaluate(
    (el, p) => document.elementFromPoint(p.x, p.y) !== el,
    { x: box.x + box.width / 2, y: box.y + box.height / 2 },
  );
  expect(covered, 'something covers the heading').toBe(false);
  const banner = await page.locator('app-env-banner').boundingBox();
  if (banner) expect(box.y).toBeGreaterThanOrEqual(banner.y + banner.height);
}

test('ST06_AC2 /legal#terms lands on the Terms heading, and a pill takes you to Privacy', async ({ page }) => {
  await open(page, '#terms');
  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(0);
  await headingUncovered(page, 'terms');

  await page.evaluate(() => scrollTo(0, 0));
  await page.locator('.jump-pill', { hasText: 'Privacy' }).click();
  await expect.poll(() => page.evaluate(() => location.hash)).toBe('#privacy');
  expect(new URL(page.url()).pathname).toBe('/legal'); // the pill stays on the page
  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(0);
  await headingUncovered(page, 'privacy');
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-legal-privacy.png` });
});

test('ST06_AC3 no square brackets, and "Effective" is followed by a date', async ({ page }) => {
  await open(page);
  const text = await page.locator('main').innerText();
  expect(text).not.toMatch(/[[\]]/);
  expect(text).toMatch(/Effective [A-Z][a-z]+ \d{1,2}, 20\d\d/);
});

test('ST06_AC4 support@cutonce.build is a mailto link', async ({ page }) => {
  await open(page);
  const link = page.locator('main').getByRole('link', { name: 'support@cutonce.build' });
  await expect(link).toHaveAttribute('href', 'mailto:support@cutonce.build');
  // Every address written in the text is a link.
  const text = await page.locator('main').innerText();
  expect(text.match(/\S+@\S+/g)?.length ?? 0).toBe(await page.locator('main a[href^="mailto:"]').count());
});

test('ST06_AC5 one column, no sideways scroll at 360 px, pills 40 px tall with a 44 px touch area', async ({
  page,
  isMobile,
}) => {
  if (isMobile) await page.setViewportSize({ width: 360, height: 812 });
  await open(page);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);

  const main = (await page.locator('main').boundingBox())!;
  if (isMobile) {
    expect(await page.locator('main').evaluate((el) => parseFloat(getComputedStyle(el).paddingLeft))).toBe(16);
  } else {
    expect(main.width).toBeLessThanOrEqual(760);
  }
  // One column: every section is as wide as the reading column and none sits beside another.
  const sections = await page.locator('main section').evaluateAll((els) =>
    els.map((e) => {
      const r = e.getBoundingClientRect();
      return { x: r.x, width: r.width };
    }),
  );
  for (const s of sections) expect(s.x).toBeCloseTo(sections[0].x, 0);
  for (const s of sections) expect(s.width).toBeCloseTo(sections[0].width, 0);

  for (const pill of await page.locator('.jump-pill').all()) {
    expect((await pill.boundingBox())!.height).toBeGreaterThanOrEqual(40);
    const reach = await pill.evaluate((el) => {
      const after = getComputedStyle(el, '::after');
      const r = el.getBoundingClientRect();
      return { height: r.height - parseFloat(after.top) - parseFloat(after.bottom), width: r.width - parseFloat(after.left) - parseFloat(after.right) };
    });
    expect(reach.height).toBeGreaterThanOrEqual(44);
    expect(reach.width).toBeGreaterThanOrEqual(44);
  }
  if (isMobile) {
    const h1 = await page.locator('h1').evaluate((el) => parseFloat(getComputedStyle(el).fontSize));
    expect(h1).toBeCloseTo(56, 0);
    expect(await page.locator('section p').first().evaluate((el) => getComputedStyle(el).lineHeight)).toBe('27px');
  }
});

test('ST06_AC6 no header link is marked current', async ({ page }) => {
  await open(page);
  await expect(page.locator('header [aria-current]')).toHaveCount(0);
  await expect(page.locator('header a.current')).toHaveCount(0);
});
