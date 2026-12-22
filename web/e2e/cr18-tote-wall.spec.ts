import { expect, test } from './fixtures';
import { modelPixels, preserveModelFrame, showView } from './helpers';

// Screenshots are recorded with CPU drawing, as in CI; the graphics card shades edges differently.
test.use({ launchOptions: { args: ['--host-resolver-rules=MAP * ~NOTFOUND'] } });

test('CR18_AC5 the recorded tote wall matches the release screenshot', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await preserveModelFrame(page);
  await page.goto('/tote-wall');
  await page.addStyleTag({ content: 'app-env-banner { position: static !important; }' });
  const canvas = page.locator('section.model canvas');
  await canvas.scrollIntoViewIfNeeded();
  await expect(canvas).toHaveAttribute('data-ready', '');
  await showView(page, '3D');
  expect(await modelPixels(canvas)).toMatchSnapshot({ name: 'tote-wall-cr18.png', maxDiffPixelRatio: 0.001 });
});
