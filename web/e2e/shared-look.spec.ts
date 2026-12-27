// EP-Site-Shell/ST-02: the shared pieces in styles.css (buttons, links), measured in the
// built app at both sizes. No page uses them yet, so the test puts a sample of each on the home page and
// reads the browser's computed styles.
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';

const sample = `
<main id="look">
  <p>
    <a class="btn btn-orange" href="#look">Orange</a>
    <a class="btn btn-black" href="#look">Black</a>
    <a class="btn btn-outline" href="#look">Outlined</a>
    <a class="btn btn-orange btn-compact" href="#look">Compact</a>
  </p>
  <p>Measure your own space first. Questions? <a id="look-link" href="#look">Email support</a>.</p>
</main>`;

async function open(page: Page): Promise<Locator> {
  await page.goto('/');
  await expect(page.locator('h1').first()).toBeVisible();
  await page.evaluate((html) => document.body.insertAdjacentHTML('beforeend', html), sample);
  return page.locator('#look');
}

/** One computed style of an element, e.g. style(chip, 'color'). */
const style = (el: Locator, prop: string) =>
  el.evaluate((node, p) => getComputedStyle(node).getPropertyValue(p), prop);

/** WCAG contrast ratio of two "rgb(r, g, b)" strings. */
function contrast(a: string, b: string): number {
  const light = (rgb: string) => {
    const [r, g, bl] = rgb.match(/\d+/g)!.map((n) => {
      const c = Number(n) / 255;
      return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
    });
    return 0.2126 * r + 0.7152 * g + 0.0722 * bl;
  };
  const [hi, lo] = [light(a), light(b)].sort((x, y) => y - x);
  return (hi + 0.05) / (lo + 0.05);
}

test('ST02_AC3 orange, black and outlined buttons are 48 px (44 px compact), text on orange is black', async ({ page }) => {
  const look = await open(page);
  for (const [name, height] of [['Orange', 48], ['Black', 48], ['Outlined', 48], ['Compact', 44]] as const) {
    const button = look.getByRole('link', { name, exact: true });
    expect((await button.boundingBox())!.height, name).toBe(height);
  }
  expect(await style(look.getByRole('link', { name: 'Orange' }), 'color')).toBe('rgb(0, 0, 0)');
  expect(await style(look.getByRole('link', { name: 'Compact' }), 'color')).toBe('rgb(0, 0, 0)');
  expect(await style(look.getByRole('link', { name: 'Black' }), 'background-color')).toBe('rgb(0, 0, 0)');
  expect(await style(look.getByRole('link', { name: 'Outlined' }), 'border-top-width')).toBe('1px');
});

test('ST02_AC4 a text link is orange-ink, turns black on hover and on keyboard focus, and shows the ring', async ({ page }) => {
  const look = await open(page);
  const link = look.locator('#look-link');
  expect(await style(link, 'color')).toBe('rgb(168, 74, 26)'); // --orange-ink
  expect(contrast(await style(link, 'color'), await style(page.locator('body'), 'background-color'))).toBeGreaterThanOrEqual(4.5);

  await page.keyboard.press('Tab'); // the page has had a key press, so focus shows its ring
  await link.focus();
  expect(await style(link, 'color')).toBe('rgb(0, 0, 0)');
  expect(await style(link, 'outline-width')).toBe('2px');
  expect(await style(link, 'outline-offset')).toBe('2px');
  expect(await style(link, 'outline-color')).toBe('rgb(168, 74, 26)');
  await link.blur();
  expect(await style(link, 'color')).toBe('rgb(168, 74, 26)');

  await link.hover();
  expect(await style(link, 'color')).toBe('rgb(0, 0, 0)');
});
