// EP-Site-Shell/ST-06, CR-14 and EP-Paid-Plans/ST-05: the Legal page (UAT answers health, so draft sections show), at phone (375×812, touch) and desktop (1280×800).
// Screenshots: test-results/shots/<size>-legal.png (top) and <size>-legal-contact.png (the Contact pill).
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import plans from '../src/testing/fixtures/plans.json';

const open = async (page: Page, hash = '') => {
  await page.goto(`/legal${hash}`);
  await expect(page.locator('h1')).toHaveText('Legal and privacy');
};

test('ST06_AC1 the eyebrow, heading, date, pills and sections in order (UAT shows the draft sections)', async ({ page }) => {
  await open(page);
  await expect(page).toHaveTitle('Legal and privacy · Cut Once');
  await expect(page.locator('.eyebrow')).toHaveText('The fine print');
  await expect(page.locator('.text-page-meta')).toHaveText(/^Last updated: \w+ \d{1,2}, \d{4}$/);
  await expect(page.locator('.jump-pill')).toHaveText(['Safety', 'Terms', 'Store links', 'Email', 'Privacy', 'Contact']);
  await expect(page.locator('main h2')).toHaveText(['Safety', 'Terms of use', 'Store links', 'Email', 'Privacy', 'Contact']);
  await expect(page.locator('main section')).toHaveCount(6);
  for (const id of ['safety', 'terms', 'store-links', 'email', 'privacy', 'contact']) {
    await expect(page.locator(`section#${id}`)).toHaveAttribute('aria-labelledby', `${id}-h`);
  }
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-legal.png`, fullPage: true });
});

/** The heading is inside the window and the thing at its centre point is the heading (nothing covers it). */
async function headingUncovered(page: Page, heading: Locator) {
  await expect(heading).toBeInViewport({ ratio: 1 });
  const box = (await heading.boundingBox())!;
  const covered = await heading.evaluate(
    (el, p) => document.elementFromPoint(p.x, p.y) !== el,
    { x: box.x + box.width / 2, y: box.y + box.height / 2 },
  );
  expect(covered, 'something covers the heading').toBe(false);
  const banner = await page.locator('app-env-banner').boundingBox();
  // Fragment scrolling rounds the scroll position to a whole CSS pixel.
  if (banner) expect(box.y).toBeGreaterThanOrEqual(banner.y + banner.height - 0.5);
}

test('ST06_AC2 /legal#terms lands on the Terms heading, and a pill takes you to Contact', async ({ page }) => {
  await open(page, '#terms');
  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(0);
  await headingUncovered(page, page.locator('#terms-h'));

  await page.evaluate(() => scrollTo(0, 0));
  await page.locator('.jump-pill', { hasText: 'Contact' }).click();
  await expect.poll(() => page.evaluate(() => location.hash)).toBe('#contact');
  expect(new URL(page.url()).pathname).toBe('/legal'); // the pill stays on the page
  await expect.poll(() => page.evaluate(() => scrollY)).toBeGreaterThan(0);
  await headingUncovered(page, page.locator('#contact-h'));
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-legal-contact.png` });
});

test('ST06_AC3 no square brackets, and "Last updated" is followed by a date', async ({ page }) => {
  await open(page);
  const text = await page.locator('main').innerText();
  expect(text).not.toMatch(/[[\]]/);
  expect(text).toMatch(/Last updated: [A-Z][a-z]+ \d{1,2}, 20\d\d/);
});

test('ST06_AC4 support@cutonce.build is a mailto link', async ({ page }) => {
  await open(page);
  const link = page.locator('main').getByRole('link', { name: 'support@cutonce.build' }).first();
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

test('CR15_AC3 the footer link and direct address land on the AI explanation under Terms', async ({ page }, info) => {
  await page.goto('/about');
  await page.locator('footer').getByRole('link', { name: 'How we use AI' }).click();
  await expect(page).toHaveURL(/\/legal#ai$/);
  const heading = page.locator('#terms h3#ai');
  const paragraph = page.locator('#terms #ai + p');
  await expect(heading).toHaveText('How C1X is made');
  await expect(paragraph).toHaveText('Our team designs the plans, the brand and the site, and makes every decision about them. We use AI tools to help write the site’s code and content and to keep it running. A person on our team reviews what they produce before it goes live.');
  await headingUncovered(page, heading);
  await open(page, '#ai');
  await headingUncovered(page, heading);
  await expect(paragraph).toBeInViewport({ ratio: 1 });
  await page.screenshot({ path: `test-results/shots/${info.project.name}-cr15-legal.png` });
});

test('CR15_AC4 the existing Legal headings and jump pills keep their wording and order', async ({ page }) => {
  await open(page);
  await expect(page.locator('.jump-pill')).toHaveText(['Safety', 'Terms', 'Store links', 'Email', 'Privacy', 'Contact']);
  await expect(page.locator('main h2')).toHaveText(['Safety', 'Terms of use', 'Store links', 'Email', 'Privacy', 'Contact']);
  await expect(page.locator('#terms h3')).toHaveText(['What you can do', 'How C1X is made', 'No guarantees', 'Limit of liability', 'Changes']);
});

for (const environment of ['UAT', 'Production']) {
  test(`ST05_AC4 ST13_AC7 ${environment}: a paid plan in the list shows Paid plans and takes "Free." off the footer`, async ({ page }, info) => {
    await page.route('**/api/v1/health', (route) => route.fulfill({ json: { status: 'ok', environment, version: '0.6.0' } }));
    await page.route('**/api/v1/plans', (route) =>
      route.fulfill({ json: [...plans, { ...plans[0], id: 'cold-frame', name: 'Cold frame', access: 'paid' }] }),
    );
    await open(page);
    await expect(page.locator('section#paid h2')).toHaveText('Paid plans');
    await expect(page.locator('#paid').getByRole('link', { name: 'Support' })).toHaveAttribute('href', '/support');
    await expect(page.locator('.jump-pill', { hasText: 'Paid plans' })).toBeVisible();
    await expect(page.locator('footer .tagline')).not.toContainText('Free.');
    // ST13_AC7: the PDF lines ST-05 held back.
    await expect(page.locator('#paid')).toContainText('the shopping list, every build step in full and the PDF for your own builds.');
    await expect(page.locator('#privacy')).toContainText('when you buy a plan, start the free plan’s build or get its PDF.');
    await page.screenshot({ path: `test-results/shots/${info.project.name}-legal-${environment}.png`, fullPage: true });
  });
}

test('CR16_AC2 Paid plans names no country a buyer must live in', async ({ page }) => {
  await page.route('**/api/v1/plans', (route) =>
    route.fulfill({ json: [...plans, { ...plans[0], id: 'cold-frame', name: 'Cold frame', access: 'paid' }] }),
  );
  await open(page);
  await expect(page.locator('#paid h3').first()).toHaveText('Payments');
  await expect(page.locator('#paid')).not.toContainText(/\bUS\b|United States|Canada/);
});

test('ST05_AC4 with no paid plan in the list there is no Paid plans section', async ({ page }) => {
  await open(page);
  await expect(page.locator('#privacy h2')).toBeVisible();
  await expect(page.locator('section#paid')).toHaveCount(0);
});

test('ST05_AC3 the Privacy section says what is stored and how to have it deleted', async ({ page }) => {
  await open(page);
  const privacy = page.locator('#privacy');
  await expect(privacy).toContainText('your email, what you bought and your saved builds (size and progress)');
  await expect(privacy).toContainText('kept until you ask for them to be deleted on the Support page');
  await expect(privacy).toContainText('Deleting removes your builds and links, and keeps the order with your email taken off.');
  await expect(privacy).toContainText('This browser keeps a code of its own, not your email'); // PA-D17
  await expect(privacy).toContainText('doesn’t put you on the email list');
  await expect(privacy).toContainText('Server logs are kept for 60 days.');
  await expect(privacy).toContainText('It also makes heat maps of where people click and scroll on a page');
});
