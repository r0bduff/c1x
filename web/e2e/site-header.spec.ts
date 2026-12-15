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
  await expect(bar.locator('a.link[aria-current]')).toHaveCount(1); // the plan's own row in the menu is marked too (ST-04)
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
  // Only the 40 px links of the design's wide bar (Req 1) and the ⌄ toggle in the Plans pill, whose tap area
  // reaches 44 px (ST-04); the logo and the button are taller.
  expect(short.sort()).toEqual(['About: 40', 'Home: 40', 'Plans: 40', 'Show plans: 40']);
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
  for (let i = 0; i < 6; i++) {
    await page.keyboard.press('Tab');
    order.push(
      await page.evaluate(
        () =>
          document.activeElement?.getAttribute('aria-label') || document.activeElement?.textContent?.trim() || 'logo',
      ),
    );
  }
  expect(order).toEqual(['logo', 'Home', 'Plans', 'Show plans', 'About', 'Plan your build']);
  expect(await style(planButton(page), 'outline-width')).toBe('2px');
});

// --- Plans menu (EP-Site-Shell/ST-04). The panel is measured on /tote-wall (the page with the 3D model under it) ---
// Screenshots: test-results/shots/<size>-plans-menu*.png.
const toggle = (page: Page) => header(page).getByRole('button', { name: 'Show plans' });
const panel = (page: Page) => header(page).locator('#plans-panel');
const menuButton = (page: Page) => header(page).getByRole('button', { name: /^(Menu|Close)$/ });

/** Shows the plans: the ⌄ toggle on desktop, the Menu on a phone. */
async function showPlans(page: Page, isMobile: boolean): Promise<void> {
  if (isMobile) await menuButton(page).tap();
  else await toggle(page).click();
  await expect(panel(page)).toBeVisible();
}

test("ST04_AC1 desktop: hovering opens nothing; the ⌄ toggle opens the panel and the design's sizes hold", async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only (the phone lists the plans in the Menu)');
  await open(page, '/tote-wall');
  await header(page).locator('a.link', { hasText: 'Plans' }).hover();
  await toggle(page).hover();
  await page.waitForTimeout(300);
  await expect(panel(page)).toBeHidden();
  await expect(toggle(page)).toHaveAttribute('aria-expanded', 'false');

  await toggle(page).click();
  await expect(toggle(page)).toHaveAttribute('aria-expanded', 'true');
  await expect(panel(page)).toBeVisible();

  const m = await header(page).evaluate((hd) => {
    const box = (el: Element) => el.getBoundingClientRect().toJSON();
    const css = (el: Element, p: string) => getComputedStyle(el).getPropertyValue(p);
    const q = (s: string) => hd.querySelector(s)!;
    const panelEl = q('#plans-panel');
    const row = q('.plan-row');
    const all = q('.all-plans');
    return {
      bar: box(q('nav.links')),
      pill: box(q('.plans-item')),
      toggle: box(q('.plans-toggle')),
      panel: box(panelEl),
      panelStyle: {
        background: css(panelEl, 'background-color'),
        border: `${css(panelEl, 'border-top-width')} ${css(panelEl, 'border-top-color')}`,
        radius: css(panelEl, 'border-top-left-radius'),
        padding: `${css(panelEl, 'padding-top')} ${css(panelEl, 'padding-left')}`,
      },
      rows: panelEl.querySelectorAll('.plan-row').length,
      row: box(row),
      rowStyle: {
        padding: css(row, 'padding-left'),
        size: css(row, 'font-size'),
        weight: css(row, 'font-weight'),
        family: css(row, 'font-family'),
        transform: css(row, 'text-transform'),
        background: css(row, 'background-color'), // the page you are on
      },
      chip: css(q('.plan-row .chip'), 'background-color'),
      all: box(all),
      allStyle: {
        color: css(all, 'color'),
        weight: css(all, 'font-weight'),
        border: `${css(all, 'border-top-width')} ${css(all, 'border-top-color')}`,
      },
    };
  });

  expect(m.panel.width).toBe(340);
  expect(m.panel.y).toBe(m.bar.y + m.bar.height + 8); // 8 px below the bar
  // On a plan's page "Plan your build" is gone and the pill sits at the right: the panel hangs from its right edge.
  expect(m.panel.x + m.panel.width).toBe(m.pill.x + m.pill.width);
  expect(m.toggle.width).toBe(44); // the toggle sits inside the pill
  expect(m.toggle.x + m.toggle.width).toBeLessThanOrEqual(m.pill.x + m.pill.width);
  expect(m.panelStyle).toEqual({
    background: 'rgb(251, 251, 248)', // --paper
    border: '1px rgb(217, 215, 208)', // --hairline
    radius: '24px',
    padding: '8px 8px',
  });
  expect(m.rows).toBe(1);
  expect(m.row.height).toBe(52);
  expect(m.rowStyle).toMatchObject({ padding: '14px', size: '22px', weight: '800', transform: 'uppercase' });
  expect(m.rowStyle.family).toContain('Barlow Condensed');
  expect(m.rowStyle.background).toBe('rgb(236, 232, 223)'); // --paper-tint: the plan you are on
  expect(m.chip).toBe('rgb(244, 122, 60)'); // --orange
  expect(m.all.height).toBe(44);
  expect(m.allStyle).toEqual({ color: 'rgb(168, 74, 26)', weight: '600', border: '1px rgb(217, 215, 208)' });
  await expect(panel(page).locator('.plan-row .chip')).toHaveText('Ready');
  await expect(panel(page).locator('.all-plans')).toHaveText('All plans →');

  await toggle(page).click();
  await expect(panel(page)).toBeHidden();
});

test('ST04_AC7 desktop: the open panel is fully visible above the 3D model, and inside the screen at 900 px', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only');
  await open(page, '/tote-wall');
  await toggle(page).click();
  await expect(panel(page)).toBeVisible();
  await page.screenshot({ path: 'test-results/shots/desktop-plans-menu-open.png' });

  // The topmost element at the middle and the four inner corners of the panel is the panel, not the canvas.
  const covered = await panel(page).evaluate((el) => {
    const b = el.getBoundingClientRect();
    const points = [
      [b.x + b.width / 2, b.y + b.height / 2],
      [b.x + 12, b.y + 12],
      [b.right - 12, b.y + 12],
      [b.x + 12, b.bottom - 12],
      [b.right - 12, b.bottom - 12],
    ];
    return points.filter(([x, y]) => !document.elementFromPoint(x, y)?.closest('#plans-panel')).length;
  });
  expect(covered).toBe(0);
  const wide = (await panel(page).boundingBox())!;
  expect(wide.x + wide.width).toBeLessThanOrEqual(1280);
  await expect(page.locator('canvas').first()).toBeVisible(); // the model really is on this page

  await page.setViewportSize({ width: 900, height: 800 }); // the narrowest wide layout
  await expect(panel(page)).toBeHidden(); // a resize puts the panel away: where it hangs is worked out when it opens
  await toggle(page).click();
  await expect(panel(page)).toBeVisible();
  const b = (await panel(page).boundingBox())!;
  expect(b.x).toBeGreaterThanOrEqual(0);
  expect(b.x + b.width).toBeLessThanOrEqual(900);
  expect(await sidewaysScroll(page)).toBe(0);
});

test('ST04_AC2 the rows follow the API order; a coming plan is text with "In the shop" and does nothing', async ({
  page,
  isMobile,
}) => {
  await answerPlansWith(page, [plan('a', 'Alpha'), plan('b', 'Beta', 'coming'), plan('c', 'Gamma', 'coming')]);
  await open(page, '/share');
  await showPlans(page, isMobile);

  const rows = panel(page).locator('.plan-row');
  await expect(rows.locator('> span:first-child')).toHaveText(['Alpha', 'Beta', 'Gamma']);
  await expect(rows.locator('.chip')).toHaveText(['Ready', 'In the shop', 'In the shop']);
  await expect(rows.nth(0)).toHaveAttribute('href', '/a');
  for (const i of [1, 2]) {
    await expect(rows.nth(i)).not.toHaveAttribute('href', /.*/);
    await expect(rows.nth(i)).toHaveAttribute('aria-disabled', 'true');
    expect(await style(rows.nth(i), 'color')).toBe('rgb(85, 87, 91)'); // --graphite
  }
  expect(await rows.evaluateAll((all) => all.map((r) => r.tagName))).toEqual(['A', 'SPAN', 'SPAN']);

  // Tapping a coming plan does nothing: same address, panel (or Menu) still showing.
  if (isMobile) await rows.nth(1).tap();
  else await rows.nth(1).click();
  await expect(page).toHaveURL('/share');
  await expect(panel(page)).toBeVisible();
});

test('ST04_AC3 keyboard: Enter on the toggle opens; Tab goes through the rows then on to About; Escape closes and returns focus', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only');
  await open(page, '/');
  const focused = () =>
    page.evaluate(
      () => document.activeElement?.getAttribute('aria-label') || document.activeElement?.textContent?.trim(),
    );

  await toggle(page).focus();
  await expect(panel(page)).toBeHidden(); // focus alone opens nothing
  await page.keyboard.press('Enter');
  await expect(panel(page)).toBeVisible();
  await expect(toggle(page)).toHaveAttribute('aria-expanded', 'true');

  await page.keyboard.press('Tab');
  expect(await focused()).toBe('Tote storage wallReady'); // the plan's row (name and chip)
  await page.keyboard.press('Tab');
  expect(await focused()).toBe('All plans →');
  await page.keyboard.press('Tab');
  expect(await focused()).toBe('About');
  await expect(panel(page)).toBeHidden(); // focus left the pill

  await toggle(page).focus();
  await page.keyboard.press('Space');
  await expect(panel(page)).toBeVisible();
  await page.keyboard.press('Tab');
  await page.keyboard.press('Escape');
  await expect(panel(page)).toBeHidden();
  await expect(toggle(page)).toBeFocused();
});

test('ST04_AC1 desktop: with room to spare the panel hangs from the left edge of the Plans pill', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only');
  await open(page, '/support'); // "Plan your build" shows here, so the pill is well left of the edge
  await toggle(page).click();
  const pill = (await header(page).locator('.plans-item').boundingBox())!;
  const box = (await panel(page).boundingBox())!;
  expect(box.x).toBe(pill.x);
  expect(box.x + box.width).toBeLessThanOrEqual(1280 - 16);
});

test('ST04_AC3 a click anywhere else closes the panel', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop only');
  await open(page, '/support');
  await toggle(page).click();
  await expect(panel(page)).toBeVisible();
  await page.mouse.click(5, 600);
  await expect(panel(page)).toBeHidden();
});

test('ST04_AC4 the Plans link goes to /plans and leaves the panel as it was', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop only');
  await open(page, '/support');
  const link = header(page).locator('a.link', { hasText: 'Plans' });
  await link.click();
  await expect(page).toHaveURL('/plans');
  await expect(panel(page)).toBeHidden();

  await toggle(page).click();
  await expect(panel(page)).toBeVisible();
  await link.click();
  await expect(page).toHaveURL('/plans');
  await expect(panel(page)).toBeVisible();
});

for (const [name, answer] of [
  ['empty', []],
  ['failing', 'not json'],
] as const) {
  test(`ST04_AC5 with the plan list ${name} the panel holds only "All plans →" and no error shows`, async ({
    page,
    isMobile,
  }) => {
    test.skip(isMobile, 'desktop only (the phone Menu has no "All plans" row)');
    await page.route('**/api/v1/plans', (route) =>
      typeof answer === 'string' ? route.fulfill({ body: answer }) : route.fulfill({ json: answer }),
    );
    await open(page, '/share');
    await toggle(page).click();
    await expect(panel(page).locator('li')).toHaveText(['All plans →']);
    await expect(panel(page).locator('.plan-row')).toHaveCount(0);
    await expect(page.getByRole('alert')).toHaveCount(0);
  });
}

test('ST04_AC6 phone: Menu lists Home, Plans, the plans with their chips, then About; a live plan goes to its page and closes the Menu', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  await open(page, '/tote-wall');
  await showPlans(page, true);

  const order = await header(page)
    .locator('nav.links')
    .evaluate((nav) =>
      [...nav.querySelectorAll('a.link, .plan-row')]
        .filter((el) => el.checkVisibility())
        .map((el) =>
          el.classList.contains('plan-row')
            ? `${el.children[0].textContent?.trim()}|${el.children[1].textContent?.trim()}`
            : el.textContent?.trim(),
        ),
    );
  expect(order).toEqual(['Home', 'Plans', 'Tote storage wall|Ready', 'About']);
  await expect(toggle(page)).toBeHidden();
  await expect(panel(page).locator('.all-plans')).toBeHidden();

  const row = panel(page).locator('.plan-row');
  expect((await row.boundingBox())!.height).toBe(48);
  expect(await style(row, 'font-size')).toBe('20px');
  expect(await style(row, 'padding-left')).toBe('12px');
  expect(await style(row, 'border-top-left-radius')).toBe('16px');
  expect(await style(row, 'background-color')).toBe('rgb(236, 232, 223)'); // --paper-tint: the plan you are on
  await expect(header(page).locator('a.link', { hasText: 'Plans' })).toHaveAttribute('href', '/plans');
  await page.screenshot({ path: 'test-results/shots/phone-plans-menu-open.png' });

  // From another page, tapping the plan goes there and puts the Menu away.
  await page.goto('/support');
  await expect(header(page)).toBeVisible();
  await showPlans(page, true);
  await row.tap();
  await expect(page).toHaveURL('/tote-wall');
  await expect(menuButton(page)).toHaveAttribute('aria-expanded', 'false');
});

test('ST04_AC8 a made-up plan list shows that plan in the menu', async ({ page, isMobile }) => {
  await answerPlansWith(page, [plan('bench-hook', 'Bench Hook')]);
  await open(page, '/share');
  await showPlans(page, isMobile);
  await expect(panel(page).locator('.plan-row')).toHaveText(/Bench Hook/);
  await expect(panel(page).locator('.plan-row')).toHaveAttribute('href', '/bench-hook');
  await expect(panel(page)).not.toContainText('Tote');
});

test('ST04 at 360 px wide the open Menu with plans has no sideways scroll and no control under 44 px', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  await answerPlansWith(page, [plan('a', 'Power tool & battery rack', 'coming'), plan('b', 'Tote storage wall')]);
  await page.setViewportSize({ width: 360, height: 812 });
  await open(page, '/share');
  await showPlans(page, true);
  expect(await sidewaysScroll(page)).toBe(0);
  expect(await shortControls(page)).toEqual([]);
  await page.screenshot({ path: 'test-results/shots/phone-plans-menu-360.png' });
});
