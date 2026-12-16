// EP-Drawings/ST-03: the elevation figure on the plan page, in a real browser at phone (375 x 812, touch) and
// desktop (1280 x 800). Screenshots: test-results/shots/<size>-figures.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { swipe } from './helpers';

test.describe.configure({ timeout: 60_000 }); // the page's 3D model draws in software WebGL

async function open(page: Page) {
  await page.goto('/tote-wall');
  const figure = page.locator('app-figure-frame');
  await expect(figure.locator('svg')).toBeVisible();
  return figure;
}

const box = async (page: Page, selector: string) => (await page.locator(selector).first().boundingBox())!;

test('ST03_AC1 the default build shows FIG_01 · Front elevation with its sizes and five rail heights', async ({ page }) => {
  const figure = await open(page);

  await expect(page.locator('app-figure-frame')).toHaveCount(1);
  await expect(figure.locator('figcaption')).toHaveText('FIG_01 · Front elevation');
  await expect(figure.locator('.tag')).toHaveText('FIG_01');
  expect(await figure.locator('svg text').allTextContents()).toEqual(['91 1/2"', '84 1/2"', '15 7/8"', '31 7/8"', '47 7/8"', '63 7/8"', '79 7/8"']);
});

test('ST03_AC6 the frame has a hairline border, the grid, an orange-ink tag and a graphite 12 px mono caption', async ({ page }) => {
  const figure = await open(page);
  const look = await figure.evaluate((host) => {
    const token = (name: string) => {
      const probe = document.createElement('div');
      probe.style.color = `var(${name})`;
      document.body.append(probe);
      const colour = getComputedStyle(probe).color;
      probe.remove();
      return colour;
    };
    const sheet = getComputedStyle(host.querySelector('figure')!);
    const tag = getComputedStyle(host.querySelector('.tag')!);
    const caption = getComputedStyle(host.querySelector('figcaption')!);
    return {
      hairline: token('--hairline'),
      orangeInk: token('--orange-ink'),
      graphite: token('--graphite'),
      border: sheet.borderTopColor,
      borderWidth: sheet.borderTopWidth,
      grid: sheet.backgroundImage,
      tag: { colour: tag.color, mode: tag.writingMode, family: tag.fontFamily },
      caption: { colour: caption.color, size: caption.fontSize, family: caption.fontFamily },
    };
  });
  expect(look.border).toBe(look.hairline);
  expect(look.borderWidth).toBe('1px');
  expect(look.grid).toContain('linear-gradient');
  expect(look.tag.colour).toBe(look.orangeInk);
  expect(look.tag.mode).toBe('vertical-rl');
  expect(look.tag.family).toContain('IBM Plex Mono');
  expect(look.caption.colour).toBe(look.graphite);
  expect(look.caption.size).toBe('12px');
  expect(look.caption.family).toContain('IBM Plex Mono');
});

test('ST03_AC8 phone: model, then the figure, one column, full width, no sideways scroll at 375 and 360', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  for (const width of [375, 360]) {
    await page.setViewportSize({ width, height: 812 });
    await open(page);
    const model = await box(page, '.model');
    const figure = await box(page, 'app-figure-frame');
    expect(figure.y, 'figure below the model').toBeGreaterThanOrEqual(model.y + model.height);
    // It sits in the Dimensions card now (EP-Plan-Page/CR-10): inside the model's column, a card's padding in.
    expect(figure.x, 'inside the column').toBeGreaterThanOrEqual(model.x);
    expect(figure.x + figure.width, 'inside the column').toBeLessThanOrEqual(model.x + model.width);
    expect(figure.width, 'most of the content width').toBeGreaterThan(model.width - 80);
    const svg = await box(page, 'app-figure-frame svg');
    expect(svg.x + svg.width, 'drawing inside the frame').toBeLessThanOrEqual(figure.x + figure.width);
    expect(await page.evaluate(() => document.documentElement.scrollWidth), `sideways scroll at ${width}`).toBe(width);
  }
});

test('ST03_AC8 phone: a vertical swipe over the figure scrolls the page', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  const figure = await open(page);
  await figure.scrollIntoViewIfNeeded();
  await page.evaluate(() => (document.body.style.paddingBottom = '2000px')); // so there is room to scroll
  const before = await page.evaluate(() => window.scrollY);
  const b = (await figure.boundingBox())!;
  const x = b.x + b.width / 2;
  await swipe(page, { x, y: b.y + b.height * 0.8 }, { x, y: b.y + b.height * 0.8 - 200 });
  await expect.poll(() => page.evaluate(() => window.scrollY)).toBeGreaterThan(before + 50);
});

test('ST03_AC8 desktop: the figure sits under the model in the left column', async ({ page, isMobile }) => {
  test.skip(isMobile, 'desktop only');
  await open(page);
  const model = await box(page, '.model');
  const figure = await box(page, 'app-figure-frame');
  const side = await box(page, '.layout > .column:nth-child(2)');

  expect(figure.y).toBeGreaterThanOrEqual(model.y + model.height);
  // In the Dimensions card (EP-Plan-Page/CR-10), beside How it goes together, so about half the model's width.
  expect(figure.x).toBeGreaterThanOrEqual(model.x);
  expect(figure.width).toBeLessThan(model.width);
  expect(side.x).toBeGreaterThanOrEqual(figure.x + figure.width);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(1280);
});

test('ST03_AC8 screenshot of the figure', async ({ page }) => {
  const figure = await open(page);
  await figure.scrollIntoViewIfNeeded();
  await figure.screenshot({ path: `test-results/shots/${test.info().project.name}-figures.png` });
});
