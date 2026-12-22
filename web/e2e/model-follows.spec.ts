// EP-Plan-Page/ST-03: the model and sizes follow a change, in a real browser at phone (375 x 812, touch) and desktop
// (1280 x 800). The answers are the endpoint's own recordings (fixtures.ts serves each for the values that produce it).
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import plan from '../src/testing/fixtures/tote-wall-plan.json';
import first from '../src/testing/fixtures/tote-wall-default.json';
import wider from '../src/testing/fixtures/tote-wall-5x5.json';
import invalid from '../src/testing/fixtures/tote-wall-lip-invalid.json';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the other viewer specs

/** The one input the recorded 5 x 5 answer changes from the default build (one more bay), with its label. */
const used = (r: { inputs: object }) => r.inputs as Record<string, string>;
const changed = plan.inputs.find((i) => used(wider)[i.key] !== used(first)[i.key])!;
const summaryOf = (r: { summary: { kind: string; text?: string; label: string }[] }) =>
  r.summary.filter((v) => v.kind === 'single').map((v) => `${v.text} ${v.label}`).join(' · ');

async function open(page: Page) {
  await page.emulateMedia({ reducedMotion: 'reduce' }); // the finished model, not mid-animation
  await page.goto('/tote-wall');
  const canvas = page.locator('section.model app-parts-viewer canvas');
  await canvas.scrollIntoViewIfNeeded();
  await expect(page.locator('section.model app-parts-viewer canvas[data-ready]')).toBeVisible();
  // From here on, note it if the model ever goes: its quiet message shows or its canvas is hidden.
  await page.evaluate(() => {
    const blanked = () =>
      !!document.querySelector('section.model app-parts-viewer .empty, section.model app-parts-viewer canvas[hidden], section.model app-parts-viewer:not(:has(canvas))');
    const w = window as unknown as { blanked: boolean };
    w.blanked = blanked();
    new MutationObserver(() => (w.blanked ||= blanked())).observe(document.body, { subtree: true, childList: true, attributes: true });
  });
}

const blanked = (page: Page) => page.evaluate(() => (window as unknown as { blanked: boolean }).blanked);

test('ST03_AC7 pressing + on a setting changes the summary to the new build, and the model never disappears', async ({
  page,
}, info) => {
  await open(page);
  const summary = page.locator('.summary');
  await expect(summary).toHaveText(summaryOf(first));

  await page.getByRole('button', { name: `Increase ${changed.label}` }).click();
  await expect(summary).toHaveText(summaryOf(wider));
  await expect(page.locator('.updating')).toHaveText('');
  expect(await blanked(page)).toBe(false);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-updated.png` });
});

test('ST03_AC7 an answer the engine cannot build keeps the last model, dimmed, with its error by its input', async ({
  page,
}, info) => {
  await open(page);
  // Any change gets the recorded TW-GC-10 answer: a custom tote whose lip isn't below its height.
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.request().postDataJSON()?.inputs ? route.fulfill({ json: invalid }) : route.fallback(),
  );
  const error = invalid.validation.find((v) => v.severity === 'error')!;

  await page.getByRole('button', { name: `Increase ${changed.label}` }).click();
  await expect(page.getByText('Showing your last working design')).toBeVisible();
  await expect(page.locator(`[data-key="${error.inputKey}"] .error`)).toHaveText(error.message);
  await expect(page.locator('.summary')).toHaveText(summaryOf(first));
  await expect(page.locator('section.model app-parts-viewer canvas')).toBeVisible();
  expect(await blanked(page)).toBe(false);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(page.viewportSize()!.width);

  await page.evaluate(() => scrollTo(0, 0));
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-stale.png`, fullPage: true });
});
