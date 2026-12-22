import type { Locator, Page, TestInfo } from '@playwright/test';
import goldenCases from '../../docs/requirements/EP-Tote-Wall/golden-cases.json';
import type { Vec3 } from '../src/app/api/models';
import build from '../src/testing/fixtures/tote-wall-default.json';
import { expect, test } from './fixtures';

const golden = goldenCases.cases.find((entry) => entry.id === 'TW-GC-01')!;
const planPath = '/' + build.plan.id;
const configure = '**/api/v1/plans/' + build.plan.id + '/configure';
const labels = [...new Set(build.parts.filter((p) => p.role === 'cut' && p.letter).map((p) => p.letter!))];
const stepView = { x: -1, y: 0.3, z: 0.4 };
const viewed = {
  ...build,
  steps: build.steps.map((step, index) => ({ ...step, view: index === 1 ? stepView : null })),
};

test.describe.configure({ timeout: 60_000 });

function shot(info: TestInfo, name: string) {
  return '../.uat/screenshots/st07-' + info.project.name + '-' + name + '.png';
}

async function openViewer(page: Page, selector = 'section.model canvas') {
  const canvas = page.locator(selector);
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  return canvas;
}

async function direction(canvas: Locator): Promise<Vec3> {
  return canvas.evaluate((el: HTMLCanvasElement) => {
    el.dispatchEvent(new CustomEvent('c1x:camera'));
    return JSON.parse(el.dataset['direction']!);
  });
}

function unit({ x, y, z }: Vec3): Vec3 {
  const length = Math.hypot(x, y, z);
  return { x: x / length, y: y / length, z: z / length };
}

function expectView(actual: Vec3, expected: Vec3) {
  const target = unit(expected);
  expect(actual.x).toBeCloseTo(target.x, 5);
  expect(actual.y).toBeCloseTo(target.y, 5);
  expect(actual.z).toBeCloseTo(target.z, 5);
}

test('BG_ST07_AC1 TW-GC-01 shows one letter per part group and no Sample tag', async ({ page }, info) => {
  expect(build.inputs).toEqual(expect.objectContaining(golden.inputs));
  await page.goto(planPath + '?' + new URLSearchParams(golden.inputs as Record<string, string>));
  const assembly = page.getByRole('region', { name: 'How it goes together' });
  await assembly.locator('.exploded').scrollIntoViewIfNeeded();
  await expect(assembly.locator('img.still')).toBeVisible();
  await expect(assembly.locator('.part-letter')).toHaveText(labels);
  await expect(assembly.getByRole('note', { name: 'Sample data' })).toHaveCount(0);
  expectView(await direction(assembly.locator('canvas')), build.defaultView);
  await page.screenshot({ path: shot(info, 'assembly') });
});

test('BG_ST07_AC2 the 44 px pill toggles both ways and hides during playback', async ({ page, isMobile }, info) => {
  // Still picture for the screenshot: no build-in or spin. The 0.6 s move is timed in model-stage.spec.ts.
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto(planPath);
  await openViewer(page);
  const pill = page.getByRole('button', { name: 'Exploded', exact: true });
  const tap = (button: Locator) => isMobile ? button.tap() : button.click();
  await expect(pill).toHaveAttribute('aria-pressed', 'false');
  expect((await pill.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  await tap(pill);
  const assembled = page.getByRole('button', { name: 'Assembled', exact: true });
  await expect(assembled).toHaveAttribute('aria-pressed', 'true');
  await page.waitForTimeout(300);
  await page.locator('section.model').screenshot({ path: shot(info, 'plan') });
  await tap(assembled);
  await expect(pill).toHaveAttribute('aria-pressed', 'false');
  // Watch it build needs motion.
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  await page.reload();
  await openViewer(page);
  await tap(page.getByRole('button', { name: 'Watch it build' }));
  await expect(page.getByRole('button', { name: 'Skip to the end' })).toBeVisible();
  await expect(pill).toBeHidden();
  await tap(page.getByRole('button', { name: 'Skip to the end' }));
  await expect(pill).toBeVisible();
});

test('BG_ST07_AC3 reduced motion jumps to the new camera direction', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.route(configure, (route) => route.fulfill({ json: viewed }));
  await page.goto(planPath + '/build/steps');
  const canvas = await openViewer(page, '.stage canvas');
  await page.keyboard.press('ArrowRight');
  // Wait for Angular to render the new step before reading its camera direction once.
  await expect(page.getByRole('progressbar', { name: 'Build progress' })).toHaveAttribute('aria-valuenow', '2');
  expectView(await direction(canvas), stepView);
});

test('BG_ST07 Start over on step 1 turns the camera back to the default view', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto(planPath + '/build/steps');
  await openViewer(page, '.stage canvas');
  await page.keyboard.press('ArrowRight');
  await page.reload(); // back at step 1 with the pick-up prompt
  const canvas = await openViewer(page, '.stage canvas');
  const front = page.getByRole('button', { name: 'Front', exact: true });
  await front.press('Enter');
  await expect(front).toHaveAttribute('aria-pressed', 'true');
  page.once('dialog', (dialog) => dialog.accept());
  await page.getByRole('button', { name: 'Start over' }).click();
  await expect(front).toHaveAttribute('aria-pressed', 'false');
  expectView(await direction(canvas), build.defaultView);
});

test('BG_ST07_AC5 the player turns to step views and back to default, and stills use their step views', async ({ page }, info) => {
  await page.route(configure, (route) => route.fulfill({ json: viewed }));
  await page.goto(planPath + '/build/steps');
  const canvas = await openViewer(page, '.stage canvas');
  expectView(await direction(canvas), build.defaultView);
  await page.keyboard.press('ArrowRight');
  await expect.poll(async () => (await direction(canvas)).x).toBeCloseTo(unit(stepView).x, 5);
  expectView(await direction(canvas), stepView);
  await expect(page.getByRole('button', { name: 'Exploded', exact: true })).toHaveCount(0);
  await page.screenshot({ path: shot(info, 'player') });
  await page.keyboard.press('ArrowRight');
  await expect.poll(async () => (await direction(canvas)).x).toBeCloseTo(unit(build.defaultView).x, 5);
  expectView(await direction(canvas), build.defaultView);

  await page.goto(planPath + '/build');
  await openViewer(page);
  await page.getByRole('button', { name: 'Exploded', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Assembled', exact: true })).toHaveAttribute('aria-pressed', 'true');
  await page.waitForTimeout(650);
  await page.screenshot({ path: shot(info, 'build') });
  for (const [index, view] of [[1, build.defaultView], [2, stepView], [3, build.defaultView]] as const) {
    const card = page.locator('#step-' + index);
    await expect(card.locator('img.still')).toBeAttached();
    expectView(await direction(card.locator('canvas')), view);
  }
  await page.locator('#step-2').scrollIntoViewIfNeeded();
  await page.screenshot({ path: shot(info, 'build-step') });
});

test('BG_ST07_AC6 a response without offsets keeps the still and its letters and hides the pill', async ({ page }) => {
  await page.route(configure, (route) => route.fulfill({
    json: { ...build, parts: build.parts.map((part) => ({ ...part, explode: null })) },
  }));
  await page.goto(planPath);
  await openViewer(page);
  await expect(page.getByRole('button', { name: 'Exploded', exact: true })).toHaveCount(0);
  const assembly = page.getByRole('region', { name: 'How it goes together' });
  await assembly.locator('.exploded').scrollIntoViewIfNeeded();
  await expect(assembly.locator('.part-letter')).toHaveText(labels);
});

test('BG_ST07_AC7 plan, guide, Home and plan card viewers open at the plan default', async ({ page }, info) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  for (const path of [planPath, planPath + '/build']) {
    await page.goto(path);
    expectView(await direction(await openViewer(page)), build.defaultView);
  }
  await page.goto('/');
  expectView(await direction(await openViewer(page, 'app-parts-viewer canvas >> nth=0')), build.defaultView);
  await page.screenshot({ path: shot(info, 'home') });
  await page.goto('/plans');
  const card = page.locator('app-plan-card').first();
  await card.scrollIntoViewIfNeeded();
  await expect(card.locator('img.still')).toBeVisible();
  expectView(await direction(card.locator('canvas')), build.defaultView);
  await page.screenshot({ path: shot(info, 'plans') });
});
