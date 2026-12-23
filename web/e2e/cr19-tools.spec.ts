// EP-Model-Viewer/CR-19: the API's recorded test plan (EP-Plan-Engine CR-38), with the tool requests answered from
// the recorded tool files.
import type { Locator, Page } from '@playwright/test';
import { join } from 'node:path';
import { readFileSync } from 'node:fs';
import { expect, savedAs, test } from './fixtures';
import { DRAW_LIMIT, giveModel, settled, showView } from './helpers';

const recorded = join(__dirname, '../../tests/Plans.Api.Tests/Fixtures/CR38');
const plan = JSON.parse(readFileSync(join(recorded, 'tools-and-looks.json'), 'utf8'));
const TOOLS = ['miter-saw-12-slider', 'shop-vac-16gal'];

/** Serves the test plan and its tools; returns the tool requests as they are made. */
async function servePlan(page: Page, build: object = plan): Promise<string[]> {
  const asked: string[] = [];
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({ json: build }));
  await page.route('**/api/v1/tools/*', (route) => {
    const id = new URL(route.request().url()).pathname.split('/').pop()!;
    asked.push(id);
    return route.fulfill({ path: join(recorded, `${id}.json`) });
  });
  return asked;
}

/** Turns to a preset and waits until it is drawn: on a slow machine the canvas still holds the view before. */
async function turn(canvas: Locator, view: '3D' | 'Front' | 'Top', yaw: number): Promise<void> {
  await showView(canvas.page(), view);
  await expect.poll(() => canvas.evaluate((el) => {
    el.dispatchEvent(new CustomEvent('c1x:camera'));
    const { x, z } = JSON.parse(el.getAttribute('data-direction')!);
    return Math.atan2(x, z);
  })).toBeCloseTo(yaw, 5);
}

test('CR19_AC7 the test plan draws its tools and new looks within 3 seconds', async ({ page }, info) => {
  const asked = await servePlan(page);
  const start = Date.now();
  const files = TOOLS.map((id) => page.waitForResponse(`**/api/v1/tools/${id}`));
  await page.goto('/tote-wall');
  const canvas = page.locator('section.model canvas');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  await Promise.all(files.map(async (response) => (await response).finished()));
  // Two frames after the files are in, the tools have taken their boxes' places. Response headers alone are too early.
  await page.evaluate(() => new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))));
  expect(Date.now() - start).toBeLessThan(DRAW_LIMIT);

  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });
  await turn(canvas, '3D', 0.5);
  await settled(canvas);
  await page.screenshot({ path: info.outputPath('plan-view.png') });
  expect([...asked].sort()).toEqual(TOOLS);

  // The tools stand on the recorded sheets and boxes, so the new looks get a picture of their own, from above.
  const flat = plan.parts.filter((p: { shape: string }) => p.shape !== 'tool');
  await giveModel(canvas, { parts: flat, extent: { ...plan.extent, size: { x: 40, y: 0.5, z: 8 } } });
  await turn(canvas, 'Top', 0);
  await settled(canvas);
  await canvas.screenshot({ path: info.outputPath('new-looks.png') });
});

test('CR19_AC1 a page with several viewers asks for each tool once', async ({ page }, info) => {
  const steps = [1, 2].map((number) => ({ ...plan.steps[0], number, caption: `Place the parts ${number}` }));
  const parts = plan.parts.map((p: { id: string }) => (p.id === 'vac' ? { ...p, step: 2 } : p));
  const asked = await servePlan(page, { ...plan, parts, steps });
  await savedAs(page, plan.plan.id);
  await page.goto('/tote-wall/build');
  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });
  for (const step of ['#step-1', '#step-2']) {
    await page.locator(step).scrollIntoViewIfNeeded();
    await expect(page.locator(`${step} img.still`)).toBeVisible();
    await page.locator(step).screenshot({ path: info.outputPath(`${step.slice(1)}.png`) });
  }
  expect([...asked].sort()).toEqual(TOOLS);
});

test('CR19 the model keeps drawing when a stale off-screen report arrives with the on-screen one', async ({ page }) => {
  // What a busy machine does now and then, done every time: two changes in one callback, the older first.
  await page.addInitScript(() => {
    window.IntersectionObserver = class extends window.IntersectionObserver {
      constructor(callback: IntersectionObserverCallback, options?: IntersectionObserverInit) {
        super((entries, observer) => callback(
          [{ isIntersecting: false, target: entries[0].target } as IntersectionObserverEntry, ...entries], observer,
        ), options);
      }
    };
  });
  await servePlan(page);
  await page.goto('/tote-wall');
  const canvas = page.locator('section.model canvas');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  await turn(canvas, 'Front', 0); // only a drawn frame moves the camera
});

test('CR19 tapping a tool highlights the whole tool', async ({ page, isMobile }, info) => {
  await servePlan(page);
  const files = TOOLS.map((id) => page.waitForResponse(`**/api/v1/tools/${id}`));
  await page.goto('/tote-wall');
  const canvas = page.locator('section.model canvas');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  await Promise.all(files.map(async (response) => (await response).finished()));
  await turn(canvas, 'Front', 0);
  const before = await settled(canvas);

  const at = await canvas.evaluate((el) => {
    el.dispatchEvent(new CustomEvent('c1x:locate', { detail: 'vac' }));
    const [x, y] = el.getAttribute('data-at')!.split(',').map(Number);
    return { x, y };
  });
  if (isMobile) await canvas.tap({ position: at });
  else await canvas.click({ position: at });
  expect((await settled(canvas)).equals(before)).toBe(false);
  await expect(page.getByRole('dialog')).toBeHidden(); // a glow only: the container pop-up would change the picture too
  await canvas.screenshot({ path: info.outputPath('vac-highlighted.png') });
});

// DF-009: the recorded workbench is a locked preview, so its sizes are rounded to 1/2" and the saw shelf's laminate
// and MDF end at the same height.
const bench = JSON.parse(readFileSync(join(__dirname, '../src/testing/fixtures/file-cabinet-workbench-default.json'), 'utf8'));

test('DF009 no box round the saw and vac, and no MDF through the saw shelf laminate', async ({ page }, info) => {
  await servePlan(page);
  const files = TOOLS.map((id) => page.waitForResponse(`**/api/v1/tools/${id}`));
  await page.goto('/tote-wall');
  const canvas = page.locator('section.model canvas');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });

  await giveModel(canvas, bench);
  await Promise.all(files.map(async (response) => (await response).finished()));
  await turn(canvas, '3D', 0.5);
  await settled(canvas);
  await canvas.screenshot({ path: info.outputPath('workbench.png') });

  // The MDF is cut down to the laminate's own height range: its lower edge is rightly brown, and would be counted.
  const byId = (id: string) => bench.parts.find((p: { id: string }) => p.id === id);
  const laminate = byId('station-laminate');
  const mdf = byId('station-shelf');
  const shelf = [
    { ...mdf, thickness: laminate.thickness, min: { ...mdf.min, y: laminate.min.y }, size: { ...mdf.size, y: laminate.size.y } },
    laminate,
  ];
  await giveModel(canvas, { parts: shelf, extent: { ...bench.extent, size: { x: 128, y: 34, z: 25 } } });
  for (const [view, yaw] of [['Top', 0], ['3D', 0.5]] as const) {
    await turn(canvas, view, yaw);
    const picture = await settled(canvas);
    await canvas.screenshot({ path: info.outputPath(`saw-shelf-${view}.png`) });
    expect(await mdfPixels(page, picture), `${view}: MDF-brown pixels`).toBeLessThan(20);
  }
});

/** How many pixels are the MDF's brown: neither the dark laminate, the pale page, nor an orange dimension line. */
const mdfPixels = (page: Page, picture: Buffer) =>
  page.evaluate(async (base64) => {
    const bytes = Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
    const bitmap = await createImageBitmap(new Blob([bytes], { type: 'image/png' }));
    const context = new OffscreenCanvas(bitmap.width, bitmap.height).getContext('2d')!;
    context.drawImage(bitmap, 0, 0);
    const { data } = context.getImageData(0, 0, bitmap.width, bitmap.height);
    let count = 0;
    for (let i = 0; i < data.length; i += 4) {
      const [r, g, b] = [data[i], data[i + 1], data[i + 2]];
      if (r - b > 40 && g - b >= 0.45 * (r - b) && r < 215) count++;
    }
    return count;
  }, picture.toString('base64'));
