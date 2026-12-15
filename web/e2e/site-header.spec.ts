// EP-Site-Shell/ST-03: the site header measured in the built app, at phone (375 × 812, touch) and desktop (1280 × 800).
// Which link is current for every kind of address is in site-header.spec.ts (unit): the built app has no
// /plans, /about, /legal or /support page yet, so those addresses can't be opened here.
// Screenshots: test-results/shots/<size>-site-header*.png.
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import plans from '../src/testing/fixtures/plans.json';

const header = (page: Page) => page.locator('app-site-header header');
// By class, not role: on a phone the button is out of the accessibility tree until Menu is open.
const planButton = (page: Page) => header(page).locator('a.plan-button', { hasText: 'Plan your build' });

async function open(page: Page, path = '/'): Promise<void> {
  await page.goto(path);
  await expect(page.locator('app-env-banner')).toBeVisible(); // health has answered; layout is settled
  await expect(header(page)).toBeVisible();
}

/**
 * Home floats its header over the opener (EP-Home-and-About/ST-04), with no logo. The measurements of the header sitting
 * in the page are taken on Home too, so these put it back in the page first.
 */
const sitInPage = (page: Page) => header(page).evaluate((el) => el.classList.remove('floating'));

/** One computed style of an element, e.g. style(link, 'color'). */
const style = (el: Locator, prop: string) =>
  el.evaluate((node, p) => getComputedStyle(node).getPropertyValue(p), prop);

/** Visible links and buttons in the header (and its open menu) shorter than 44 px, by name. */
const shortControls = (page: Page) =>
  header(page)
    .locator('a[href], button')
    .evaluateAll((all) =>
      all
        .filter((el) => el.checkVisibility())
        .map((el) => ({ el, box: el.getBoundingClientRect() }))
        .filter(({ box }) => box.height < 43.5)
        .map(({ el, box }) => `${el.textContent?.trim() || el.getAttribute('aria-label')}: ${box.height}`),
    );

const sidewaysScroll = (page: Page) =>
  page.evaluate(
    (width) => Math.max(0, document.documentElement.scrollWidth - width),
    page.viewportSize()!.width,
  );

/** Answers the plan list with `body` instead of the recorded one (a page's own route beats the fixtures'). */
const answerPlansWith = (page: Page, body: unknown) =>
  page.route('**/api/v1/plans', (route) => route.fulfill({ json: body }));

const plan = (id: string, name: string, status = 'live') => ({
  id,
  version: 1,
  name,
  status,
  access: 'free',
  category: 'Storage',
});

test('ST03_AC1 desktop: logo left; Home · Plans · About and an orange button right; Home is current', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only');
  await open(page);
  await sitInPage(page);
  const logo = header(page).getByRole('link', { name: 'Cut Once' });
  const bar = header(page).getByRole('navigation', { name: 'Main' });
  const links = bar.locator('a.link');

  await expect(logo).toHaveAttribute('href', '/');
  await expect(links).toHaveText(['Home', 'Plans', 'About']);
  await expect(bar.getByRole('link', { name: 'Home' })).toHaveAttribute('aria-current', 'page');
  await expect(bar.locator('[aria-current]')).toHaveCount(1);

  // Every measurement in one browser call: the home page runs the 3D viewer, and on a slow CI runner
  // ~25 separate round trips to that busy page passed the 30 s test limit.
  const m = await header(page).evaluate((hd) => {
    const box = (el: Element) => el.getBoundingClientRect().toJSON();
    const css = (el: Element, p: string) => getComputedStyle(el).getPropertyValue(p);
    const q = (s: string) => hd.querySelector(s)!;
    const barEl = q('nav.links');
    const all = [...barEl.querySelectorAll('a.link')]; // not the plans menu's rows (ST-04)
    const named = (text: string) => all.find((a) => a.textContent?.trim() === text)!;
    return {
      header: box(hd),
      logo: box(q('a.logo-link')),
      bar: box(barEl),
      button: box(q('a.plan-button')),
      barBackground: css(barEl, 'background-color'),
      barPadding: css(barEl, 'padding-left'),
      links: all.map((a) => ({
        height: box(a).height,
        size: css(a, 'font-size'),
        weight: css(a, 'font-weight'),
        padding: css(a, 'padding-left'),
      })),
      homeBackground: css(named('Home'), 'background-color'),
      homeColor: css(named('Home'), 'color'),
      aboutColor: css(named('About'), 'color'),
      buttonBackground: css(q('a.plan-button'), 'background-color'),
      buttonColor: css(q('a.plan-button'), 'color'),
      headerPosition: css(hd, 'position'),
    };
  });

  // One row: the logo, then the bar, then the button, left to right, centred on each other.
  expect(m.logo.x).toBe(32);
  expect(m.logo.width).toBe(150);
  expect(m.bar.x).toBeGreaterThan(m.logo.x + m.logo.width);
  expect(m.button.x).toBeGreaterThanOrEqual(m.bar.x + m.bar.width);
  expect(m.button.x + m.button.width).toBe(1280 - 32);
  const centre = (box: { y: number; height: number }) => box.y + box.height / 2;
  expect(Math.abs(centre(m.bar) - centre(m.logo))).toBeLessThan(1);
  expect(Math.abs(centre(m.button) - centre(m.logo))).toBeLessThan(1);

  // The design's sizes and colours.
  expect(m.logo.y - m.header.y).toBe(16);
  expect(m.button.height).toBe(48);
  expect(m.bar.height).toBe(48); // 4 + 40 + 4
  expect(m.barBackground).toBe('rgb(236, 232, 223)'); // --paper-tint
  expect(m.barPadding).toBe('4px');
  expect(m.links).toHaveLength(3);
  for (const link of m.links) {
    expect(link).toEqual({ height: 40, size: '15px', weight: '600', padding: '16px' });
  }
  expect(m.homeBackground).toBe('rgb(251, 251, 248)'); // --paper
  expect(m.homeColor).toBe('rgb(168, 74, 26)'); // --orange-ink
  expect(m.aboutColor).toBe('rgb(0, 0, 0)');
  expect(m.buttonBackground).toBe('rgb(244, 122, 60)'); // --orange
  expect(m.buttonColor).toBe('rgb(0, 0, 0)');
  await expect(header(page).getByRole('button', { name: 'Menu' })).toBeHidden();
  expect(m.headerPosition).toBe('static'); // it scrolls away with the page

  await header(page).screenshot({ path: `test-results/shots/${test.info().project.name}-site-header.png` });
});

test('ST03_AC2 phone: only the logo and Menu show; Menu opens the links and the button under the bar', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  await open(page);
  await sitInPage(page);
  const menu = header(page).getByRole('button', { name: 'Menu' });
  const content = page.locator('main, app-home').first();

  await expect(header(page).getByRole('link', { name: 'Cut Once' })).toBeVisible();
  await expect(menu).toBeVisible();
  await expect(header(page).getByRole('link', { name: 'Home' })).toBeHidden();
  await expect(planButton(page)).toBeHidden();
  expect((await header(page).getByRole('img', { name: 'Cut Once' }).boundingBox())!.width).toBe(112);
  expect((await menu.boundingBox())!.height).toBe(48);
  expect(await style(menu, 'background-color')).toBe('rgb(236, 232, 223)'); // --paper-tint
  await expect(menu).toHaveAttribute('aria-expanded', 'false');
  await expect(menu).toHaveAttribute('aria-controls', 'site-menu');
  const bar = (await header(page).locator('.bar').boundingBox())!;
  expect(bar.height).toBe(64);
  await header(page).screenshot({ path: `test-results/shots/phone-site-header.png` });

  const contentBefore = (await content.boundingBox())!.y;
  await menu.tap();

  const rows = header(page).getByRole('navigation', { name: 'Main' }).locator('a.link');
  await expect(rows).toHaveText(['Home', 'Plans', 'About']);
  await expect(planButton(page)).toBeVisible();
  const close = header(page).getByRole('button', { name: 'Close' });
  await expect(close).toBeVisible();
  await expect(close).toHaveAttribute('aria-expanded', 'true');
  await expect(header(page).getByRole('link', { name: 'Home' })).toHaveAttribute('aria-current', 'page');

  // Large condensed rows, 56 px tall with a hairline above; the current one in orange-ink.
  for (const row of await rows.all()) {
    expect((await row.boundingBox())!.height).toBe(56);
    expect(await style(row, 'font-size')).toBe('32px');
    expect(await style(row, 'font-family')).toContain('Barlow Condensed');
    expect(await style(row, 'text-transform')).toBe('uppercase');
    expect(await style(row, 'border-top-color')).toBe('rgb(217, 215, 208)'); // --hairline
  }
  expect(await style(rows.first(), 'color')).toBe('rgb(168, 74, 26)');
  expect(await style(rows.last(), 'color')).toBe('rgb(0, 0, 0)');
  expect((await planButton(page).boundingBox())!.height).toBe(52);

  // The page below moves down; the menu does not cover it.
  const panel = (await header(page).locator('#site-menu').boundingBox())!;
  const contentAfter = (await content.boundingBox())!.y;
  expect(contentAfter).toBeGreaterThan(contentBefore + panel.height - 1);
  expect(contentAfter).toBeGreaterThanOrEqual(panel.y + panel.height);

  await header(page).screenshot({ path: `test-results/shots/phone-site-header-open.png` });

  await close.tap();
  await expect(header(page).getByRole('button', { name: 'Menu' })).toBeVisible();
  await expect(planButton(page)).toBeHidden();
});

test('ST03_AC3 phone: Escape, a link tap and widening past 900 px each close the menu', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  await open(page, '/tote-wall');
  const menu = () => header(page).getByRole('button', { name: /^(Menu|Close)$/ });
  const opened = async () => {
    await menu().tap();
    await expect(menu()).toHaveAttribute('aria-expanded', 'true');
  };

  await opened();
  await page.keyboard.press('Escape');
  await expect(menu()).toHaveAttribute('aria-expanded', 'false');
  await expect(menu()).toBeFocused();

  await opened();
  await header(page).getByRole('link', { name: 'Home' }).tap(); // also navigates
  await expect(page).toHaveURL('/');
  await expect(menu()).toHaveAttribute('aria-expanded', 'false');

  await opened();
  await page.setViewportSize({ width: 1000, height: 800 });
  await expect(header(page).getByRole('navigation', { name: 'Main' })).toBeVisible();
  // The menu closes on the width change event, a frame later: wait for it before narrowing (#208, #247).
  // By CSS, not role: at this width the Menu button is hidden, and getByRole skips hidden elements.
  await expect(header(page).locator('button.menu-pill')).toHaveAttribute('aria-expanded', 'false');
  await page.setViewportSize({ width: 375, height: 812 });
  await expect(menu()).toHaveAttribute('aria-expanded', 'false');
  await expect(planButton(page)).toBeHidden();
});

test('ST03_AC4 "Plan your build" goes to the live plan when exactly one plan is live', async ({ page }) => {
  await open(page);
  if (page.viewportSize()!.width < 900) await header(page).getByRole('button', { name: 'Menu' }).tap();
  await expect(planButton(page)).toHaveAttribute('href', `/${plans[0].id}`);
  await planButton(page).click();
  await expect(page).toHaveURL(`/${plans[0].id}`);
});

// The built app has no /plans page yet (it would show the home page), so these check where the button points.
// They open /share: the home page asks the API about every plan in the list, and made-up plans have no recording.
for (const [name, answer] of [
  ['two live plans', [plan('a', 'A'), plan('b', 'B')]],
  ['the list failing', 'not json'],
] as const) {
  test(`ST03_AC4 the button points at /plans with ${name}`, async ({ page }) => {
    await page.route('**/api/v1/plans', (route) =>
      typeof answer === 'string' ? route.fulfill({ body: answer }) : route.fulfill({ json: answer }),
    );
    await open(page, '/share');
    await expect(planButton(page)).toHaveAttribute('href', '/plans');
  });
}

test('ST03_AC4 the button points at /plans until the list has answered', async ({ page }) => {
  let answer!: () => void;
  const held = new Promise<void>((resolve) => (answer = resolve));
  await page.route('**/api/v1/plans', async (route) => {
    await held;
    await route.fulfill({ json: plans });
  });
  await open(page, '/share');
  await expect(planButton(page)).toHaveAttribute('href', '/plans');
  answer();
  await expect(planButton(page)).toHaveAttribute('href', `/${plans[0].id}`);
});

test('ST03_AC5 on a plan page (with a query string) Plans is current and "Plan your build" is gone', async ({
  page,
}) => {
  await open(page, '/tote-wall?bays=6');
  const bar = header(page).getByRole('navigation', { name: 'Main' });
  if (page.viewportSize()!.width < 900) await header(page).getByRole('button', { name: 'Menu' }).tap();
  await expect(bar.locator('a.link', { hasText: 'Plans' })).toHaveAttribute('aria-current', 'page');
  await expect(bar.locator('a.link[aria-current]')).toHaveCount(1);
  await expect(planButton(page)).toHaveCount(0);
});

test('ST03_AC6 a made-up plan list sends the button to that plan', async ({ page }) => {
  await answerPlansWith(page, [plan('bench-hook', 'Bench Hook')]);
  await open(page, '/share');
  await expect(planButton(page)).toHaveAttribute('href', '/bench-hook');
});

test('ST03_AC7 floating: no logo, no background, links pinned top-right over the page; phone menu on paper', async ({
  page,
  isMobile,
}) => {
  await open(page);
  // The Home epic decides which page floats its header; until then this stands in for a test page.
  await header(page).evaluate((el) => el.classList.add('floating'));
  const size = page.viewportSize()!;
  const bar = isMobile
    ? header(page).getByRole('button', { name: 'Menu' })
    : header(page).getByRole('navigation', { name: 'Main' });

  await expect(header(page).getByRole('link', { name: 'Cut Once' })).toBeHidden();
  expect(await style(header(page), 'background-color')).toBe('rgba(0, 0, 0, 0)');
  expect(await style(header(page), 'position')).toBe('absolute');
  // Out of the page's flow: the page's content starts under it, not below it.
  const home = (await page.locator('.opener').boundingBox())!;
  const barBox = (await bar.boundingBox())!;
  expect(barBox.y).toBeGreaterThan(home.y);
  expect(barBox.y + barBox.height).toBeLessThan(home.y + home.height);
  expect(barBox.x).toBeGreaterThan(size.width / 2);
  const right = (await header(page).locator(isMobile ? '.menu-pill' : '#site-menu').boundingBox())!;
  expect(right.x + right.width).toBeGreaterThan(size.width - 40); // top right

  if (isMobile) {
    await bar.tap();
    const panel = header(page).locator('#site-menu');
    await expect(panel).toBeVisible();
    expect(await style(panel, 'background-color')).toBe('rgb(251, 251, 248)'); // --paper
    const box = (await panel.boundingBox())!;
    expect([box.x, box.width]).toEqual([0, size.width]);
    await page.screenshot({ path: 'test-results/shots/phone-site-header-floating-open.png' });
  } else {
    await expect(planButton(page)).toBeVisible();
    await page.screenshot({ path: 'test-results/shots/desktop-site-header-floating.png' });
  }
});

test('ST03_AC8 at 360 px wide, closed and open: nothing overflows and every control is at least 44 px high', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  await page.setViewportSize({ width: 360, height: 812 });
  await open(page);
  expect(await sidewaysScroll(page)).toBe(0);
  expect(await shortControls(page)).toEqual([]);

  await header(page).getByRole('button', { name: 'Menu' }).tap();
  await expect(planButton(page)).toBeVisible();
  expect(await sidewaysScroll(page)).toBe(0);
  expect(await shortControls(page)).toEqual([]);
});

test('ST03_AC8 on desktop the link bar and button are 40 px and 48 px; nothing overflows', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only');
  await open(page);
  expect(await sidewaysScroll(page)).toBe(0);
  const short = await shortControls(page);
  // Only the 40 px links of the design's wide bar (Req 1); the logo and the button are taller.
  expect(short.sort()).toEqual(['About: 40', 'Home: 40', 'Plans: 40']);
});

test('ST03_AC9 the old header is gone: no "How it works", no "Show us your build", no menu dialog', async ({
  page,
}) => {
  await open(page);
  await expect(header(page).getByText(/how it works|show us your build/i)).toHaveCount(0);
  await expect(page.locator('app-site-header dialog')).toHaveCount(0);
  if (page.viewportSize()!.width < 900) {
    await header(page).getByRole('button', { name: 'Menu' }).tap();
    await expect(page.getByRole('dialog')).toHaveCount(0);
  }
});

test('ST03_AC1 keyboard: Tab reaches the logo, links and button in reading order with a focus ring', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only (the phone menu is tapped)');
  await open(page);
  await sitInPage(page);
  const order: string[] = [];
  for (let i = 0; i < 5; i++) {
    await page.keyboard.press('Tab');
    order.push(
      await page.evaluate(
        () =>
          document.activeElement?.getAttribute('aria-label') || document.activeElement?.textContent?.trim() || 'logo',
      ),
    );
  }
  expect(order).toEqual(['logo', 'Home', 'Plans', 'About', 'Plan your build']);
  expect(await style(planButton(page), 'outline-width')).toBe('2px');
});

// --- "Plans" is a plain link (EP-Site-Shell/CR-11). Screenshots: test-results/shots/<size>-plans-link*.png ---
const menuButton = (page: Page) => header(page).getByRole('button', { name: /^(Menu|Close)$/ });
const plansLink = (page: Page) => header(page).getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Plans' });

test('CR11_AC1 desktop: "Plans" is a pill link with no toggle; hover, focus and click open nothing and click goes to /plans', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only');
  await open(page, '/support');
  await expect(header(page).getByRole('navigation', { name: 'Main' }).getByRole('button')).toHaveCount(0);
  await plansLink(page).hover();
  await plansLink(page).focus();
  await page.waitForTimeout(300);
  await expect(header(page).locator('ul, .chip')).toHaveCount(0);
  await header(page).screenshot({ path: 'test-results/shots/desktop-plans-link.png' });

  await plansLink(page).click();
  await expect(page).toHaveURL('/plans');
});

test('CR11_AC2 phone: the open Menu reads Home, Plans, About, each a link 44 px or taller, with no chip', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  await open(page, '/tote-wall');
  await menuButton(page).tap();
  const rows = header(page).getByRole('navigation', { name: 'Main' }).locator('> *');
  await expect(rows).toHaveText(['Home', 'Plans', 'About']);
  for (const row of await rows.all()) {
    expect(await row.evaluate((el) => el.tagName)).toBe('A');
    expect((await row.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  }
  await expect(header(page).locator('.chip')).toHaveCount(0);
  await page.screenshot({ path: 'test-results/shots/phone-plans-link-open.png' });
});

test('CR11_AC3 "Plans" is current on a plan page', async ({ page, isMobile }) => {
  await open(page, '/tote-wall');
  if (isMobile) await menuButton(page).tap();
  await expect(plansLink(page)).toHaveClass(/current/);
});
