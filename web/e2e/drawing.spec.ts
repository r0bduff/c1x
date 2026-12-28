// EP-Drawings/ST-01: the flat drawing in a real browser, on a page that holds nothing else (/drawing-test).
// Screenshots: test-results/shots/<size>-drawing.png.
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import { swipe } from './helpers';

/** The page is `main` with 16 px (phone) or 40 px (desktop) either side: 375 → 343 and 1280 → 1200. */
const roomOf = (isMobile: boolean) => (isMobile ? 343 : 1200);

async function open(page: Page) {
  await page.goto('/drawing-test');
  const svg = page.locator('app-plan-drawing svg');
  await expect(svg).toBeVisible();
  return svg;
}

const sidewaysScroll = (page: Page) =>
  page.evaluate((w) => Math.max(0, document.documentElement.scrollWidth - w), page.viewportSize()!.width);

test('ST01_AC1 the default build draws 56 lumber shapes and 20 dashed outlines, and nothing else but its dimensions', async ({ page }) => {
  const svg = await open(page);
  expect(await svg.locator('polygon.reference').count()).toBe(20);
  expect(await svg.locator('polygon:not(.reference)').count()).toBe(56);
  // ST-02 adds the dimension groups: their lines, paper gaps and text.
  expect(await svg.locator('*').evaluateAll((all) => all.filter((e) => !['polygon', 'line', 'g', 'rect', 'text', 'tspan'].includes(e.tagName)).length)).toBe(0);
});

test('ST01_AC7 colours come from the brand tokens, reference outlines are dashed and unfilled, lines are 1 px', async ({ page }) => {
  const svg = await open(page);
  const look = await svg.evaluate((el) => {
    const token = (name: string) => {
      const probe = document.createElement('div');
      probe.style.color = `var(${name})`;
      document.body.append(probe);
      const colour = getComputedStyle(probe).color;
      probe.remove();
      return colour;
    };
    const of = (selector: string) => {
      const style = getComputedStyle(el.querySelector(selector)!);
      return {
        fill: style.fill,
        stroke: style.stroke,
        width: style.strokeWidth,
        dash: style.strokeDasharray,
        effect: style.vectorEffect,
      };
    };
    return {
      pine: token('--pine'),
      graphite: token('--graphite'),
      lumber: of('polygon.lumber'),
      treated: of('polygon.lumber-treated'),
      reference: of('polygon.reference'),
      floor: of('line'),
    };
  });
  expect(look.lumber.fill).toBe(look.pine);
  expect(look.treated.fill).not.toBe(look.lumber.fill);
  for (const line of [look.lumber, look.treated, look.reference, look.floor]) {
    expect(line.stroke).toBe(look.graphite);
    expect(line.width).toBe('1px');
    expect(line.effect).toBe('non-scaling-stroke');
  }
  expect(look.reference.fill).toBe('none');
  expect(look.reference.dash).not.toBe('none');
  expect(look.lumber.dash).toBe('none');
});

test('ST01_AC8 the drawing is as wide as the room it was given, in the build\'s proportions, and redraws when it changes', async ({ page, isMobile }) => {
  const svg = await open(page);
  expect((await svg.boundingBox())!.width).toBeCloseTo(roomOf(isMobile), 1);

  // The lumber alone (not the margins) is 91 1/2 wide by 84 1/2 tall.
  const lumber = await svg.locator('polygon:not(.reference)').evaluateAll((all) => {
    const boxes = all.map((p) => (p as SVGGraphicsElement).getBBox());
    const [x0, x1] = [Math.min(...boxes.map((b) => b.x)), Math.max(...boxes.map((b) => b.x + b.width))];
    const [y0, y1] = [Math.min(...boxes.map((b) => b.y)), Math.max(...boxes.map((b) => b.y + b.height))];
    return { width: x1 - x0, height: y1 - y0 };
  });
  expect(lumber.width / lumber.height).toBeCloseTo(91.5 / 84.5, 2);

  await page.setViewportSize({ width: isMobile ? 360 : 1000, height: 800 }); // a phone turned or a window resized
  await expect.poll(async () => (await svg.boundingBox())!.width).toBeCloseTo(isMobile ? 328 : 920, 1);
});

test('ST01_AC9 one image with a text name, and nothing inside it can be focused', async ({ page }) => {
  const svg = await open(page);
  await expect(svg).toHaveAttribute('role', 'img');
  await expect(svg).toHaveAttribute('aria-label', /^Front elevation, 91 1\/2" wide by 84 1\/2" tall/); // ST-02 adds the rail heights after it
  expect(await svg.locator('a, button, [tabindex]').count()).toBe(0);
});

test('ST01_AC13 no sideways scroll at 375 and 360, and no console errors', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  for (const width of [375, 360]) {
    await page.setViewportSize({ width, height: 812 });
    await open(page);
    expect(await sidewaysScroll(page), `extra width at ${width}`).toBe(0);
  }
});

test('ST01_AC13 a vertical swipe over the drawing scrolls the page', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  const svg = await open(page);
  await page.evaluate(() => (document.body.style.paddingBottom = '2000px')); // the page alone is shorter than the screen
  const box = (await svg.boundingBox())!;
  const x = box.x + box.width / 2;
  await swipe(page, { x, y: box.y + box.height * 0.8 }, { x, y: box.y + box.height * 0.8 - 200 });
  await expect.poll(() => page.evaluate(() => window.scrollY)).toBeGreaterThan(50);
});

test('ST01_AC13 screenshot of the front view', async ({ page }) => {
  const svg = await open(page);
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-drawing.png`, fullPage: true, clip: { ...(await svg.boundingBox())!, x: 0, width: page.viewportSize()!.width } });
});

// ---- EP-Drawings/ST-02: sizes, rail heights and limit lines. Screenshots: test-results/shots/<size>-drawing-sizes.png and -drawing-limit.png.

/** Every label's box, the drawing's box and every part's box, in page pixels. */
async function boxes(svg: Locator) {
  return svg.evaluate((el) => {
    const rect = (e: Element) => {
      const r = e.getBoundingClientRect();
      return { x0: r.left, x1: r.right, y0: r.top, y1: r.bottom, text: e.textContent?.trim() ?? '' };
    };
    return {
      drawing: rect(el),
      labels: [...el.querySelectorAll('text')].map(rect),
      parts: [...el.querySelectorAll('polygon')].map(rect),
    };
  });
}
const meet = (a: { x0: number; x1: number; y0: number; y1: number }, b: typeof a) => a.x0 < b.x1 && b.x0 < a.x1 && a.y0 < b.y1 && b.y0 < a.y1;

test('ST02_AC1 the default build is labelled 91 1/2" under, 84 1/2" on the right and five rail heights', async ({ page }) => {
  const svg = await open(page);
  expect(await svg.locator('text').allTextContents()).toEqual(['91 1/2"', '84 1/2"', '15 7/8"', '31 7/8"', '47 7/8"', '63 7/8"', '79 7/8"']);
});

test('ST02_AC6 dimension lines are solid orange 1.5 px, labels are 12 px mono on a paper gap', async ({ page }) => {
  const svg = await open(page);
  const look = await svg.evaluate((el) => {
    const token = (name: string) => {
      const probe = document.createElement('div');
      probe.style.color = `var(${name})`;
      document.body.append(probe);
      const colour = getComputedStyle(probe).color;
      probe.remove();
      return colour;
    };
    const line = getComputedStyle(el.querySelector('g.size line')!);
    const text = getComputedStyle(el.querySelector('g.size text')!);
    return {
      orange: token('--orange'),
      paper: token('--paper'),
      stroke: line.stroke,
      width: line.strokeWidth,
      dash: line.strokeDasharray,
      gap: getComputedStyle(el.querySelector('g.size rect')!).fill,
      size: text.fontSize,
      family: text.fontFamily,
    };
  });
  expect(look.stroke).toBe(look.orange);
  expect(look.width).toBe('1.5px');
  expect(look.dash).toBe('none');
  expect(look.gap).toBe(look.paper);
  expect(look.size).toBe('12px');
  expect(look.family).toContain('IBM Plex Mono');
});

test('ST02_AC12 every label is inside the drawing, at least 12 px tall, touches no other label and no part', async ({ page }) => {
  const svg = await open(page);
  const { drawing, labels, parts } = await boxes(svg);
  expect(labels).toHaveLength(7);
  labels.forEach((l, i) => {
    expect(l.x0, l.text).toBeGreaterThanOrEqual(drawing.x0);
    expect(l.x1, l.text).toBeLessThanOrEqual(drawing.x1);
    expect(l.y0, l.text).toBeGreaterThanOrEqual(drawing.y0);
    expect(l.y1, l.text).toBeLessThanOrEqual(drawing.y1);
    // A turned label is 12+ px wide on the page and a flat one 12+ px tall: its short side is the text's height.
    expect(Math.min(l.x1 - l.x0, l.y1 - l.y0), `${l.text} height`).toBeGreaterThanOrEqual(12);
    labels.slice(i + 1).forEach((o) => expect(meet(l, o), `${l.text} meets ${o.text}`).toBe(false));
    parts.forEach((p) => expect(meet(l, p), `${l.text} touches a part`).toBe(false));
  });
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-drawing-sizes.png`, fullPage: true, clip: { ...(await svg.boundingBox())!, x: 0, width: page.viewportSize()!.width } });
});

test('DF004_AC2 labels draw built-up fractions, fit inside the drawing and meet nothing, with no sideways scroll (also at 360)', async ({ page, isMobile }) => {
  for (const width of isMobile ? [375, 360] : [1280]) {
    await page.setViewportSize({ width, height: 812 });
    const svg = await open(page);
    expect(await svg.locator('text tspan.n').count(), 'raised numerators and lowered denominators').toBe(14);
    const { drawing, labels, parts } = await boxes(svg);
    labels.forEach((l, i) => {
      expect(l.x0, l.text).toBeGreaterThanOrEqual(drawing.x0);
      expect(l.x1, l.text).toBeLessThanOrEqual(drawing.x1);
      labels.slice(i + 1).forEach((o) => expect(meet(l, o), `${l.text} meets ${o.text}`).toBe(false));
      parts.forEach((p) => expect(meet(l, p), `${l.text} touches a part`).toBe(false));
    });
    expect(await sidewaysScroll(page), `extra width at ${width}`).toBe(0);
    await page.screenshot({ path: `test-results/shots/${test.info().project.name}-drawing-fractions-${width}.png`, fullPage: true });
  }
});

test('ST02_AC12 a failing max height draws a dashed red line at 72 in marked "over", and the build stays whole', async ({ page }) => {
  const recorded = JSON.parse(readFileSync(join(__dirname, '../src/testing/fixtures/tote-wall-default.json'), 'utf8'));
  recorded.checks.push({
    code: 'MAX_HEIGHT', status: 'warn', title: 'Too tall', detail: null, inputKey: 'rows', view: 'front',
    limit: { axis: 'y', value: 72, valueText: '72"', label: 'Max height' }, values: {},
  });
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({ json: recorded }));
  const svg = await open(page);
  const line = svg.locator('g.over');
  await expect(line.locator('text')).toHaveText('Max height 72" over');
  const style = await line.locator('line').evaluate((el) => {
    const s = getComputedStyle(el);
    const probe = document.createElement('div');
    probe.style.color = 'var(--cut-red)';
    document.body.append(probe);
    const red = getComputedStyle(probe).color;
    probe.remove();
    return { stroke: s.stroke, red, dashed: s.strokeDasharray !== 'none' };
  });
  expect(style.stroke).toBe(style.red);
  expect(style.dashed).toBe(true);
  const { drawing, parts, labels } = await boxes(svg);
  expect(Math.min(...parts.map((p) => p.y0))).toBeGreaterThanOrEqual(drawing.y0);
  const words = labels.find((l) => l.text.startsWith('Max height'))!;
  expect([words.x0 >= drawing.x0, words.x1 <= drawing.x1, words.y0 >= drawing.y0, words.y1 <= drawing.y1]).toEqual([true, true, true, true]);
  await page.screenshot({ path: `test-results/shots/${test.info().project.name}-drawing-limit.png`, fullPage: true, clip: { ...(await svg.boundingBox())!, x: 0, width: page.viewportSize()!.width } });
});

// AC12: three.js lives in the lazily loaded viewer chunks; the drawing's chunk and everything it loads first must not hold it.
test('ST01_AC12 the drawing is in its own chunk with no three.js, and the first download does not hold it', async ({ isMobile }) => {
  test.skip(isMobile, 'reads the build, once');
  const dist = join(__dirname, '../dist/web/browser');
  const read = (file: string) => readFileSync(join(dist, file), 'utf8');
  const files = readdirSync(dist).filter((f) => f.endsWith('.js'));
  /** The file and every file it loads before it can run (static imports only; a dynamic import() is later). */
  const loadedWith = (file: string, seen = new Set<string>()): Set<string> => {
    if (seen.has(file)) return seen;
    seen.add(file);
    for (const m of read(file).matchAll(/(?:\bfrom|\bimport)\s*["']\.\/([^"']+\.js)["']/g)) loadedWith(m[1], seen);
    return seen;
  };

  const drawing = files.filter((f) => read(f).includes('Nothing to draw yet.'));
  expect(drawing).toHaveLength(1);
  for (const file of loadedWith(drawing[0])) {
    expect(read(file), `${file} (loaded with the drawing)`).not.toContain('WebGLRenderer');
  }
  const first = loadedWith(files.find((f) => f.startsWith('main-'))!);
  expect([...first].filter((f) => read(f).includes('Nothing to draw yet.'))).toEqual([]);
});

test('production: the drawing test page is a 404', async ({ page }) => {
  await page.route('**/api/v1/health', (route) => route.fulfill({ json: { status: 'ok', environment: 'Production', version: '0.7.0' } }));
  await page.goto('/drawing-test');
  await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
});
