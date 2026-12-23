// EP-Model-Viewer/CR-20: the model fills its frame, at phone (375 x 812, touch) and desktop (1280 x 800). The camera
// drawn is read off the canvas and checked against the recorded response's own corners.
import type { Locator, Page } from '@playwright/test';
import { join } from 'node:path';
import type { ConfigureResponse, Vec3 } from '../src/app/api/models';
import { INSET, LabelSize, frameOf } from '../src/app/viewer/framing';
import bigWall from '../src/testing/fixtures/tote-wall-5x5.json';
import plans from '../src/testing/fixtures/plans.json';
import totePlan from '../src/testing/fixtures/tote-wall-plan.json';
import workbenchPlan from '../src/testing/fixtures/file-cabinet-workbench-plan.json';
import toteJson from '../src/testing/fixtures/tote-wall-default.json';
import workbenchJson from '../src/testing/fixtures/file-cabinet-workbench-default.json';
import movingJson from '../src/testing/fixtures/moving-parts.json';
import { startView } from '../src/app/viewer/orbit';
import { corners, reach, sphereDistance, widthShare } from '../src/testing/project';
import { expect, test } from './fixtures';
import { DRAW_LIMIT, giveModel, modelBounds, settled } from './helpers';

test.describe.configure({ timeout: 90_000 }); // software WebGL in CI, like the other viewer specs

const tote = toteJson as unknown as ConfigureResponse;
const workbench = workbenchJson as unknown as ConfigureResponse;
const moving = movingJson as unknown as ConfigureResponse;

async function drawn(page: Page, path: string, reduced = true): Promise<Locator> {
  await page.emulateMedia({ reducedMotion: reduced ? 'reduce' : 'no-preference' });
  // The workbench's tools are drawn from their own files (CR-19).
  await page.route('**/api/v1/tools/*', (route) =>
    route.fulfill({ path: join(__dirname, '../../tests/Plans.Api.Tests/Fixtures/CR38', `${route.request().url().split('/').pop()}.json`) }),
  );
  // The recorded list has only the tote wall; a plan's page is a 404 unless the list has it.
  if (path === '/file-cabinet-workbench') {
    await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, workbenchPlan] }));
  }
  await page.goto(path);
  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });
  const canvas = page.locator('app-parts-viewer canvas').first();
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  return canvas;
}

/** The camera as drawn, the canvas, and the dimension labels showing (their sizes and where they are on the canvas). */
async function look(canvas: Locator) {
  await settled(canvas);
  return canvas.evaluate((el: HTMLCanvasElement) => {
    el.dispatchEvent(new CustomEvent('c1x:camera'));
    const frame = el.getBoundingClientRect();
    const labels = [...el.parentElement!.querySelectorAll<HTMLElement>('.dimension')]
      .filter((l) => l.style.visibility === 'visible')
      .map((l) => {
        const r = l.getBoundingClientRect();
        return {
          left: (r.left - frame.left) / frame.width,
          right: (r.right - frame.left) / frame.width,
          top: (r.top - frame.top) / frame.height,
          bottom: (r.bottom - frame.top) / frame.height,
        };
      });
    return {
      direction: JSON.parse(el.dataset['direction']!) as Vec3,
      distance: JSON.parse(el.dataset['distance']!).distance as number,
      aspect: el.clientWidth / el.clientHeight,
      labels,
      sizes: [...el.parentElement!.querySelectorAll<HTMLElement>('.dimension')].map((l) => ({
        w: l.offsetWidth / el.clientWidth,
        h: l.offsetHeight / el.clientHeight,
      })),
    };
  });
}

/** The camera at this moment, without waiting for the model to stop. */
const camera = (canvas: Locator) =>
  canvas.evaluate((el: HTMLCanvasElement) => {
    el.dispatchEvent(new CustomEvent('c1x:camera'));
    return {
      direction: JSON.parse(el.dataset['direction']!) as Vec3,
      distance: JSON.parse(el.dataset['distance']!).distance as number,
      aspect: el.clientWidth / el.clientHeight,
    };
  });

const lines = (sizes: LabelSize[]) => ({ width: sizes[0], height: sizes[1], depth: sizes[2] });

/** The plan page's default build at its start view: every corner and label inside the inset, and no closer fits. */
async function expectClosestFit(canvas: Locator, build: ConfigureResponse) {
  const seen = await look(canvas);
  const frame = frameOf(build.extent!);
  const { yaw, elevation } = startView(seen.direction);
  expect(yaw).toBeCloseTo(startView(build.defaultView).yaw, 5); // the start angle is unchanged
  const at = (distance: number) => reach(frame, seen.aspect, elevation, yaw, distance, lines(seen.sizes));
  expect(at(seen.distance)).toBeLessThanOrEqual(1.002);
  expect(at(seen.distance * 0.99)).toBeGreaterThan(1);
  expect(seen.labels).toHaveLength(3);
  for (const l of seen.labels) {
    expect(Math.min(l.left, l.top)).toBeGreaterThanOrEqual(INSET - 0.005);
    expect(Math.max(l.right, l.bottom)).toBeLessThanOrEqual(1 - INSET + 0.005);
  }
  return widthShare(frame, seen.aspect, elevation, yaw, seen.distance);
}

test('CR20_AC1 AC2 the default workbench fills the plan page frame', async ({ page, isMobile }, info) => {
  const canvas = await drawn(page, '/file-cabinet-workbench');
  const share = await expectClosestFit(canvas, workbench);
  info.annotations.push({ type: 'width share', description: share.toFixed(3) });
  if (!isMobile) {
    expect(share).toBeGreaterThan(0.5);
    expect(share).toBeLessThan(0.6); // about 56%, or slightly less where the labels need the room (MV-D20)
  }
});

test('CR20_AC3 left alone, the workbench stays in the frame as it spins', async ({ page }) => {
  const canvas = await drawn(page, '/file-cabinet-workbench', false);
  const frame = frameOf(workbench.extent!);
  const yaws: number[] = [];
  for (let i = 0; i < 6; i++) {
    await page.waitForTimeout(1500);
    const { direction, distance, aspect } = await camera(canvas);
    const { yaw, elevation } = startView(direction);
    yaws.push(yaw);
    // Past 1 it is in the 6% inset; 1 / 0.88 is the frame's edge.
    expect(reach(frame, aspect, elevation, yaw, distance)).toBeLessThan(1 / 0.88);
  }
  expect(Math.max(...yaws) - Math.min(...yaws)).toBeGreaterThan(0.2); // it did spin
});

for (const [name, path] of [
  ['tote-wall', '/tote-wall'],
  ['workbench', '/file-cabinet-workbench'],
] as const) {
  // No pixel comparison (Robert, 2026-12-22): the fit follows the labels' size, so it differs with the machine's fonts.
  test(`CR20_AC7 the ${name} plan page draws within the PC time limit`, async ({ page }, info) => {
    const start = Date.now();
    const canvas = await drawn(page, path);
    expect(Date.now() - start).toBeLessThan(DRAW_LIMIT);
    await settled(canvas);
    await page.screenshot({ path: `test-results/shots/${info.project.name}-cr20-${name}.png` });
  });
}

for (const [name, build] of [
  ['tote wall', tote],
  ['workbench', workbench],
] as const) {
  test(`CR20_AC4 the home hero draws the ${name} closer than the sphere did, and keeps it in`, async ({ page }, info) => {
    await page.route('**/api/v1/plans/tote-wall', (route) => route.fulfill({ json: { ...totePlan, showcase: [] } }));
    await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({ json: build }));
    const canvas = await drawn(page, '/', false);
    await expect(canvas.locator('..').locator('.dimension').first()).toBeVisible();
    await expect.poll(async () => (await modelBounds(canvas)).x1).toBeGreaterThan(0);
    await page.waitForTimeout(2500); // the build arrives over 2 s, its last parts dropping in from above the frame
    // It sways all the time, so look a few times over part of a sway.
    for (let i = 0; i < 4; i++) {
      const b = await modelBounds(canvas);
      expect(Math.min(b.x0, b.y0)).toBeGreaterThan(0);
      expect(Math.max(b.x1, b.y1)).toBeLessThan(1);
      await page.waitForTimeout(1500);
    }
    const { distance, aspect } = await canvas.evaluate((el: HTMLCanvasElement) => {
      el.dispatchEvent(new CustomEvent('c1x:camera'));
      return { distance: JSON.parse(el.dataset['distance']!).distance as number, aspect: el.clientWidth / el.clientHeight };
    });
    expect(distance).toBeLessThan(sphereDistance(frameOf(build.extent!), aspect));
    await page.screenshot({ path: `test-results/shots/${info.project.name}-cr20-home-${name.replace(' ', '-')}.png` });
  });
}

test('CR20_AC5 the distance holds while the model is dragged, and refits for a new size', async ({ page }) => {
  const canvas = await drawn(page, '/tote-wall', false);
  const box = (await canvas.boundingBox())!;
  const y = box.y + box.height / 2;
  const drag = async (by: number) => {
    await page.mouse.move(box.x + box.width / 2, y);
    await page.mouse.down();
    await page.mouse.move(box.x + box.width / 2 + by, y, { steps: 5 });
    await page.mouse.up();
  };
  await drag(40);
  const { distance: first, sizes } = await look(canvas);
  await drag(box.width / 3);
  expect((await camera(canvas)).distance).toBe(first);

  await giveModel(canvas, bigWall);
  // The new size is fitted at the turn it was left at: touching the inset, no further.
  const frame = frameOf(bigWall.extent as ConfigureResponse['extent'] & {});
  await expect.poll(async () => {
    const { direction, aspect, distance } = await camera(canvas);
    const { yaw, elevation } = startView(direction);
    return reach(frame, aspect, elevation, yaw, distance, lines(sizes));
  }, { timeout: 30_000 }).toBeCloseTo(1, 2);
});

/** Every corner of every part's box, moved as the exploded view moves it. */
const explodedCorners = (build: ConfigureResponse) =>
  build.parts
    .filter((p) => p.role !== 'context')
    .flatMap(({ min, size, explode }) => {
      const at = { x: min.x + (explode?.x ?? 0), y: min.y + (explode?.y ?? 0), z: min.z + (explode?.z ?? 0) };
      return corners(at, { x: at.x + size.x, y: at.y + size.y, z: at.z + size.z });
    });

test('CR20_AC8 Exploded pulls back to hold every part, and back again', async ({ page, isMobile }, info) => {
  const canvas = await drawn(page, '/file-cabinet-workbench');
  const assembled = (await look(canvas)).distance;
  const exploded = page.locator('.watch').getByRole('button', { name: /Exploded|Assembled/ });
  await exploded.click();
  const seen = await look(canvas);
  const points = explodedCorners(workbench);
  const min = { x: Math.min(...points.map((p) => p.x)), y: Math.min(...points.map((p) => p.y)), z: Math.min(...points.map((p) => p.z)) };
  const max = { x: Math.max(...points.map((p) => p.x)), y: Math.max(...points.map((p) => p.y)), z: Math.max(...points.map((p) => p.z)) };
  const frame = frameOf({ ...workbench.extent!, min, size: { x: max.x - min.x, y: max.y - min.y, z: max.z - min.z } });
  const { yaw, elevation } = startView(seen.direction);
  // On a phone the size labels, which hide here, had been taking more room than the moved parts do.
  if (!isMobile) expect(seen.distance).toBeGreaterThan(assembled);
  expect(reach(frame, seen.aspect, elevation, yaw, seen.distance, {}, points)).toBeLessThanOrEqual(1.002);
  await canvas.screenshot({ path: `test-results/shots/${info.project.name}-cr20-exploded.png` });

  await exploded.click();
  expect((await look(canvas)).distance).toBeCloseTo(assembled, 3);
});

test('CR20_AC8 the exploded assembly keeps each whole letter inside the inset', async ({ page }) => {
  await drawn(page, '/file-cabinet-workbench');
  await page.locator('.assembly .exploded').scrollIntoViewIfNeeded();
  const still = page.locator('.assembly .labelled-still');
  const letters = workbench.parts.filter((p) => p.role === 'cut' && p.letter).map((p) => p.letter!);
  await expect(still.locator('.part-letter')).toHaveText([...new Set(letters)]);
  const gap = await still.evaluate((el) => {
    const frame = el.getBoundingClientRect();
    return Math.min(...Array.from(el.querySelectorAll('.part-letter'), (letter) => {
      const r = letter.getBoundingClientRect();
      return Math.min(
        (r.left - frame.left) / frame.width, (frame.right - r.right) / frame.width,
        (r.top - frame.top) / frame.height, (frame.bottom - r.bottom) / frame.height,
      );
    }));
  });
  expect(gap).toBeGreaterThanOrEqual(INSET);
});

test('CR20_AC8 Open and Close refit on a plan with moving parts', async ({ page }) => {
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ path: join(__dirname, '../src/testing/fixtures/moving-parts.json') }),
  );
  const canvas = await drawn(page, '/tote-wall');
  const closed = (await look(canvas)).distance;
  await page.locator('.watch').getByRole('button', { name: 'Open', exact: true }).click();
  const open = await look(canvas);
  expect(open.distance).toBeGreaterThan(closed);
  const b = await modelBounds(canvas, await settled(canvas));
  expect(Math.min(b.x0, b.y0)).toBeGreaterThan(0);
  expect(Math.max(b.x1, b.y1)).toBeLessThan(1);
  expect(moving.pivots!.length).toBeGreaterThan(0);

  await page.locator('.watch').getByRole('button', { name: 'Close', exact: true }).click();
  expect((await look(canvas)).distance).toBeCloseTo(closed, 3);
});
