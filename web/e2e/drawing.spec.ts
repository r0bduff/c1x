// EP-Drawings/ST-01: the flat drawing in a real browser, on a page that holds nothing else (/drawing-test).
// Screenshots: test-results/shots/<size>-drawing.png.
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import type { Page } from '@playwright/test';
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

test('ST01_AC1 the default build draws 56 lumber shapes and 20 dashed outlines, and nothing else', async ({ page }) => {
  const svg = await open(page);
  expect(await svg.locator('polygon.reference').count()).toBe(20);
  expect(await svg.locator('polygon:not(.reference)').count()).toBe(56);
  expect(await svg.locator('*').evaluateAll((all) => all.filter((e) => !['polygon', 'line'].includes(e.tagName)).length)).toBe(0);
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
  await expect(svg).toHaveAttribute('aria-label', 'Front elevation, 91 1/2" wide by 84 1/2" tall');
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
