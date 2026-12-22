// EP-Plan-Page/ST-08: the limit box on the plan page, in a real browser at phone (375 x 812, touch) and desktop
// (1280 x 800). The box is drawn in WebGL, so these tests read the labels the page puts on its edges (they show exactly
// when their limit is drawn) and take the screenshots; the box's colours are proved without a screen in plan.spec.ts.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import overHeight from '../src/testing/fixtures/tote-wall-over-height.json';
import first from '../src/testing/fixtures/tote-wall-default.json';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

const failed = overHeight.checks.find((c) => c.limit)!.limit!;

/** The plan page with the model drawn and still; `answer` is what the engine gives for every build. */
async function open(page: Page, answer: object) {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({ json: answer }));
  await page.goto('/tote-wall');
  await page.locator('section.model app-parts-viewer canvas').scrollIntoViewIfNeeded();
  await expect(page.locator('section.model app-parts-viewer canvas[data-ready]')).toBeVisible();
}

const labels = (page: Page) => page.locator('section.model app-parts-viewer .limit');
const shot = (page: Page, name: string, info: { project: { name: string } }) =>
  page.locator('.frame').screenshot({ path: `test-results/shots/${info.project.name}-${name}.png` });

/** The label sits inside the canvas, and (phone) clear of the summary pill below the frame. */
async function inside(page: Page, label: ReturnType<typeof labels>) {
  const l = (await label.boundingBox())!;
  const frame = (await page.locator('.frame').boundingBox())!;
  const pill = (await page.locator('.summary').boundingBox())!;
  expect(l.x).toBeGreaterThanOrEqual(frame.x);
  expect(l.x + l.width).toBeLessThanOrEqual(frame.x + frame.width);
  expect(l.y + l.height).toBeLessThanOrEqual(frame.y + frame.height);
  expect(l.y + l.height).toBeLessThanOrEqual(pill.y); // never over the summary
}

test('ST08_AC6 a failed height limit shows its label in red inside the frame, clear of the summary', async ({ page }, info) => {
  await open(page, overHeight);
  const label = labels(page).filter({ hasText: failed.label });

  await expect(label).toBeVisible();
  await expect(label).toHaveCSS('opacity', '1'); // placed by the scene; toBeVisible counts opacity 0 as visible
  await expect(label).toContainText(failed.valueText.replace(/"$/, ''));
  await expect(label).toHaveClass(/failed/);
  await inside(page, label);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(page.viewportSize()!.width);
  await shot(page, 'limit-box-red', info);
});

test('ST08_AC6 a limit that fits shows its label in grey', async ({ page }, info) => {
  const fits = {
    ...first,
    checks: [{ ...overHeight.checks.find((c) => c.limit)!, status: 'ok' }],
  };
  await open(page, fits);
  const label = labels(page).filter({ hasText: failed.label });

  await expect(label).toBeVisible();
  await expect(label).not.toHaveClass(/failed/);
  await inside(page, label);
  await shot(page, 'limit-box-grey', info);
});

test('ST08_AC4 and AC5 an answer with no limit shows no limit label', async ({ page }) => {
  await open(page, first);

  await expect(labels(page).locator('visible=true')).toHaveCount(0);
});
