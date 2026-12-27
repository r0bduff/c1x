// The plan page of a plan that draws its own steps (SS-D28), at phone and desktop size.
import { join } from 'node:path';
import paid from '../src/testing/fixtures/file-cabinet-workbench-default.json';
import paidPlan from '../src/testing/fixtures/file-cabinet-workbench-plan.json';
import plans from '../src/testing/fixtures/plans.json';
import { build, serveDrawn } from './drawn';
import { expect, test } from './fixtures';

test.use({ reducedMotion: 'reduce' } as object);

test('SSD28 the model, its sizes, the front view and the pulled apart parts are drawn, and nothing is wider than the page', async ({ page }) => {
  await serveDrawn(page);
  await page.goto('/tote-wall');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Tote storage wall');
  await expect(page.locator('.model .lab')).toHaveCount(2);
  await expect(page.locator('.warn')).toHaveCount(build.checks.filter((c) => c.status !== 'ok').length);

  await page.locator('#dim-h').scrollIntoViewIfNeeded();
  await expect(page.locator('app-ink-drawing').nth(1).locator('.lab')).toHaveCount(2 + 5); // width, height and five rail heights
  await page.locator('#asm-h').scrollIntoViewIfNeeded();
  await expect(page.locator('app-ink-drawing').nth(2).locator('.bub')).toHaveText(build.assembly!.flatMap((a) => a.letters).sort());
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBe(0);
});

test('SSD28 the model pulls apart, zooms and plays its steps', async ({ page }) => {
  await serveDrawn(page);
  await page.goto('/tote-wall');
  await page.getByRole('button', { name: 'Exploded' }).click();
  await expect(page.locator('.model .lab')).toHaveCount(0);
  await page.getByRole('button', { name: 'Zoom in' }).click();
  await page.getByRole('button', { name: 'Reset view' }).click();
  await expect(page.getByRole('button', { name: 'Reset view' })).toHaveCount(0);

  await page.getByRole('button', { name: 'Watch it build' }).click();
  await expect(page.locator('.say')).toContainText('Lay out the back frame'); // past the measuring and cutting
  await expect(page.locator('.model canvas:visible')).toHaveCount(1);
  await expect(page.locator('.say')).toContainText('Screw in the back uprights');
  await page.getByRole('button', { name: 'Stop' }).click();
  await expect(page.locator('.model .lab')).toHaveCount(2);
});

test('SSD28 a changed size goes to the engine, the address and the build link', async ({ page }) => {
  await serveDrawn(page);
  await page.goto('/tote-wall');
  const asked = page.waitForRequest((r) => r.url().endsWith('/configure') && r.postDataJSON()?.inputs?.bays === '5');
  await page.route('**/api/v1/plans/tote-wall/configure', (r) => r.fulfill({ json: { ...build, inputs: { ...build.inputs, ...r.request().postDataJSON()?.inputs } } }));
  await page.getByRole('button', { name: 'Increase Bays' }).click();
  await asked;
  await expect(page).toHaveURL(/bays=5/);
  await expect(page.getByRole('link', { name: 'Start building' }).first()).toHaveAttribute('href', /\/tote-wall\/build\?bays=5/);

  const estimate = page.locator('.total b');
  const before = await estimate.innerText();
  await page.getByRole('textbox', { name: /^Price each/ }).first().fill('0');
  await page.keyboard.press('Tab');
  await expect(estimate).not.toHaveText(before);
  await page.getByRole('button', { name: 'Reset prices' }).click();
  await expect(estimate).toHaveText(before);
});

test('PE40 a paid plan shows its overall sizes, letters and price, never a part\'s size, and its preview ends at the price', async ({ page }) => {
  await page.route('**/api/v1/plans', (r) => r.fulfill({ json: [...plans, { ...paidPlan, picturesFrom: paidPlan.version }] }));
  await page.route('**/api/v1/tools/*', (r) => r.fulfill({ path: join(__dirname, '../../src/Plans.Data/Reference/Tools', `${r.request().url().split('/').pop()}.json`) }));
  await page.goto(`/${paidPlan.id}`);
  await expect(page.getByRole('button', { name: 'Buy the plan' })).toHaveCount(3);
  await expect(page.locator('.model .lab')).toHaveText([paid.extent.widthText, paid.extent.top.text]);
  for (const summary of paid.summary) if (summary.kind === 'single' && !summary.isHeadline) await expect(page.locator('main')).not.toContainText(summary.label!);
  await page.getByRole('button', { name: 'Watch it build' }).click();
  await expect(page.locator('.say')).toContainText('Buy the plan to see every step.', { timeout: 20_000 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBe(0);
});
