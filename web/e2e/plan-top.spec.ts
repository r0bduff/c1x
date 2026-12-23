// EP-Plan-Page/CR-10: the top half of the plan page in a real browser at phone (375 x 812, touch) and desktop
// (1280 x 800). The fixtures answer as UAT (health.json), so the draft cells and the Build step show here.
// Screenshots: test-results/shots/<size>-plan-top.png.
import type { Page } from '@playwright/test';
import cabinet from '../src/testing/fixtures/file-cabinet-workbench-default.json';
import health from '../src/testing/fixtures/health.json';
import defaults from '../src/testing/fixtures/tote-wall-default.json';
import { expect, test } from './fixtures';

// EP-Plan-Page/CR-16. The page is generic, so each plan's strip is the default tote wall answer carrying that plan's
// `glance` strings (its generator's words).
const GLANCE: Record<string, { key: string; value: string; note?: string }[]> = {
  'tote wall': defaults.glance,
  'cold frame': [
    { key: 'size', value: '48 1/2 x 26 1/4' },
    { key: 'height', value: '12 front, 18 back' },
    { key: 'bed', value: '11 1/4 deep' },
    { key: 'holds', value: '7.9 cu ft of soil' },
    { key: 'lids', value: '2 x 24 1/4 wide, 13.4 degree slope' },
    { key: 'roof', value: '26 in corrugated polycarbonate panels' },
    { key: 'skill', value: 'Beginner plus', note: 'New skills: angled cuts on a board and fitting roof panels' },
  ],
  'file cabinet workbench': cabinet.glance,
  'power wall': [
    { key: 'skill', value: 'Beginner+', note: 'New skill: hanging on a French cleat' },
    { key: 'people', value: '2 to hang it', note: 'A second pair of hands for step 17.' },
  ],
};

/** Opens the page with a plan's facts and returns every piece of text that leaves its own cell. */
async function spilled(page: Page, plan: string, environment: string) {
  await page.route('**/api/v1/health', (route) => route.fulfill({ json: { ...health, environment } }));
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ json: { ...defaults, glance: GLANCE[plan] } }),
  );
  await page.goto('/tote-wall');
  await expect(page.locator('.glance .cell dt', { hasText: GLANCE[plan].at(-1)!.key }).first()).toBeVisible();
  // Production has no sample cells and no UAT banner.
  await expect(page.locator('app-env-banner > *').first()).toBeVisible({ visible: environment === 'UAT' });
  return page.locator('.glance .cell').evaluateAll((cells) =>
    cells.flatMap((cell) => {
      const box = cell.getBoundingClientRect();
      const walker = document.createTreeWalker(cell, NodeFilter.SHOW_TEXT);
      const out: string[] = [];
      for (let text = walker.nextNode(); text; text = walker.nextNode()) {
        const range = document.createRange();
        range.selectNodeContents(text);
        const left = [...range.getClientRects()].some((r) => r.left < box.left - 0.5 || r.right > box.right + 0.5);
        if (left) out.push(text.textContent!.trim());
      }
      return out;
    }),
  );
}

for (const [ac, plans, sizes] of [
  ['CR16_AC1', ['cold frame'], [[1280, 800]]],
  ['CR16_AC2', ['tote wall', 'file cabinet workbench', 'power wall'], [[1280, 800], [900, 800]]],
  ['CR16_AC3', Object.keys(GLANCE), [[375, 812], [360, 812]]],
] as const) {
  for (const plan of plans) {
    for (const environment of ['UAT', 'Production']) {
      test(`${ac} ${plan}, ${environment}: no At a glance text leaves its cell`, async ({ page, isMobile }, info) => {
        test.skip(isMobile !== (ac === 'CR16_AC3'), ac === 'CR16_AC3' ? 'phone only' : 'desktop only');
        for (const [width, height] of sizes) {
          await page.setViewportSize({ width, height });
          expect(await spilled(page, plan, environment), `${width} wide`).toEqual([]);
          expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
          if (isMobile) {
            const columns = await page.locator('.glance dl').evaluate((e) => getComputedStyle(e).gridTemplateColumns);
            expect(columns.split(' ')).toHaveLength(2);
          }
          if (environment === 'UAT') {
            const name = `${plan.replaceAll(' ', '-')}-${width}`;
            await page.locator('.glance').screenshot({ path: `test-results/shots/${info.project.name}-glance-${name}.png` });
          }
        }
      });
    }
  }
}

async function open(page: Page, path = '/tote-wall') {
  await page.goto(path);
  await expect(page.locator('app-env-banner')).toBeVisible();
  await expect(page.locator('.glance .cell').first()).toBeVisible();
  await expect(page.locator('.assembly')).toBeVisible();
}
const box = async (page: Page, selector: string) => (await page.locator(selector).first().boundingBox())!;

test('CR16_AC1 Req 1: facts that do not fit one row wrap, and every row fills the strip', async ({ page, isMobile }, info) => {
  test.skip(isMobile, 'desktop only');
  await page.setViewportSize({ width: 900, height: 800 });
  expect(await spilled(page, 'cold frame', 'UAT')).toEqual([]);
  const strip = await box(page, '.glance dl');
  const cells = await page.locator('.glance .cell').evaluateAll((els) => els.map((e) => e.getBoundingClientRect().toJSON()));
  const rows = [...new Set(cells.map((c) => Math.round(c.y)))];
  expect(rows.length).toBeGreaterThan(1);
  for (const y of rows) {
    const right = Math.max(...cells.filter((c) => Math.round(c.y) === y).map((c) => c.right));
    expect(right).toBeGreaterThanOrEqual(strip.x + strip.width - 1);
  }
  await page.locator('.glance').screenshot({ path: `test-results/shots/${info.project.name}-glance-wrapped-900.png` });
});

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
