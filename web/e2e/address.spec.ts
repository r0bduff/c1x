// EP-Plan-Page/ST-04: the address holds the design, in a real browser at phone (375 x 812, touch) and desktop
// (1280 x 800). The answers are the endpoint's own recordings (fixtures.ts serves the one that has the address's values).
import { expect, test } from './fixtures';
import first from '../src/testing/fixtures/tote-wall-default.json';
import threeByFour from '../src/testing/fixtures/tote-wall-3x4.json';

const inputs = threeByFour.inputs as Record<string, string>;
const defaults = first.inputs as Record<string, string>;
// TW-GC-03's non-default values, read from the recording.
const changed = Object.entries(inputs).filter(([k, v]) => v !== defaults[k]);
const search = changed.map(([k, v]) => `${k}=${v}`).join('&');
const [bays] = changed[0];

test('ST04_AC7 an address opens the design it holds, keeps it on reload, and follows a change', async ({ page }, info) => {
  await page.goto(`/tote-wall?${search}`);
  for (const [key, value] of changed) await expect(page.locator(`#value-${key}`)).toHaveValue(value);
  await expect(page).toHaveURL(new RegExp(`/tote-wall\\?${search}$`));
  await page.screenshot({ path: `test-results/shots/${info.project.name}-address-opened.png` });

  await page.reload();
  for (const [key, value] of changed) await expect(page.locator(`#value-${key}`)).toHaveValue(value);

  await page.locator(`[data-key="${bays}"] button.step[aria-label^="Decrease"]`).click();
  const next = String(Number(inputs[bays]) - 1); // one up would be the default, which the address leaves out
  await expect(page).toHaveURL(new RegExp(`${bays}=${next}`));
  await page.screenshot({ path: `test-results/shots/${info.project.name}-address-changed.png` });
});

test('ST04_AC7 an address with an unknown key opens the design and drops the key', async ({ page }) => {
  await page.goto(`/tote-wall?foo=1&${search}`);
  await expect(page.locator(`#value-${bays}`)).toHaveValue(inputs[bays]);
  await expect(page).toHaveURL(new RegExp(`/tote-wall\\?${search}$`));
});

test('DF005_AC1 a link to the same plan opens its default design', async ({ page }) => {
  await page.goto(`/tote-wall?${search}`);
  await expect(page.locator(`#value-${bays}`)).toHaveValue(inputs[bays]);
  // The footer lists no single plan now, so go there as the router does for any link: a new address and a popstate.
  await page.evaluate(() => {
    history.pushState(null, '', '/tote-wall');
    dispatchEvent(new PopStateEvent('popstate'));
  });
  await expect(page.locator(`#value-${bays}`)).toHaveValue(defaults[bays]);
  expect(new URL(page.url()).search).toBe('');
});

test('ST04_AC1 the plain page address has no query', async ({ page }) => {
  await page.goto('/tote-wall');
  await expect(page.locator(`#value-${bays}`)).toHaveValue(defaults[bays]);
  expect(new URL(page.url()).search).toBe('');
});
