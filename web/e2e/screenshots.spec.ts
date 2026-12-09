// Not a check: full-page pictures of each screen at both sizes, for PR descriptions (README.md).
import { expect, test } from './fixtures';

for (const [name, path] of [
  ['home', '/'],
  ['tote-wall', '/tote-wall'],
  ['share', '/share'],
]) {
  test(`screenshot ${name}`, async ({ page }, info) => {
    await page.emulateMedia({ reducedMotion: 'reduce' }); // the finished model, not mid-animation
    await page.goto(path);
    await expect(page.locator('app-env-banner')).toBeVisible();
    // Home adds its viewer only after the API answers.
    if (path !== '/share') await page.locator('app-parts-viewer canvas').first().waitFor();
    // The model only loads once it's near the screen: scroll to it, let it draw, scroll back.
    for (const canvas of await page.locator('app-parts-viewer canvas').all()) {
      await canvas.scrollIntoViewIfNeeded();
      await page.waitForTimeout(1000);
      await page.evaluate(() => scrollTo(0, 0));
    }
    await page.screenshot({
      path: `test-results/shots/${info.project.name}-${name}.png`,
      fullPage: true,
    });
  });
}
