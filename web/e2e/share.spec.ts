// EP-Plan-Page/ST-06: Share link, in a real browser at phone (375 x 812, touch) and desktop (1280 x 800).
// CR-13: on a desktop the page has the same panel as a section, so there the button scrolls to it (e2e/plan-tail.spec.ts).
import { expect, test } from './fixtures';
import first from '../src/testing/fixtures/tote-wall-default.json';
import threeByFour from '../src/testing/fixtures/tote-wall-3x4.json';

const defaults = first.inputs as Record<string, string>;
const changed = Object.entries(threeByFour.inputs as Record<string, string>).filter(([k, v]) => v !== defaults[k]);
const search = changed.map(([k, v]) => `${k}=${v}`).join('&');

test('ST06_AC1_AC2_AC4_AC6 the panel shows the address, copies it, and closes', async ({ page, context, isMobile }, info) => {
  test.skip(!isMobile, 'a desktop scrolls to the inline section instead (CR-13)');
  await context.grantPermissions(['clipboard-read', 'clipboard-write']);
  await page.goto(`/tote-wall?${search}`);
  const open = page.getByRole('button', { name: 'Share link' });
  await expect(open).toBeVisible();
  expect((await open.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  await open.click();

  const panel = page.getByRole('dialog', { name: 'Share this build' });
  await expect(panel).toBeVisible();
  await expect(panel.locator('.address')).toHaveText(new RegExp(`^http://localhost/tote-wall\\?${search}$`));
  await expect(panel).toContainText('Anyone with the link opens your exact design:');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-share-open.png` });

  await panel.getByRole('button', { name: 'Copy link' }).click();
  await expect(panel.getByRole('button', { name: 'Copied' })).toBeVisible();
  expect(await page.evaluate(() => navigator.clipboard.readText())).toBe(`http://localhost/tote-wall?${search}`);
  await expect(panel.getByRole('button', { name: 'Copy link' })).toBeVisible({ timeout: 4000 }); // reverts

  // Escape closes it and focus goes back to the button.
  await page.keyboard.press('Escape');
  await expect(panel).toBeHidden();
  await expect(open).toBeFocused();

  // The close button, and a tap outside the card (the backdrop), close it too.
  await open.click();
  await panel.getByRole('button', { name: 'Close' }).click();
  await expect(panel).toBeHidden();
  await open.click();
  await page.mouse.click(2, 2);
  await expect(panel).toBeHidden();
  await expect(open).toBeFocused();
});

test('ST06_AC3 refused clipboard access selects the address and shows no error', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'a desktop scrolls to the inline section instead (CR-13)');
  await page.goto('/tote-wall');
  await page.evaluate(() => {
    Object.defineProperty(navigator, 'clipboard', {
      value: { writeText: () => Promise.reject(new Error('refused')) },
      configurable: true,
    });
  });
  await page.getByRole('button', { name: 'Share link' }).click();
  await page.getByRole('dialog').getByRole('button', { name: /Copy link|Press and hold to copy/ }).click();
  await expect(page.getByRole('button', { name: 'Copied' })).toHaveCount(0);
  expect(await page.evaluate(() => String(window.getSelection()))).toBe('http://localhost/tote-wall');
});

test('ST06_AC5 Share to an app is absent where the browser cannot share', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'a desktop scrolls to the inline section instead (CR-13)');
  await page.addInitScript(() => Object.defineProperty(navigator, 'share', { value: undefined, configurable: true }));
  await page.goto('/tote-wall');
  await page.getByRole('button', { name: 'Share link' }).click();
  await expect(page.getByRole('dialog').getByRole('button', { name: 'Copy link' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Share to an app…' })).toHaveCount(0);
});

test('ST06_AC5 Share to an app shares the address where the browser can', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'a desktop scrolls to the inline section instead (CR-13)');
  await page.addInitScript(() => {
    Object.defineProperty(navigator, 'share', {
      value: (data: unknown) => Promise.resolve(((window as unknown as { shared: unknown }).shared = data)),
      configurable: true,
    });
  });
  await page.goto('/tote-wall');
  await page.getByRole('button', { name: 'Share link' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Share to an app…' }).click();
  const shared = await page.evaluate(() => (window as unknown as { shared: { url: string } }).shared);
  expect(shared.url).toBe('http://localhost/tote-wall');
});
