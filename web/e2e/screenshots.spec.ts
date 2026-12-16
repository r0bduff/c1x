// Not a check: full-page pictures of each screen at both sizes, for PR descriptions (README.md).
import { expect, test } from './fixtures';
import { giveModel, showView } from './helpers';
import big from '../src/testing/fixtures/tote-wall-5x5.json';

for (const [name, path] of [
  ['home', '/'],
  ['tote-wall', '/tote-wall'],
]) {
  test(`screenshot ${name}`, async ({ page }, info) => {
    await page.emulateMedia({ reducedMotion: 'reduce' }); // the finished model, not mid-animation
    await page.goto(path);
    await expect(page.locator('app-env-banner')).toBeVisible();
    // Home adds its viewer only after the API answers.
    await page.locator('app-parts-viewer canvas').first().waitFor();
    // The model only loads once it's near the screen: scroll to it, let it draw, scroll back.
    for (const canvas of await page.locator('app-parts-viewer canvas').all()) {
      await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
      await page.waitForTimeout(1000);
      await page.evaluate(() => scrollTo(0, 0));
    }
    await page.screenshot({
      path: `test-results/shots/${info.project.name}-${name}.png`,
      fullPage: true,
    });
  });
}

// ST-07: the tote wall page before and after its model changes to a 5 x 5 build, as the configurator will change it.
test('screenshot tote-wall change', async ({ page }, info) => {
  await page.emulateMedia({ reducedMotion: 'reduce' }); // the finished model, not mid-animation
  await page.goto('/tote-wall');
  const canvas = page.locator('app-parts-viewer canvas[data-ready]');
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
  await expect(canvas).toBeVisible();
  await page.waitForTimeout(1000);
  const shot = (when: string) =>
    page.screenshot({ path: `test-results/shots/${info.project.name}-tote-wall-change-${when}.png` });

  await shot('before');
  await giveModel(canvas, big);
  await page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))));
  await shot('after');
});

// ST-09: the tote wall's model with its dimension lines and labels, in each view.
for (const [name, button] of [['3d', '3D'], ['front', 'Front'], ['side', 'Side']] as const) {
  test(`screenshot tote-wall dimensions ${name}`, async ({ page }, info) => {
    await page.emulateMedia({ reducedMotion: 'reduce' }); // the finished model, still
    await page.goto('/tote-wall');
    const canvas = page.locator('app-parts-viewer canvas[data-ready]');
    await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
    await expect(canvas).toBeVisible();
    await showView(page, button);
    await page.waitForTimeout(1000);
    await page.locator('app-parts-viewer').screenshot({
      path: `test-results/shots/${info.project.name}-tote-wall-dimensions-${name}.png`,
    });
  });
}

// ST-10: a tote tapped out of the rack, with its pop-up.
test('ST10_AC6 screenshot tote-wall tote out', async ({ page, isMobile }, info) => {
  await page.goto('/tote-wall');
  const canvas = page.locator('app-parts-viewer canvas[data-ready]');
  await page.locator('app-parts-viewer canvas').first().scrollIntoViewIfNeeded(); // the model draws once it is near the screen
  await expect(canvas).toBeVisible();
  await showView(page, 'Front'); // stops the spin
  await page.waitForTimeout(2500);
  await canvas.evaluate((el) => el.dispatchEvent(new CustomEvent('c1x:locate', { detail: 'tote-b2-r3' })));
  const [x, y] = (await canvas.getAttribute('data-at'))!.split(',').map(Number);
  const box = (await canvas.boundingBox())!;
  if (isMobile) await page.touchscreen.tap(box.x + x, box.y + y);
  else await page.mouse.click(box.x + x, box.y + y);
  await expect(page.getByRole('dialog')).toBeVisible();
  await page.waitForTimeout(1000); // the slide
  await page.locator('app-parts-viewer').screenshot({
    path: `test-results/shots/${info.project.name}-tote-wall-tote-out.png`,
  });
});
