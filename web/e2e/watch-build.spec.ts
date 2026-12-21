// EP-Model-Viewer/CR-16: Watch it build on the Home opener and the plan page, in a real browser at phone (375 x 812, touch)
// and desktop (1280 x 800). The answers are the endpoint's own recordings (fixtures.ts). How the parts move step by step
// is proved without a screen in viewer/model-stage-watch.spec.ts; these prove the buttons, captions, what hides and what
// comes back.
import type { Locator, Page } from '@playwright/test';
import { expect, test } from './fixtures';
import first from '../src/testing/fixtures/tote-wall-default.json';
import wider from '../src/testing/fixtures/tote-wall-5x5.json';
import plan from '../src/testing/fixtures/tote-wall-plan.json';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

const FIRST = 'Step 1 of 15: Check your tote';
const CALM = 'Reduced motion is on, so this shows the finished build. Every step is in the build guide.'; // the build page is live in the fixtures (ST-02 req 5)
const used = (r: { inputs: object }) => r.inputs as Record<string, string>;
const changed = plan.inputs.find((i) => used(wider)[i.key] !== used(first)[i.key])!;
const PART = 'tote-b4-r5'; // waits in the pile until the last step, however slowly a busy machine draws

const watch = (page: Page) => page.getByRole('button', { name: 'Watch it build' });
const skip = (page: Page) => page.getByRole('button', { name: 'Skip to the end' });

/** Home with the model drawn and the handle on its edge. */
async function openHome(page: Page, reduced = false) {
  await page.emulateMedia({ reducedMotion: reduced ? 'reduce' : 'no-preference' });
  await page.goto('/');
  const canvas = page.locator('.stage canvas[data-ready]');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toBeVisible();
  await expect(watch(page)).toBeVisible();
  return canvas;
}

/** The plan page with the model drawn. */
async function openPlan(page: Page, reduced = false) {
  await page.emulateMedia({ reducedMotion: reduced ? 'reduce' : 'no-preference' });
  await page.goto('/tote-wall');
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
  const canvas = page.locator('app-parts-viewer canvas[data-ready]');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toBeVisible();
  await expect(watch(page)).toBeVisible();
  return canvas;
}

const slider = (page: Page) => page.getByRole('slider', { name: 'Bays' });
const lines = (page: Page) => page.locator('app-parts-viewer .dimension:visible');
const caption = (page: Page) => page.locator('app-watch-build span');

/** Where a part is on the page right now. */
async function where(canvas: Locator, id: string) {
  await canvas.evaluate((el, part) => el.dispatchEvent(new CustomEvent('c1x:locate', { detail: part })), id);
  const [x, y] = (await canvas.getAttribute('data-at'))!.split(',').map(Number);
  return { x, y };
}

/** Where three parts of the build are on the canvas, to the nearest pixel: a part that moved shows as another number. */
async function placesOf(canvas: Locator) {
  const at = async (id: string) => {
    const p = await where(canvas, id);
    return [Math.round(p.x), Math.round(p.y)];
  };
  return [await at(PART), await at('rail-b1-r1-L'), await at('tote-b1-r1')];
}

test('CR16_AC1 AC9 Home: pressing Watch it build shows step 1, the Skip button, and hides the handle and its hint', async ({
  page,
}, info) => {
  await openHome(page);
  await expect(slider(page)).toBeVisible();
  const button = await watch(page).boundingBox();
  expect(button!.height).toBeGreaterThanOrEqual(44); // a full-size tap target

  await watch(page).click();

  await expect(caption(page)).toHaveText(FIRST);
  await expect(skip(page)).toBeVisible();
  await expect(slider(page)).toBeHidden();
  await expect(page.locator('.hint')).toBeHidden();
  const words = await caption(page).boundingBox();
  expect(words!.height).toBeLessThanOrEqual(2 * 24 + 2); // one or two lines at any width
  await page.screenshot({ path: `test-results/shots/${info.project.name}-home-watching.png` });
});

test('CR16_AC2 Home: play reaches the first pair of rails with its caption', async ({ page }, info) => {
  test.slow();
  await openHome(page);
  await watch(page).click();

  await expect(caption(page)).toHaveText('Step 10 of 15: Fit the first pair of rails', { timeout: 30_000 });

  await page.screenshot({ path: `test-results/shots/${info.project.name}-home-step-10.png` });
});

test('CR16_AC3 AC9 Home: Skip to the end shows the finished model, the handle and Watch it build again', async ({ page }, info) => {
  await openHome(page);
  await watch(page).click();
  await expect(caption(page)).toHaveText(FIRST);

  await skip(page).click();

  await expect(watch(page)).toBeVisible();
  await expect(caption(page)).toHaveText('');
  await expect(slider(page)).toBeVisible();
  await expect(page.locator('.hint')).toBeVisible();
  await page.screenshot({ path: `test-results/shots/${info.project.name}-home-skipped.png` });
});

test('CR16_AC5 Home: the sway holds still while the build plays and carries on after it', async ({ page }) => {
  test.slow();
  const canvas = await openHome(page);
  await watch(page).click();
  await expect(caption(page)).toHaveText(FIRST);
  await page.waitForTimeout(2500); // the pile has formed and the turn has settled; steps 1 to 5 move nothing

  const spread = async (seconds: number) => {
    const xs: number[] = [];
    for (let i = 0; i < 5; i++) {
      xs.push((await where(canvas, PART)).x);
      await page.waitForTimeout((seconds * 1000) / 4);
    }
    return Math.max(...xs) - Math.min(...xs);
  };
  const playing = await spread(1.5);
  await skip(page).click();
  await page.waitForTimeout(500);

  // A phone's model is small, so the sway moves a part only a few pixels there; held still it moves under one.
  expect(playing).toBeLessThan(1.5);

  // Software WebGL advances the sway more slowly when frames are delayed. Keep sampling until it moves far enough.
  let min = Infinity;
  let max = -Infinity;
  await expect.poll(async () => {
    const { x } = await where(canvas, PART);
    min = Math.min(min, x);
    max = Math.max(max, x);
    return max - min;
  }, { timeout: 30_000, intervals: [250] }).toBeGreaterThan(2);
});

test('CR16_AC7 AC9 Home: with reduced motion the button shows the finished model and the line, and nothing plays', async ({ page }) => {
  const canvas = await openHome(page, true);
  const before = await placesOf(canvas);

  await watch(page).click();

  await expect(caption(page)).toHaveText(CALM);
  await expect(watch(page)).toBeVisible(); // it never became Skip to the end
  await page.waitForTimeout(1500);
  await expect(caption(page)).toHaveText(CALM); // no step caption ever replaced it
  expect(await placesOf(canvas)).toEqual(before);
});

test('CR16_AC1 AC3 AC9 plan page: the dimension lines hide while the build plays and come back on skip, with no list of steps', async ({
  page,
}, info) => {
  await openPlan(page);
  await expect(lines(page).first()).toBeVisible();

  await watch(page).click();

  await expect(caption(page)).toHaveText(FIRST);
  await expect(skip(page)).toBeVisible();
  await expect(lines(page)).toHaveCount(0);
  await expect(page.getByText('Rip the rail stock')).toHaveCount(0); // only the one-line caption (requirement 12)
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-watching.png` });

  await skip(page).click();

  await expect(watch(page)).toBeVisible();
  await expect(caption(page)).toHaveText('');
  await expect(lines(page).first()).toBeVisible();
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-skipped.png` });
});

test('CR16_AC6 plan page: changing a setting while it plays ends play and shows the new size', async ({ page }) => {
  await openPlan(page);
  await watch(page).click();
  await expect(caption(page)).toHaveText(FIRST);

  await page.getByRole('button', { name: `Increase ${changed.label}` }).click();

  await expect(watch(page)).toBeVisible();
  await expect(caption(page)).toHaveText('');
  await expect(page.locator('.summary')).toContainText(wider.summary.find((v) => v.kind === 'single')!.text!);
});

test('CR16_AC7 AC9 plan page: with reduced motion it shows the finished model and the line', async ({ page }) => {
  const canvas = await openPlan(page, true);
  const before = await placesOf(canvas);

  await watch(page).click();

  await expect(caption(page)).toHaveText(CALM);
  await expect(watch(page)).toBeVisible();
  await page.waitForTimeout(800);
  expect(await placesOf(canvas)).toEqual(before);
});
