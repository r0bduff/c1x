// EP-Model-Viewer/CR-19: the API's recorded test plan (EP-Plan-Engine CR-38), with the tool requests answered from
// the recorded tool files.
import type { Locator, Page } from '@playwright/test';
import { join } from 'node:path';
import { readFileSync } from 'node:fs';
import { expect, savedAs, test } from './fixtures';
import { giveModel, modelPixels, preserveModelFrame, settled, showView } from './helpers';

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
  await preserveModelFrame(page);
  const start = Date.now();
  const files = TOOLS.map((id) => page.waitForResponse(`**/api/v1/tools/${id}`));
  await page.goto('/tote-wall');
  const canvas = page.locator('section.model canvas');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  await Promise.all(files.map(async (response) => (await response).finished()));
  // Two frames after the files are in, the tools have taken their boxes' places. Response headers alone are too early.
  await page.evaluate(() => new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve()))));
  expect(Date.now() - start).toBeLessThan(3000);

  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });
  await turn(canvas, '3D', 0.5);
  expect(await modelPixels(canvas)).toMatchSnapshot({ name: 'tools-and-looks.png', maxDiffPixelRatio: 0.001 });
  await page.screenshot({ path: info.outputPath('plan-view.png') });
  expect([...asked].sort()).toEqual(TOOLS);

  // The tools stand on the recorded sheets and boxes, so the new looks get a picture of their own, from above.
  const flat = plan.parts.filter((p: { shape: string }) => p.shape !== 'tool');
  await giveModel(canvas, { parts: flat, extent: { ...plan.extent, size: { x: 40, y: 0.5, z: 8 } } });
  await turn(canvas, 'Top', 0);
  expect(await modelPixels(canvas)).toMatchSnapshot({ name: 'new-looks.png', maxDiffPixelRatio: 0.001 });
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
  await preserveModelFrame(page);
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
