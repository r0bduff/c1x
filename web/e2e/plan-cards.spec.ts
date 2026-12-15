// EP-Home-and-About/ST-01: the plan cards in a real browser, on a page that holds nothing else (/plan-cards-test).
// The shared plans.json holds one plan, so each test answers the list itself with the three plans the API will list.
// Screenshots: test-results/shots/<size>-plan-cards.png.
import type { Page } from '@playwright/test';
import build from '../src/testing/fixtures/tote-wall-default.json';
import plans from '../src/testing/fixtures/plans.json';
import { expect, test } from './fixtures';

const tote = plans[0];
const inTheShop = (id: string, name: string) => ({
  id,
  version: 1,
  name,
  status: 'coming',
  access: 'free',
  category: 'Storage',
  summary: 'Plan being drawn up now.',
});
const threePlans = [
  tote,
  inTheShop('drill-battery-wall', 'Power tool & battery rack'),
  inTheShop('file-cabinet-workbench', 'File cabinet workbench'),
];

/** Opens the cards with the API listing `list`; every plan's default build is the recorded TW-GC-01. */
async function open(page: Page, list: unknown[] = threePlans) {
  const asked: string[] = [];
  page.on('request', (r) => r.method() === 'POST' && asked.push(new URL(r.url()).pathname));
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: list }));
  await page.route('**/api/v1/plans/*/configure', (route) => route.fulfill({ json: build }));
  await page.goto('/plan-cards-test');
  await expect(page.locator('app-plan-card').first()).toBeVisible();
  return asked;
}

/** Scrolls each live card into view in turn (a picture is only drawn once its card is near) until its picture is there. */
async function drawAll(page: Page) {
  for (const card of await page.locator('app-plan-card').all()) {
    await card.scrollIntoViewIfNeeded();
    if (await card.locator('app-parts-viewer').count()) await expect(card.locator('img')).toBeVisible();
  }
}

const sidewaysScroll = (page: Page) =>
  page.evaluate((w) => Math.max(0, document.documentElement.scrollWidth - w), page.viewportSize()!.width);

test('ST01_AC1 the tote wall card shows its tag, name, blurb, a picture of the default build and a button that opens the plan', async ({
  page,
}) => {
  await open(page);
  const card = page.locator('app-plan-card').first();
  await drawAll(page);

  await expect(card.getByText('Ready to plan')).toBeVisible();
  await expect(card.getByRole('heading', { name: tote.name })).toBeVisible();
  await expect(card.getByText(tote.summary)).toBeVisible();
  const picture = card.getByRole('img', { name: `Model of the ${tote.name}` });
  await expect(picture).toBeVisible();
  // A real drawing: a picture with the build's wood and totes in it, not an empty one.
  const drawn = await picture.evaluate(async (img: HTMLImageElement) => {
    await img.decode();
    const c = new OffscreenCanvas(img.naturalWidth, img.naturalHeight).getContext('2d')!;
    c.drawImage(img, 0, 0);
    const { data } = c.getImageData(0, 0, img.naturalWidth, img.naturalHeight);
    return data.filter((_, i) => i % 4 === 3 && data[i] > 0).length;
  });
  expect(drawn).toBeGreaterThan(2000);

  await card.getByRole('link', { name: 'Plan your build' }).click();
  await expect(page).toHaveURL(/\/tote-wall$/);
});

test('ST01_AC1 the picture takes no drags: it does not turn, and a sideways drag leaves it as it was', async ({
  page,
  isMobile,
}) => {
  test.skip(isMobile, 'a mouse drag is a desktop check; the phone swipe is the same code path');
  await open(page);
  await drawAll(page);
  const picture = page.locator('app-plan-card').first().locator('img');
  const before = await picture.screenshot();
  const box = (await picture.boundingBox())!;

  await page.mouse.move(box.x + box.width * 0.3, box.y + box.height / 2);
  await page.mouse.down();
  await page.mouse.move(box.x + box.width * 0.8, box.y + box.height / 2, { steps: 8 });
  await page.mouse.up();
  await page.waitForTimeout(500);

  expect((await picture.screenshot()).equals(before)).toBe(true);
});

test('ST01_AC2 cards for plans in the shop show a tag, name, blurb and drawing, with no button and no link', async ({ page }) => {
  await open(page);
  const shop = page.locator('app-plan-card').filter({ hasText: 'In the shop' });

  await expect(shop).toHaveCount(2);
  await expect(shop.getByText('Plan being drawn up now.')).toHaveCount(2);
  await expect(shop.getByRole('heading')).toHaveText(['Power tool & battery rack', 'File cabinet workbench']);
  await expect(shop.getByRole('img', { name: /wall rack with a battery shelf/ })).toBeVisible();
  await expect(shop.getByRole('img', { name: /workbench top resting on two three-drawer file cabinets/ })).toBeVisible();
  await expect(shop.getByRole('link')).toHaveCount(0);
  await expect(shop.getByRole('button')).toHaveCount(0);
  // The whole picture panel at 85% strength; the words under it are not dimmed.
  await expect(shop.first().locator('.panel')).toHaveCSS('opacity', '0.85');
  await expect(shop.first().locator('.text')).toHaveCSS('opacity', '1');
});

test('ST01_AC3 the default build is asked for once, however many cards and readers want it', async ({ page }) => {
  const asked = await open(page);
  await drawAll(page);
  expect(asked.filter((path) => path.endsWith('/configure'))).toEqual(['/api/v1/plans/tote-wall/configure']);
});

test('ST01_AC6 with three live cards, none of the pictures keeps a 3D drawing surface (at most one is allowed)', async ({ page }) => {
  await open(page, [tote, { ...tote, id: 'second-plan', name: 'Second plan' }, { ...tote, id: 'third-plan', name: 'Third plan' }]);
  await drawAll(page);

  await expect(page.locator('app-plan-card img')).toHaveCount(3);
  const held = await page.locator('app-plan-card canvas').evaluateAll(
    (canvases) =>
      canvases.filter((c) => {
        const gl = (c as HTMLCanvasElement).getContext('webgl2'); // the one it was drawn with, or null if it never had one
        return gl && !gl.isContextLost();
      }).length,
  );
  expect(held).toBeLessThanOrEqual(1);
});

test('ST01_AC7 the cards show in full, the button is at least 44 px tall and nothing scrolls sideways', async ({ page, isMobile }, info) => {
  await open(page);
  await drawAll(page);
  await page.evaluate(() => scrollTo(0, 0));
  const cards = await page.locator('app-plan-card').all();
  const boxes = await Promise.all(cards.map(async (c) => (await c.boundingBox())!));
  const width = page.viewportSize()!.width;

  for (const b of boxes) {
    expect(b.x).toBeGreaterThanOrEqual(0);
    expect(b.x + b.width).toBeLessThanOrEqual(width);
  }
  if (isMobile) {
    // One column, each card the width of the page less its 16 px margins; the picture is 320:200 inside its panel.
    expect(boxes.map((b) => Math.round(b.width))).toEqual([width - 32, width - 32, width - 32]);
    expect(boxes[1].y).toBeGreaterThan(boxes[0].y + boxes[0].height - 1);
    const picture = (await cards[0].locator('.picture').boundingBox())!;
    expect(picture.width / picture.height).toBeCloseTo(320 / 200, 1);
  } else {
    expect(new Set(boxes.map((b) => Math.round(b.y))).size).toBe(1); // all three in one row
  }
  const button = (await cards[0].getByRole('link', { name: 'Plan your build' }).boundingBox())!;
  expect(button.height).toBeGreaterThanOrEqual(44);
  expect(await sidewaysScroll(page)).toBe(0);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-cards.png`, fullPage: true });
});

test('ST01_AC7 phone: nothing is wider than the screen at 360 and 375', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  for (const width of [375, 360]) {
    await page.setViewportSize({ width, height: 812 });
    await open(page);
    await drawAll(page);
    expect(await sidewaysScroll(page)).toBe(0);
    await page.unrouteAll();
  }
});
