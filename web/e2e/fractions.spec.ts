// EP-Configurator/ST-07: fractions drawn as fractions on /tote-wall, in a real browser at phone and desktop size:
// the summary, a dimension line's label and a tote's pop-up. Also takes the PR pictures (test-results/shots/).
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { showView } from './helpers';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

const TOTE = 'tote-b2-r4'; // clear of a phone's bottom sheet

async function open(page: Page) {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/tote-wall');
  const canvas = page.locator('section.model app-parts-viewer canvas[data-ready]');
  await page.locator('section.model app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
  await expect(canvas).toBeVisible();
  await showView(page, '3D');
  await page.waitForTimeout(300);
  return canvas;
}

/** The drawn length inside `scope`: its API text, the numerator's and denominator's sizes, and whether they touch their neighbours. */
async function measure(scope: Locator) {
  return scope.locator('[role="img"]').first().evaluate((drawn) => {
    const box = (e: Element) => e.getBoundingClientRect();
    const num = box(drawn.querySelector('.num')!);
    const slash = box(drawn.querySelector('.slash')!);
    const den = box(drawn.querySelector('.den')!);
    const mark = document.createRange(); // the inch mark after the fraction
    mark.selectNodeContents(drawn.lastChild!);
    const inch = mark.getBoundingClientRect();
    return {
      name: drawn.getAttribute('aria-label'),
      numHeight: num.height,
      denHeight: den.height,
      gaps: [slash.left - num.right, den.left - slash.right, inch.left - den.right],
      raised: num.top < den.top,
      lines: drawn.getClientRects().length, // 1: the whole number and its fraction stay on one line
    };
  });
}

async function check(scope: Locator, name: string) {
  const m = await measure(scope);
  expect(m.name).toBe(name);
  expect(m.numHeight).toBeGreaterThanOrEqual(9);
  expect(m.denHeight).toBeGreaterThanOrEqual(9);
  expect(m.raised).toBe(true);
  expect(m.lines).toBe(1);
  for (const gap of m.gaps) expect(gap).toBeGreaterThanOrEqual(-0.5); // never over the next character
}

const sidewaysScroll = (page: Page) =>
  page.evaluate((w) => Math.max(0, document.documentElement.scrollWidth - w), page.viewportSize()!.width);

test('ST07_AC2 ST07_AC5 the summary draws 91 1/2" with a built-up fraction, big enough on a phone', async ({ page }, info) => {
  await open(page);
  const summary = page.locator('.summary');
  await check(summary, '91 1/2"');
  await expect(summary.locator('.frac')).toHaveCount(3); // width, height, depth
  await expect(summary).toContainText('20 Totes');
  expect(await sidewaysScroll(page)).toBe(0);
  await summary.screenshot({ path: `test-results/shots/${info.project.name}-fractions-summary.png` });
});

test('ST07_AC4 the summary copies as the API text', async ({ page }) => {
  await open(page);
  const copied = await page.locator('.summary [role="img"]').first().evaluate((el) => {
    const range = document.createRange();
    range.selectNodeContents(el);
    getSelection()!.removeAllRanges();
    getSelection()!.addRange(range);
    return getSelection()!.toString();
  });
  expect(copied).toBe('91 1/2"');
});

test('ST07_AC3 ST07_AC5 a dimension line label draws its fraction the same way', async ({ page }, info) => {
  const canvas = await open(page);
  const label = page.locator('section.model app-parts-viewer .dimension').first();
  await expect(label).toHaveCSS('opacity', '1');
  await check(label, '91 1/2"');
  expect(await sidewaysScroll(page)).toBe(0);
  await canvas.screenshot({ path: `test-results/shots/${info.project.name}-fractions-dimension.png` });
});

test("ST07_AC3 ST07_AC5 a tapped tote's pop-up draws its fractions the same way", async ({ page, isMobile }, info) => {
  const canvas = await open(page);
  await showView(page, 'Front');
  await page.waitForTimeout(300);
  await canvas.evaluate((el, id) => el.dispatchEvent(new CustomEvent('c1x:locate', { detail: id })), TOTE);
  const [x, y] = (await canvas.getAttribute('data-at'))!.split(',').map(Number);
  const box = (await canvas.boundingBox())!;
  if (isMobile) await page.touchscreen.tap(box.x + x, box.y + y);
  else await page.mouse.click(box.x + x, box.y + y);

  const popup = page.getByRole('dialog');
  await expect(popup).toBeVisible();
  await check(popup, '20 1/4"');
  await expect(popup.locator('.frac')).toHaveCount(2); // 30" deep has none
  await expect(popup).toContainText('20 1/4" wide × 30" deep × 14 1/2" tall');
  expect(await sidewaysScroll(page)).toBe(0);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-fractions-popup.png` });
});
