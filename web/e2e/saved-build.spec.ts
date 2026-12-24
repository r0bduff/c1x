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
const at = { version: build.plan.version, query: '', revision: 0 };
const saved = { buildId, planId: build.plan.id, version: build.plan.version, query: '', revision: 0,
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

test('CR12_AC5 a build saved on another device says a new link was sent and stays on the email step', async ({ page }, info) => {
  await page.route(save, (route) => route.fulfill({ json: { buildId, deviceKey: key } }));
  await page.goto(gate + size); // the fixture's /me holds no build for this device
  await page.getByLabel('Your email').fill(email);
  await submit(page).click();
  await expect(page.getByRole('alert')).toHaveText(
    'This build is already saved with that email. We’ve just sent you a new link. Check your inbox and open it here.');
  await expect(page).toHaveURL(gate + size);
  await expect(submit(page)).toBeEnabled();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(page.viewportSize()!.width);
  await page.screenshot({ path: `../.uat/screenshots/cr12-${info.project.name}-email-sent.png`, fullPage: true });
});

test.describe('when the server refuses', () => {
  test.use({ expectedError: 'status of 4' });

  test('CR12_AC5 too many tries says to wait an hour', async ({ page }) => {
    await page.route(save, (route) => route.fulfill({ status: 429, json: {} }));
    await page.goto(gate + size);
    await page.getByLabel('Your email').fill(email);
    await submit(page).click();
    await expect(page.getByRole('alert')).toHaveText('Too many tries. Try again in an hour.');
  });

  test('CR12_AC7 an owned paid build saved elsewhere shows the server’s words and keeps the ticks', async ({ page }, info) => {
    const words = 'This build is saved on another device. Open the link in its email to pick it up here.';
    const paid = { ...plans[0], id: 'paid-shelf', name: 'Paid shelf', access: 'paid' };
    await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
    await page.route('**/api/v1/plans/paid-shelf', (route) => route.fulfill({ json: { ...detail, ...paid, owned: true } }));
    await page.route('**/api/v1/plans/paid-shelf/configure', (route) =>
      route.fulfill({ json: { ...build, plan: { ...build.plan, id: paid.id } } }));
    await page.route(save, (route) => route.fulfill({ status: 400, json: { errors: { build: [words] } } }));
    const shown = page.getByRole('alert').filter({ hasText: words });
    const fits = async (screen: string) => {
      await expect(shown).toBeInViewport();
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(page.viewportSize()!.width);
      await page.screenshot({ path: `../.uat/screenshots/cr12-${info.project.name}-${screen}.png` });
    };

    await page.goto('/paid-shelf/build');
    await tick(page).check();
    await expect(shown).toHaveText(words);
    await fits('guide-elsewhere');
    await page.reload();
    await expect(tick(page)).toBeChecked();

    await page.getByRole('link', { name: /Walk through it in 3D/ }).click();
    await page.getByRole('button', { name: /Pick up at step/ }).click();
    await expect(shown).toHaveText(words);
    await fits('player-elsewhere');

    // Its emailed link was opened in another tab: the next save works, so the message goes.
    await page.route(write, (route) => route.fulfill({ status: 204 }));
    await page.route(save, (route) => route.fulfill({ json: { buildId, revision: 0 } }));
    await page.getByRole('button', { name: /^Next/ }).click();
    await expect(shown).toHaveCount(0);
  });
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
  expect(writes).toEqual([{ ...empty, ...at, done: [1] }]);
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
    { planId: paid.id, version: build.plan.version, query: '' }, { ...empty, ...at, done: [1] },
  ]);
});

/** A server holding one build of the plan, answering as the real one does (DF-010). */
async function oneBuild(page: Page, progress = empty, planId = build.plan.id) {
  const server = { build: { ...saved, planId, progress }, plans: [] as unknown[], changes: [] as unknown[], saves: 0 };
  await page.addInitScript((k) => localStorage.setItem('c1x-device', k), key);
  await page.route(me, (route) => route.fulfill({ json: { plans: server.plans, builds: [server.build] } }));
  await page.route(save, (route) => {
    server.saves++;
    return route.fulfill({ json: { buildId } });
  });
  await page.route(`**/api/v1/builds/${buildId}`, (route) => {
    const { query, startOver } = route.request().postDataJSON();
    server.changes.push({ query, startOver });
    const { done, have } = server.build.progress;
    if (!startOver && (done.length || have.length)) return route.fulfill({ status: 409, json: {} });
    server.build = { ...server.build, query, revision: server.build.revision + 1, progress: empty, updated: new Date().toISOString() };
    return route.fulfill({ status: 204 });
  });
  await page.route(write, (route) => {
    const { have, done, last, query, revision } = route.request().postDataJSON();
    if (query !== server.build.query || revision !== server.build.revision) return route.fulfill({ status: 409, json: {} });
    server.build = { ...server.build, progress: { have, done, last }, updated: new Date().toISOString() };
    return route.fulfill({ status: 204 });
  });
  return server;
}
const step15 = { have: [], done: Array.from({ length: 15 }, (_, i) => i + 1), last: 15 } as unknown as typeof empty;
const newSize = size.slice(1);
const question = (page: Page) => page.getByRole('heading', { name: 'Change your build?' });
const guideTitle = (page: Page) => page.getByRole('heading', { name: /^Build guide:/ });
const sizeLine = (answer: { summary: { kind: string; text?: string; label: string }[] }) =>
  answer.summary.filter((s) => s.kind === 'single').map((s) => `${s.text} ${s.label}`).join(' · ');

test('DF010_AC1 another size with nothing done changes the build and opens the guide without a question or an email', async ({ page }) => {
  const server = await oneBuild(page);
  await page.goto('/tote-wall' + size);
  await page.getByRole('link', { name: 'Start building →' }).filter({ visible: true }).first().click();
  await expect(guideTitle(page)).toBeVisible();
  await expect(page).toHaveURL(guide + size);
  expect(server.changes).toEqual([{ query: newSize, startOver: undefined }]);
  expect(server.saves).toBe(0);
  await tick(page).check();
  await expect.poll(() => server.build.progress.done).toEqual([1]);
});

test('DF010_AC2 a build with steps done asks first: keep it, or change it and start over', async ({ page }, info) => {
  const server = await oneBuild(page, step15);
  await page.goto(guide);
  await expect(tick(page)).toBeChecked();
  for (const path of [guide, guide + '/steps']) {
    await page.goto(path + size);
    await expect(question(page)).toBeVisible();
    await expect(page).toHaveURL(gate + size);
  }
  await expect(page.getByText(`You're on step 15 of this build: ${sizeLine(build)}. Changing the size starts your steps and shopping list over.`)).toBeVisible();
  await expect(page.getByLabel('Your email')).toHaveCount(0);
  const keep = page.getByRole('link', { name: 'Keep my build' });
  const change = page.getByRole('button', { name: 'Change to this size' });
  for (const button of [keep, change]) expect((await button.boundingBox())!.height).toBeGreaterThanOrEqual(44);
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(page.viewportSize()!.width);
  await page.screenshot({ path: `../.uat/screenshots/df010-${info.project.name}-question.png`, fullPage: true });

  await keep.click();
  await expect(page).toHaveURL(guide);
  await expect(tick(page)).toBeChecked();
  expect(server.changes).toEqual([]);

  await page.goto(guide + size);
  await change.click();
  await expect(page).toHaveURL(guide + size);
  await expect(guideTitle(page)).toBeVisible();
  await expect(page.locator('.tick input:checked')).toHaveCount(0);
  expect(server.changes).toEqual([{ query: newSize, startOver: true }]);

  await page.goto(guide);
  await expect(guideTitle(page)).toBeVisible();
  await expect(tick(page)).toBeVisible();
  await expect(page.locator('.tick input:checked')).toHaveCount(0);
  expect(server.build.query).toBe('');
});

test.describe('a page left open at the old size', () => {
  test.use({ expectedError: 'status of 409' });

  test('DF010_AC4 a tick after the build changed is not saved and shows the question', async ({ page }) => {
    const server = await oneBuild(page);
    await page.goto(guide);
    await expect(tick(page)).toBeVisible();
    server.build = { ...server.build, query: newSize };
    await tick(page).click(); // not check(): the refusal can clear the box before check() reads it back
    await expect(question(page)).toBeVisible();
    await expect(page.getByText(`You're on step 1 of this build: ${sizeLine(sizedBuild)}.`)).toBeVisible();
    expect(server.build.progress).toEqual(empty);
    await page.getByRole('link', { name: 'Keep my build' }).click();
    await expect(page).toHaveURL(guide + size);
    await expect(guideTitle(page)).toBeVisible();
    await expect(page.locator('.tick input:checked')).toHaveCount(0);
  });
});

test('DF010_AC7 an owned paid plan with a build is one card in My plans, and asks before changing size', async ({ page }, info) => {
  const paid = { ...plans[0], id: 'paid-shelf', name: 'Paid shelf', access: 'paid' };
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
  await page.route('**/api/v1/plans/paid-shelf', (route) => route.fulfill({ json: { ...detail, ...paid, owned: true } }));
  await page.route('**/api/v1/plans/paid-shelf/configure', (route) => {
    const answer = route.request().postDataJSON()?.inputs?.bays === '3' ? sizedBuild : build;
    return route.fulfill({ json: { ...answer, plan: { ...answer.plan, id: paid.id } } });
  });
  const server = await oneBuild(page, step15, paid.id);
  server.plans = [{ planId: paid.id, orderNumber: 'C1X-2' }, { planId: paid.id, orderNumber: 'C1X-1' }];

  const card = page.getByRole('region', { name: 'My plans' }).getByRole('listitem');
  await page.goto('/plans');
  await expect(card).toHaveCount(1);
  await expect(card).toContainText('Owned · building');
  await expect(card).toContainText(sizeLine(build));
  await expect(card).toContainText('Pick up at step 15 →');
  await card.scrollIntoViewIfNeeded();
  await page.screenshot({ path: `../.uat/screenshots/df010-${info.project.name}-my-plans.png` });

  await page.goto('/paid-shelf/build' + size);
  await expect(question(page)).toBeVisible();
  await page.getByRole('button', { name: 'Change to this size' }).click();
  await expect(guideTitle(page)).toBeVisible();
  await page.goto('/plans');
  await expect(card).toHaveCount(1);
  await expect(card).toContainText('Pick up at step 1 →');
});

test('DF010_AC7 a paid guide takes no ticks until its build has changed size', async ({ page }) => {
  const paid = { ...plans[0], id: 'paid-shelf', name: 'Paid shelf', access: 'paid' };
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
  await page.route('**/api/v1/plans/paid-shelf', (route) => route.fulfill({ json: { ...detail, ...paid, owned: true } }));
  await page.route('**/api/v1/plans/paid-shelf/configure', (route) =>
    route.fulfill({ json: { ...sizedBuild, plan: { ...sizedBuild.plan, id: paid.id } } }));
  const server = await oneBuild(page, empty, paid.id);
  let release!: () => void;
  const held = new Promise<void>((resolve) => (release = resolve));
  await page.route(`**/api/v1/builds/${buildId}`, async (route) => {
    await held;
    await route.fallback();
  });
  const changing = page.waitForRequest(`**/api/v1/builds/${buildId}`);
  await page.goto('/paid-shelf/build' + size);
  await changing;
  await expect(tick(page)).toHaveCount(0);
  release();
  await tick(page).check();
  await expect.poll(() => server.build.progress.done).toEqual([1]);
  await expect(question(page)).toHaveCount(0);
});

test('the save page of a paid plan with no build to change is the 404', async ({ page }) => {
  const paid = { ...plans[0], id: 'paid-shelf', name: 'Paid shelf', access: 'paid' };
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: [...plans, paid] }));
  await page.route('**/api/v1/plans/paid-shelf', (route) => route.fulfill({ json: { ...detail, ...paid, owned: true } }));
  await page.route('**/api/v1/plans/paid-shelf/configure', (route) =>
    route.fulfill({ json: { ...build, plan: { ...build.plan, id: paid.id } } }));
  await page.goto('/paid-shelf/build/save');
  await expect(page.locator('app-not-found')).toBeVisible();
});
