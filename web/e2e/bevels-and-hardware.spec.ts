import { expect, test } from './fixtures';
import { modelPixels, preserveModelFrame, settled, showView } from './helpers';
import { join } from 'node:path';
import type { Page } from '@playwright/test';

async function servePlan(page: Page) {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.route('**/api/v1/plans/tote-wall/configure', (route) =>
    route.fulfill({ path: join(__dirname, '../src/testing/fixtures/bevels-and-hardware.json') }),
  );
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
  await showView(page, '3D');
  expect(await modelPixels(canvas)).toMatchSnapshot({ name: 'glazing-and-hardware.png', maxDiffPixelRatio: 0.001 });
  await page.screenshot({ path: info.outputPath('plan-view.png') });

  await showView(page, 'Side');
  expect(await modelPixels(canvas)).toMatchSnapshot({ name: 'cleat-side.png', maxDiffPixelRatio: 0.001 });
});

test('CR18_AC8 the guide and player show the test plan by step', async ({ page }, info) => {
  await servePlan(page);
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
