// EP-Plan-Page/CR-13: the plan page below the shopping list in a real browser at phone (375 x 812, touch) and desktop
// (1280 x 800): the PDF box, Tools, Ready to build, Finishing, Questions, More plans and Share this build.
// The fixtures answer as UAT (health.json), so the draft sections show here. Screenshots: test-results/shots/<size>-plan-tail.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import first from '../src/testing/fixtures/tote-wall-default.json';
import threeByFour from '../src/testing/fixtures/tote-wall-3x4.json';
import plans from '../src/testing/fixtures/plans.json';

const defaults = first.inputs as Record<string, string>;
const changed = Object.entries(threeByFour.inputs as Record<string, string>).filter(([k, v]) => v !== defaults[k]);
const search = changed.map(([k, v]) => `${k}=${v}`).join('&');

/** The plans list with two more live plans after this one, so More plans has something to show. */
const withOthers = [
  ...plans,
  { ...plans[0], id: 'power-wall', name: 'Power tool and battery wall', summary: 'A wall rack for drills and their batteries.', access: 'paid', priceCents: 1500, priceNowCents: 750, build: 'firstBuild' },
  { ...plans[0], id: 'bench', name: 'File cabinet workbench', summary: 'A shop counter built around old desk cabinets.', access: 'paid', priceCents: 1500, priceNowCents: 1500 },
];

async function serveOtherPlans(page: Page) {
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: withOthers }));
  for (const plan of withOthers.slice(1)) {
    await page.route(`**/api/v1/plans/${plan.id}/configure`, (route) => route.fulfill({ json: first }));
  }
}

async function open(page: Page, path = '/tote-wall') {
  await serveOtherPlans(page);
  await page.goto(path);
  await expect(page.locator('app-env-banner')).toBeVisible();
  await expect(page.locator('#share-build')).toBeVisible();
}
const box = async (page: Page, selector: string) => (await page.locator(selector).first().boundingBox())!;

test('CR13_AC7 the sections stack in the board order with nothing sideways and 44 px targets; Sample tags only on the drafts', async ({
  page,
  isMobile,
}, info) => {
  await open(page);
  const width = isMobile ? 375 : 1280;

  const order = [
    'app-shopping-list',
    '.pdf',
    '[aria-labelledby="tools-h"]',
    '[aria-labelledby="go-h"]',
    '[aria-labelledby="fin-h"]',
    '[aria-labelledby="faq-h"]',
    '[aria-labelledby="more-h"]',
    '#share-build',
  ];
  const ys = (await Promise.all(order.map((s) => box(page, s)))).map((b) => b.y);
  expect(ys).toEqual([...ys].sort((a, b) => a - b));
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);
  for (const s of order.slice(1)) {
    const b = await box(page, s);
    expect(b.x, s).toBeGreaterThanOrEqual(0);
    expect(b.x + b.width, s).toBeLessThanOrEqual(width);
  }

  // The PDF box is still a draft. The plan supplies the written sections.
  await expect(page.locator('app-plan-tail .sample-tag')).toHaveCount(1);
  for (const s of ['[aria-labelledby="go-h"]', '[aria-labelledby="more-h"]', '#share-build']) {
    await expect(page.locator(`${s} [role="note"]`), s).toHaveCount(0);
  }
  await expect(page.locator('[aria-labelledby="more-h"] li')).toHaveCount(2);
  await expect(page.locator('[aria-labelledby="more-h"] li').first()).toContainText('New project');
  await expect(page.locator('[aria-labelledby="more-h"] li').first()).toContainText('$7.50');
  expect(await page.locator('body').innerText()).not.toMatch(/coming soon/i);

  // Every control in the new sections is at least 44 px tall.
  for (const target of ['.pdf button', '.pdf input', '.faq button', '.go', '.more app-plan-card a', '#share-build button']) {
    const heights = await page.locator(target).evaluateAll((els) => els.map((e) => e.getBoundingClientRect().height));
    expect(heights.length, target).toBeGreaterThan(0);
    for (const h of heights) expect(h, target).toBeGreaterThanOrEqual(44);
  }

  await page.locator('.pdf').scrollIntoViewIfNeeded();
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-tail.png`, fullPage: true });
});

test('CR13_AC3 pressing Download the PDF or Email it sends no request and the button says it is coming', async ({ page }) => {
  await open(page);
  const sent: string[] = [];
  page.on('request', (r) => r.url().includes('/api/') && sent.push(r.url()));
  await page.getByRole('button', { name: 'Download the PDF' }).click();
  await expect(page.getByRole('button', { name: 'Coming in a later release' })).toBeVisible();
  await page.getByRole('button', { name: 'Email it' }).click();
  await expect(page.getByRole('button', { name: 'Download the PDF' })).toBeVisible(); // the message moved to the button just pressed
  await expect(page.getByRole('button', { name: 'Coming in a later release' })).toHaveCount(1);
  expect(sent).toEqual([]);
});

test('CR13_AC6 a question opens with aria-expanded and shows its answer', async ({ page }) => {
  await open(page);
  const question = page.locator('.faq button').first();
  await expect(question).toHaveAttribute('aria-expanded', 'false');
  const answer = page.locator(`#${await question.getAttribute('aria-controls')}`);
  await expect(answer).toBeHidden();
  await question.click();
  await expect(question).toHaveAttribute('aria-expanded', 'true');
  await expect(answer).toBeVisible();
  await expect(question.locator('.plus')).toHaveText('−');
});

test('CR13_AC5 Copy link in Share this build copies the current address, and opening it in a new tab gives the same build', async ({
  page,
  context,
}) => {
  await context.grantPermissions(['clipboard-read', 'clipboard-write']);
  await open(page, `/tote-wall?${search}`);
  const section = page.locator('#share-build');
  await expect(section.locator('.address')).toHaveText(`http://localhost/tote-wall?${search}`);
  await section.getByRole('button', { name: 'Copy link' }).click();
  await expect(section.getByRole('button', { name: 'Copied' })).toBeVisible();
  const copied = await page.evaluate(() => navigator.clipboard.readText());
  expect(copied).toBe(`http://localhost/tote-wall?${search}`);

  const summary = await page.locator('.summary').innerText();
  const tab = await context.newPage();
  await serveOtherPlans(tab);
  await tab.goto(copied);
  await expect(tab.locator('.summary')).toHaveText(summary);
  await tab.close();
});

test('CR13_Req7 the address in Share this build follows the settings', async ({ page }) => {
  await open(page, `/tote-wall?${search}`);
  await expect(page.locator('#share-build .address')).toHaveText(`http://localhost/tote-wall?${search}`);
  const [bays] = changed[0];
  await page.locator(`[data-key="${bays}"] button.step[aria-label^="Decrease"]`).click();
  const next = String(Number((threeByFour.inputs as Record<string, string>)[bays]) - 1);
  await expect(page).toHaveURL(new RegExp(`${bays}=${next}`));
  await expect(page.locator('#share-build .address')).toHaveText(new RegExp(`${bays}=${next}`));
});

test('CR13_Req7 the top row Share link opens the dialog on a phone and scrolls to Share this build on a desktop', async ({
  page,
  isMobile,
}) => {
  await open(page);
  await page.getByRole('button', { name: 'Share link' }).click();
  if (isMobile) {
    await expect(page.getByRole('dialog', { name: 'Share this build' })).toBeVisible();
  } else {
    await expect(page.getByRole('dialog')).toHaveCount(0);
    await expect(page.locator('#share-build')).toBeInViewport();
    await expect(page.locator('#share-build')).toBeFocused();
  }
});

test('CR13_AC1 in production the PDF draft is hidden and supplied plan content is visible', async ({
  page,
}) => {
  await page.route('**/api/v1/health', (route) => route.fulfill({ json: { status: 'ok', environment: 'Production', version: '0.5.0' } }));
  await serveOtherPlans(page);
  await page.goto('/tote-wall');
  await expect(page.locator('#share-build')).toBeVisible();
  await expect(page.locator('[aria-labelledby="more-h"]')).toBeVisible();
  for (const s of ['[aria-labelledby="tools-h"]', '[aria-labelledby="fin-h"]', '[aria-labelledby="faq-h"]']) {
    await expect(page.locator(s), s).toBeVisible();
  }
  await expect(page.locator('.pdf, .sample-tag')).toHaveCount(0);
});
