// EP-Builds-and-Guide/ST-01 "Verified when" 1 and 2: Start building on the plan page opens the build page for the same size.
import { expect, test } from './fixtures';

test('ST01_AC1 Start building opens the build page with the same size, and one cut list row per lettered part', async ({ page }) => {
  await page.goto('/tote-wall?bays=3');
  await expect(page.locator('app-env-banner')).toBeVisible();
  await page.locator('a.start:visible').click();
  await expect(page).toHaveURL(/\/tote-wall\/build\?(.*&)?bays=3/);
  const rows = page.locator('.cut tbody tr');
  await expect(rows.first()).toBeVisible();
  const letters = await rows.locator('th').allTextContents();
  expect(new Set(letters).size).toBe(letters.length);
  expect(letters.length).toBeGreaterThan(0);
});
