// EP-Site-Shell/ST-02: the shared pieces in styles.css (chips, buttons, links, text-page frame), measured in the
// built app at both sizes. No page uses them yet, so the test puts a sample of each on the home page and
// reads the browser's computed styles. Screenshots: test-results/shots/<size>-shared-look.png.
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';

const sample = `
<main id="look" class="page-narrow text-page">
  <header class="text-page-head">
    <span class="type-label eyebrow">The fine print</span>
    <h1 class="display display-xl">Legal</h1>
    <span class="text-page-meta">Effective December 1, 2026</span>
    <nav class="jump-pills" aria-label="On this page">
      <a class="jump-pill" href="#look-safety">Safety</a><a class="jump-pill" href="#look-terms">Terms</a>
    </nav>
  </header>
  <p>
    <span class="chip chip-ready">Ready</span>
    <span class="chip chip-shop">In the shop</span>
  </p>
  <p>
    <a class="btn btn-orange" href="#look">Orange</a>
    <a class="btn btn-black" href="#look">Black</a>
    <a class="btn btn-outline" href="#look">Outlined</a>
    <a class="btn btn-orange btn-compact" href="#look">Compact</a>
  </p>
  <section class="text-page-section" id="look-safety">
    <h2>Safety</h2>
    <h3>Check before you cut</h3>
    <p>Measure your own space first. Questions? <a id="look-link" href="#look">Email support</a>.</p>
  </section>
  <section class="text-page-section" id="look-terms">
    <h2>Terms of use</h2>
    <p>By using C1X you agree to these terms.</p>
  </section>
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

test('ST02_AC2 Ready chip is orange with black text, In the shop chip is dashed with graphite text', async ({ page }) => {
  const look = await open(page);
  const ready = look.getByText('Ready', { exact: true });
  const shop = look.getByText('In the shop', { exact: true });
  await expect(ready).toBeVisible();
  await expect(shop).toBeVisible();

  expect(await style(ready, 'background-color')).toBe('rgb(244, 122, 60)'); // --orange
  expect(await style(ready, 'color')).toBe('rgb(0, 0, 0)'); // --on-orange
  expect(await style(shop, 'border-top-style')).toBe('dashed');
  expect(await style(shop, 'border-top-color')).toBe('rgb(138, 140, 144)'); // --border-strong
  expect(await style(shop, 'color')).toBe('rgb(85, 87, 91)'); // --graphite
  for (const chip of [ready, shop]) {
    expect(await style(chip, 'font-size')).toBe('12px');
    expect(await style(chip, 'font-family')).toContain('IBM Plex Mono');
  }
  // Same box either way, so a row of both lines up.
  expect((await ready.boundingBox())!.height).toBe((await shop.boundingBox())!.height);
});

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

test('ST02_AC5 the text-page frame is at most 760 px, pads 32 px (16 on a phone), rules its sections, no sideways scroll', async ({ page, isMobile }) => {
  const look = await open(page);
  expect((await look.boundingBox())!.width).toBeLessThanOrEqual(760);
  expect(await style(look, 'padding-left')).toBe(isMobile ? '16px' : '32px');
  expect(await style(look, 'padding-right')).toBe(isMobile ? '16px' : '32px');
  for (const section of await look.locator('.text-page-section').all()) {
    expect(await style(section, 'border-top-width')).toBe('1px');
    expect(await style(section, 'border-top-color')).toBe('rgb(217, 215, 208)'); // --hairline
  }
  expect(await look.locator('.text-page-section h2').first().evaluate((h) => getComputedStyle(h).fontSize)).toBe('44px');
  expect(await look.locator('.text-page-section p').first().evaluate((p) => getComputedStyle(p).lineHeight)).toBe('27px');
  for (const pill of await look.locator('.jump-pill').all()) {
    expect((await pill.boundingBox())!.height).toBe(40);
    expect(await style(pill, 'background-color')).toBe('rgb(236, 232, 223)'); // --paper-tint
  }
  const extra = await page.evaluate(
    (width) => Math.max(0, document.documentElement.scrollWidth - width),
    page.viewportSize()!.width,
  );
  expect(extra).toBe(0);

  await look.screenshot({ path: `test-results/shots/${test.info().project.name}-shared-look.png` });
});
