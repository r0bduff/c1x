// EP-Builds-and-Guide/ST-04: step progress and garage mode, at phone (375 x 812, touch) and desktop (1280 x 800).
// Screenshots: test-results/shots/<size>-progress-*.png.
import { expect, test } from './fixtures';
import build from '../src/testing/fixtures/tote-wall-default.json';

const total = build.steps.length;

test('ST04_AC1 AC4 five finished steps offer "Pick up at step 6?" on return, and Start over clears them', async ({ page }, info) => {
  await page.goto('/tote-wall/build/steps');
  await expect(page.locator('.player')).toBeVisible();
  for (let i = 0; i < 5; i++) await page.getByRole('button', { name: /^Next/ }).click();
  await page.goto('/tote-wall/build/steps'); // closed and opened again
  await expect(page.locator('.resume-q')).toHaveText('Pick up at step 6?');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-progress-resume.png` });
  page.once('dialog', (d) => d.accept());
  await page.getByRole('button', { name: 'Start over' }).click();
  await expect(page.locator('.resume')).toHaveCount(0);
  await expect(page.locator('.sr')).toHaveText(new RegExp(`^Step 1 of ${total}: `));
  await page.goto('/tote-wall/build/steps');
  await expect(page.locator('.resume')).toHaveCount(0);
});

test('ST04_AC2 a different size opens with no prompt', async ({ page }) => {
  await page.goto('/tote-wall/build/steps');
  for (let i = 0; i < 2; i++) await page.getByRole('button', { name: /^Next/ }).click();
  await page.goto('/tote-wall/build/steps?bays=3');
  await expect(page.locator('.player')).toBeVisible();
  await expect(page.locator('.resume')).toHaveCount(0);
});

test('ST04_AC3 a step ticked on the build page counts as finished in the player', async ({ page }, info) => {
  await page.goto('/tote-wall/build');
  await page.locator('#step-1 .tick input').check();
  await expect(page.locator('.phase-chip-count').first()).toContainText('1/');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-progress-build.png` });
  await page.goto('/tote-wall/build/steps');
  await expect(page.locator('.resume-q')).toHaveText('Pick up at step 2?');
});

test('ST04_AC5 garage mode makes the pages dark, survives a reload, and print drops it', async ({ page }, info) => {
  await page.goto('/tote-wall/build');
  const theme = () => page.evaluate(() => document.documentElement.getAttribute('data-theme'));
  await page.getByRole('button', { name: 'Garage mode' }).click();
  expect(await theme()).toBe('dark');
  await page.reload();
  // The build page sets the theme as it starts, which on a CI runner can be more than 5 s after the page has loaded.
  await expect(page.getByRole('button', { name: 'Garage mode' })).toHaveAttribute('aria-pressed', 'true', { timeout: 15_000 });
  await expect.poll(theme).toBe('dark');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-progress-garage-build.png` });
  await page.goto('/tote-wall/build/steps');
  await expect(page.locator('.player')).toBeVisible();
  expect(await theme()).toBe('dark');
  await expect(page.getByRole('button', { name: 'Garage mode' })).toHaveAttribute('aria-pressed', 'true');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-progress-garage-player.png` });
  await page.emulateMedia({ media: 'print' });
  await page.evaluate(() => window.dispatchEvent(new Event('beforeprint')));
  expect(await theme()).toBeNull();
});
