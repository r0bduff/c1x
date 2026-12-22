import { expect, test } from './fixtures';
import { settled, showView } from './helpers';

test('CR18_AC5 the recorded tote wall matches the release screenshot', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/tote-wall');
  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });
  const canvas = page.locator('section.model canvas');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  await showView(page, '3D');
  await settled(canvas);
  await expect(canvas).toHaveScreenshot('tote-wall-cr18.png', { maxDiffPixelRatio: 0.001 });
});
