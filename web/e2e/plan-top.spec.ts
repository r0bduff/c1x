// EP-Plan-Page/CR-10: the top half of the plan page in a real browser at phone (375 x 812, touch) and desktop
// (1280 x 800). The fixtures answer as UAT (health.json), so the draft cells and the Build step show here.
// Screenshots: test-results/shots/<size>-plan-top.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';

async function open(page: Page, path = '/tote-wall') {
  await page.goto(path);
  await expect(page.locator('app-env-banner')).toBeVisible();
  await expect(page.locator('.glance .cell').first()).toBeVisible();
  await expect(page.locator('.assembly')).toBeVisible();
}
const box = async (page: Page, selector: string) => (await page.locator(selector).first().boundingBox())!;

test('CR10_AC1 the sections show in the board order, with nothing sideways, 44 px targets and the sample cells tagged', async ({
  page,
  isMobile,
}, info) => {
  await open(page);
  const width = isMobile ? 375 : 1280;

  // Top to bottom: the top row, the title block, At a glance, then Dimensions and How it goes together (the last two may sit side by side).
  const order = ['.top', '.kicker', 'h1', '.glance', '.dimensions'];
  const ys = (await Promise.all(order.map((s) => box(page, s)))).map((b) => b.y);
  expect(ys).toEqual([...ys].sort((a, b) => a - b));
  const glance = await box(page, '.glance');
  expect((await box(page, '.assembly')).y).toBeGreaterThanOrEqual(glance.y + glance.height);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);

  await expect(page.locator('.kicker')).toHaveText('Free plan · Garage and home');
  await expect(page.locator('.glance .cell dt')).toHaveText(['size', 'holds', 'time', 'skill', 'people', 'cost']);
  await expect(page.locator('.glance [role="note"]')).toHaveCount(1); // the Cost sample
  await expect(page.getByRole('heading', { name: 'Dimensions' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'How it goes together' })).toBeVisible();
  expect(await page.locator('body').innerText()).not.toMatch(/coming soon/i);

  for (const target of ['.steps a', '.steps .current', 'a.start:visible', 'a.back']) {
    const heights = await page.locator(target).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().height));
    expect(heights.length, target).toBeGreaterThan(0);
    for (const h of heights) expect(h, target).toBeGreaterThanOrEqual(44);
  }
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-top.png`, fullPage: true }); // for the PR
});

test('CR10_AC1 phone: the steps sit under the back link, At a glance is two columns and Start building is a full-width pill', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'phone only');
  for (const width of [375, 360]) {
    await page.setViewportSize({ width, height: 812 });
    await open(page);
    const back = await box(page, 'a.back');
    const steps = await box(page, '.steps');
    expect(steps.y).toBeGreaterThanOrEqual(back.y + back.height);
    const [size, holds, time] = await Promise.all(['.cell:nth-child(1)', '.cell:nth-child(2)', '.cell:nth-child(3)'].map((s) => box(page, `.glance ${s}`)));
    expect(size.width, 'the Size cell spans both columns').toBeGreaterThan(width - 60);
    expect(holds.y).toBeGreaterThan(size.y);
    expect(time.y).toBeCloseTo(holds.y, 0);
    expect(time.x).toBeGreaterThan(holds.x);
    await expect(page.locator('a.start-top')).toBeHidden();
    const start = await box(page, 'a.start-lead');
    const title = await box(page, '.title');
    expect(start.width).toBeGreaterThan(title.width - 4);
    expect(start.y).toBeGreaterThan((await box(page, 'h1')).y);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  }
});

test('CR10_AC1 desktop: Start building is in the top row and At a glance is one row, the Size cell the widest', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'desktop only');
  await open(page);
  await expect(page.locator('a.start-lead')).toBeHidden();
  const top = await box(page, '.top');
  const start = await box(page, 'a.start-top');
  expect(start.y).toBeGreaterThanOrEqual(top.y);
  expect(start.y + start.height).toBeLessThanOrEqual(top.y + top.height + 1);
  const cells = await page.locator('.glance .cell').evaluateAll((els) => els.map((e) => e.getBoundingClientRect()));
  expect(new Set(cells.map((c) => Math.round(c.y))).size, 'one row').toBe(1);
  expect(cells[0].width).toBeGreaterThan(cells[1].width * 1.5);
  // Dimensions and How it goes together sit side by side under the model, beside the settings column.
  const dims = await box(page, '.dimensions');
  const asm = await box(page, '.assembly');
  const model = await box(page, '.model');
  expect(dims.y).toBeGreaterThanOrEqual(model.y + model.height);
  expect(asm.x).toBeGreaterThan(dims.x + dims.width - 1);
});

test('CR10_AC4 Start building opens the build page address with the plan page\'s query', async ({ page }) => {
  await open(page, '/tote-wall?bays=3');
  const query = new URL(page.url()).search;
  expect(query).toContain('bays=3');
  for (const link of await page.locator('.steps a, a.start').all()) {
    await expect(link).toHaveAttribute('href', `/tote-wall/build${query}`);
  }
  await page.locator('a.start:visible').click();
  await expect(page).toHaveURL(`/tote-wall/build${query}`);
});

test('CR27_AC2 the plan shows its assembly notes and changes the People note for wall mounting', async ({ page }) => {
  await open(page);
  await expect(page.getByRole('heading', { name: 'Size your tote wall' })).toBeVisible();
  const people = page.locator('.glance .cell').filter({ has: page.locator('dt', { hasText: /^people$/i }) });
  await expect(people).toContainText('A second pair of hands');
  await expect(people.locator('[role="note"]')).toHaveCount(0);
  await expect(page.locator('.assembly .sentence')).toHaveCount(5);
  await expect(page.locator('.assembly .letters [role="note"]')).toHaveCount(0);

  await page.getByRole('button', { name: 'More options, Build' }).click();
  await page.getByRole('button', { name: 'Screwed to the wall' }).click();
  await expect(people).toContainText('before you screw the rack to the wall.');
  await expect(page.locator('.assembly .sentence')).toHaveCount(4);
});
