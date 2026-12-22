import { expect, savedAs, test } from './fixtures';
import { modelPixels, preserveModelFrame, settled, showView } from './helpers';
import { join } from 'node:path';
import type { Locator, Page } from '@playwright/test';

// Screenshots are recorded with CPU drawing, as in CI; the graphics card shades edges differently.
test.use({ launchOptions: { args: ['--host-resolver-rules=MAP * ~NOTFOUND'] } });

async function servePlan(page: Page) {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ path: join(__dirname, '../src/testing/fixtures/bevels-and-hardware.json') }),
  );
}

async function pixelsAtView(canvas: Locator, view: '3D' | 'Side', yaw: number) {
  await canvas.scrollIntoViewIfNeeded();
  await showView(canvas.page(), view);

  // A settled screenshot can still be the previous frame when the browser has not drawn the new view.
  await expect.poll(() => canvas.evaluate((el: HTMLCanvasElement) => {
    el.dispatchEvent(new CustomEvent('c1x:camera'));
    const { x, z } = JSON.parse(el.dataset['direction']!);
    return Math.atan2(x, z);
  })).toBeCloseTo(yaw, 5);

  return modelPixels(canvas);
}

test('CR18_AC6 CR18_AC7 the test plan draws in 3 seconds with glazing, hardware and context', async ({ page }, info) => {
  await servePlan(page);
  await preserveModelFrame(page);
  const start = Date.now();
  await page.goto('/tote-wall');
  const canvas = page.locator('section.model canvas');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  expect(Date.now() - start).toBeLessThan(3000);

  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });
  expect(await pixelsAtView(canvas, '3D', 0.5))
    .toMatchSnapshot({ name: 'glazing-and-hardware.png', maxDiffPixelRatio: 0.001 });
  await page.screenshot({ path: info.outputPath('plan-view.png') });

  expect(await pixelsAtView(canvas, 'Side', Math.PI / 2))
    .toMatchSnapshot({ name: 'cleat-side.png', maxDiffPixelRatio: 0.001 });
});

test('CR18_AC8 the guide and player show the test plan by step', async ({ page }, info) => {
  await servePlan(page);
  await savedAs(page, 'test-context');
  await page.goto('/tote-wall/build');
  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });
  const first = page.locator('#step-1');
  await first.scrollIntoViewIfNeeded();
  await expect(first.locator('img.still')).toBeVisible();
  await expect(first.locator('.uses')).toContainText('Beveled cleat');
  await expect(first.locator('.uses')).not.toContainText(/lag|stud/i);
  await page.screenshot({ path: info.outputPath('build-step.png') });

  await page.goto('/tote-wall/build/steps');
  const canvas = page.locator('app-parts-viewer canvas');
  await expect(canvas).toHaveAttribute('data-ready', '');
  await expect(page.getByRole('heading', { name: 'Fit the frame' })).toBeVisible();
  await page.getByRole('button', { name: /^Next/ }).click();
  await expect(page.getByRole('heading', { name: 'Fit the roof' })).toBeVisible();
  await settled(canvas);
  await page.screenshot({ path: info.outputPath('step-player.png') });
});
