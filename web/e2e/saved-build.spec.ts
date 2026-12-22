import type { Page, TestInfo } from '@playwright/test';
import build from '../src/testing/fixtures/tote-wall-default.json';
import sizedBuild from '../src/testing/fixtures/tote-wall-3x4.json';
import detail from '../src/testing/fixtures/tote-wall-plan.json';
import plans from '../src/testing/fixtures/plans.json';
import { expect, test } from './fixtures';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the viewer specs
test.use({ savedToteBuild: false });

const guide = '/tote-wall/build';
const gate = guide + '/save';
const size = '?bays=3&gap=1&rows=4';
const email = 'builder@example.com';
const key = 'saved-build-device';
const buildId = 'TEST1234';
const me = '**/api/v1/me';
const save = '**/api/v1/builds';
const write = `**/api/v1/builds/${buildId}/progress`;
const empty = { have: [], done: [], last: 0 };
const saved = { buildId, planId: build.plan.id, version: build.plan.version, query: '',
  updated: '2020-01-01T00:00:00Z', progress: empty };
const tick = (page: Page) => page.locator('#step-1 .tick input');
const submit = (page: Page) => page.getByRole('button', { name: 'Start building →' });
const shot = (page: Page, info: TestInfo, screen: string) =>
  page.screenshot({ path: `../.uat/screenshots/st10-${info.project.name}-${screen}.png` });

test('ST10_AC1 the free plan, guide and player lead to the email step at the same size', async ({ page }, info) => {
  await page.goto('/tote-wall' + size);
  const start = page.getByRole('link', { name: 'Start building →' }).filter({ visible: true }).first();
  await expect(start).toBeVisible();
  await shot(page, info, 'plan');
  await start.click();
  await expect(page).toHaveURL(gate + size);
  await expect(page.getByRole('heading', { name: 'Save your build' })).toBeVisible();
  await expect(page.getByText(sizedBuild.summary[0].text + ' ' + sizedBuild.summary[0].label, { exact: false })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Get my plans back' }).first()).toHaveAttribute('href', '/resend');
  await expect(page.getByRole('link', { name: 'Legal and privacy' }).first()).toHaveAttribute('href', '/legal#privacy');
  await expect(page.getByRole('link', { name: '← Back to the plan' })).toHaveAttribute('href', '/tote-wall' + size);
  await shot(page, info, 'email');

  await submit(page).click();
  await expect(page.getByRole('alert')).toHaveText('Enter your email first, like name@example.com. The build guide needs it.');
  await shot(page, info, 'email-error');

  const directSize = '?rows=4&bays=3';
  for (const path of [guide, guide + '/steps']) {
    await page.goto(path + directSize);
    await expect(page).toHaveURL(gate + directSize);
    await expect(page.getByRole('heading', { name: 'Save your build' })).toBeVisible();
  }
});

test('ST10_AC2 one valid submission saves the build and opens the guide with its device key', async ({ page }, info) => {
  let saves = 0;
  await page.route(save, async (route) => {
    saves++;
    expect(route.request().postDataJSON()).toEqual({ email, planId: build.plan.id, version: build.plan.version, query: size.slice(1) });
    await expect(submit(page)).toBeDisabled();
    await route.fulfill({ json: { buildId, deviceKey: key } });
  });
  await page.route(me, (route) => {
    expect(route.request().headers()['x-device-key']).toBe(key);
    return route.fulfill({ json: { plans: [], builds: [{ ...saved, query: size.slice(1) }] } });
  });

  await page.goto(gate + size);
  await page.getByLabel('Your email').fill(email);
  await submit(page).click();
  await expect(page).toHaveURL(guide + size);
  await expect(page.getByRole('heading', { name: /^Build guide:/ })).toBeVisible();
  expect(saves).toBe(1);
  await shot(page, info, 'guide');

  await page.reload();
  await expect(page.getByRole('heading', { name: /^Build guide:/ })).toBeVisible();
  expect(saves).toBe(1);
});

test('ST10_AC2 a build this email saved on another device says how to open it here', async ({ page }) => {
  await page.route(save, (route) => route.fulfill({ json: { buildId, deviceKey: key } }));
  await page.goto(gate + size); // the fixture's /me holds no build for this device
  await page.getByLabel('Your email').fill(email);
  await submit(page).click();
  await expect(page.getByRole('alert')).toContainText('already saved with that email');
  await expect(page).toHaveURL(gate + size);
  await expect(submit(page)).toBeEnabled();
});

test('ST10_AC3 a tick is written within two seconds and the player shares it', async ({ page }, info) => {
  const writes: unknown[] = [];
  await page.route(me, (route) => route.fulfill({ json: { plans: [], builds: [saved] } }));
  await page.route(write, (route) => {
    writes.push(route.request().postDataJSON());
    return route.fulfill({ status: 204 });
  });
  await page.goto(guide);
  await tick(page).scrollIntoViewIfNeeded();
  const sent = page.waitForResponse(write, { timeout: 2000 });
  await tick(page).check();
  await sent;
  expect(writes).toEqual([{ ...empty, done: [1] }]);
  await page.getByRole('link', { name: /Walk through it in 3D/ }).click();
  await expect(page.getByText('Pick up at step 2?')).toBeVisible();
  await shot(page, info, 'player');
});

test('ST10_AC4 a confirmed device draws local progress first, then shows the newer server progress', async ({ page }, info) => {
  const storage = `c1x-steps:${build.plan.id}@${build.plan.version}?`;
  await page.addInitScript(({ storage, buildId }) => {
    localStorage.setItem(storage, JSON.stringify({ have: [], done: [2], buildId }));
  }, { storage, buildId });
  await page.route('**/api/v1/unlock/check', (route) => route.fulfill({ json: { joined: false } }));
  await page.route('**/api/v1/unlock/confirm', (route) => {
    expect(route.request().postDataJSON()).toEqual({ token: 'saved-build-link', email });
    return route.fulfill({ json: { deviceKey: key } });
  });
  const newer = { ...saved, progress: { ...empty, done: [1], last: 1 } };
  await page.route(me, async (route) => {
    expect(route.request().headers()['x-device-key']).toBe(key);
    if (new URL(route.request().frame().url()).pathname === guide) {
      await expect(page.locator('#step-2 .tick input')).toBeChecked();
      await expect(tick(page)).not.toBeChecked();
    }
    await route.fulfill({ json: { plans: [], builds: [newer] } });
  });
  await page.goto('/unlock/saved-build-link');
  await page.getByLabel('Your email').fill(email);
  await page.getByRole('button', { name: 'Unlock my plans' }).click();
  await page.getByRole('link', { name: /Go to my plans/ }).click();
  await page.getByRole('link', { name: /Pick up at step 1/ }).click();
  // The held /me reply waits on two checks of its own while software WebGL draws the model.
  await expect(tick(page)).toBeChecked({ timeout: 20_000 });
  await expect(page.locator('#step-2 .tick input')).not.toBeChecked();
  await page.getByRole('link', { name: /Walk through it in 3D/ }).click();
  await expect(page.getByText('Pick up at step 2?')).toBeVisible();
  await shot(page, info, 'restored-player');
});

test('ST10_AC5 the owned paid guide starts without email and the first tick saves the build', async ({ page }, info) => {
  const paid = { ...plans[0], id: 'paid-shelf', name: 'Paid shelf', access: 'paid' };
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
  await page.route('**/api/v1/plans/paid-shelf', (route) => route.fulfill({ json: { ...detail, ...paid, owned: true } }));
  await page.route('**/api/v1/plans/paid-shelf/configure', (route) =>
    route.fulfill({ json: { ...build, plan: { ...build.plan, id: paid.id } } }));
  const calls: unknown[] = [];
  await page.route(save, async (route) => {
    calls.push(route.request().postDataJSON());
    await route.fulfill({ json: { buildId } });
  });
  await page.route(write, (route) => {
    calls.push(route.request().postDataJSON());
    return route.fulfill({ status: 204 });
  });
  await page.goto('/paid-shelf/build');
  await expect(page.getByRole('heading', { name: /^Build guide:/ })).toBeVisible();
  await expect(page.getByLabel('Your email')).toHaveCount(0);
  expect(calls).toEqual([]);
  await shot(page, info, 'paid-guide');
  await tick(page).check();
  await expect.poll(() => calls).toEqual([
    { planId: paid.id, version: build.plan.version, query: '' }, { ...empty, done: [1] },
  ]);
});
