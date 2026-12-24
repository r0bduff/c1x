// EP-Paid-Plans/CR-13: a saved build opens on the plan version it was saved with. The tote wall gets a second version here:
// the newest (2) defaults to another size, version 1 is the recorded default build.
import type { Page, TestInfo } from '@playwright/test';
import build from '../src/testing/fixtures/tote-wall-default.json';
import sizedBuild from '../src/testing/fixtures/tote-wall-3x4.json';
import detail from '../src/testing/fixtures/tote-wall-plan.json';
import plans from '../src/testing/fixtures/plans.json';
import { expect, test } from './fixtures';

test.describe.configure({ timeout: 60_000 }); // software WebGL in CI, like the viewer specs
test.use({ savedToteBuild: false });

const guide = '/tote-wall/build';
const sized = 'bays=3&gap=1&rows=4';
const buildId = 'TEST1234';
type Answer = typeof build;
const at = (answer: unknown, version: number) => {
  const a = answer as Answer;
  return { ...a, plan: { ...a.plan, version } };
};
const sizeLine = (answer: { summary: { kind: string; text?: string; label: string }[] }) =>
  answer.summary.filter((s) => s.kind === 'single').map((s) => `${s.text} ${s.label}`).join(' · ');
/** How many of each cut part the engine's answer holds: the cut list's Qty column. */
const quantities = (answer: { parts: { role: string; letter?: string | null; lengthText?: string; partNumber: string }[] }) => {
  const counts = new Map<string, number>();
  for (const p of answer.parts) {
    if (p.role === 'cut' && p.letter && p.lengthText) counts.set(p.partNumber, (counts.get(p.partNumber) ?? 0) + 1);
  }
  return [...counts.values()].map(String).sort();
};
const cutList = async (page: Page) => (await page.locator('#cut td[data-label="Qty"]').allTextContents()).map((t) => t.trim()).sort();
const tick = (page: Page) => page.locator('#step-1 .tick input');
const title = (page: Page) => page.getByRole('heading', { name: /^Build guide:/ });
const shot = (page: Page, info: TestInfo, screen: string) =>
  page.screenshot({ path: `../.uat/screenshots/cr13-${info.project.name}-${screen}.png` });

/**
 * One change of size: the address has every value of the version 1 size (defaults too), and the build is saved without the
 * newest version's defaults (bays 3), as every link writes it. So the player opens the same build, step 1 done, unasked.
 */
async function expectMoved(page: Page, server: Awaited<ReturnType<typeof twoVersions>>, startOver?: boolean) {
  const address = new URL(page.url()).searchParams;
  for (const [key, value] of Object.entries(sizedBuild.inputs)) expect(address.get(key), key).toBe(value);
  const change = server.changes[0] as { query: string; startOver?: boolean };
  expect(change.startOver).toBe(startOver);
  const sent = new URLSearchParams(change.query);
  expect(sent.get('rows')).toBe('4');
  expect(sent.has('bays')).toBe(false);

  await tick(page).check();
  await expect.poll(() => server.build?.progress.done).toEqual([1]);
  await page.getByRole('link', { name: /Walk through it in 3D/ }).click();
  await expect(page.getByRole('button', { name: 'Pick up at step 2' })).toBeVisible();
  await expect(page).toHaveURL(/\/build\/steps\?/);
  expect(server.changes).toHaveLength(1);
}

/** A server with both versions of the tote wall and, unless `version` is null, one build of it on this device. */
async function twoVersions(page: Page, { version = 1 as number | null, query = '', done = [1] } = {}) {
  const server = {
    build: version === null ? null : { buildId, planId: build.plan.id, version, query, revision: 0,
      updated: '2020-01-01T00:00:00Z', progress: { have: [] as string[], done, last: done.length } },
    asked: [] as unknown[], saves: [] as unknown[], changes: [] as unknown[], writes: [] as unknown[],
  };
  await page.addInitScript(() => localStorage.setItem('c1x-device', 'versions-device'));
  await page.route('**/api/v1/plans', (route) =>
    route.fulfill({ json: plans.map((p) => (p.id === build.plan.id ? { ...p, version: 2 } : p)) }));
  await page.route(/\/api\/v1\/plans\/tote-wall(\?.*)?$/, (route) => {
    const asked = new URL(route.request().url()).searchParams.get('version');
    if (asked === '1') return route.fulfill({ json: detail });
    if (asked !== null && asked !== '2') return route.fulfill({ status: 404, json: {} });
    const inputs = detail.inputs.map((i) => (i.key === 'bays' ? { ...i, default: 3 } : i));
    return route.fulfill({ json: { ...detail, version: 2, inputs } });
  });
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => {
    const body = route.request().postDataJSON() as { inputs?: Record<string, string>; version?: number };
    server.asked.push(body);
    if (body.version && body.version > 2) return route.fulfill({ status: 404, json: {} });
    const answer = body.version === 1 && !body.inputs ? build : sizedBuild;
    return route.fulfill({ json: at(answer, body.version ?? 2) });
  });
  await page.route('**/api/v1/me', (route) => route.fulfill({ json: { plans: [], builds: server.build ? [server.build] : [] } }));
  await page.route('**/api/v1/builds', (route) => {
    const body = route.request().postDataJSON();
    server.saves.push(body);
    server.build = { buildId, planId: body.planId, version: body.version, query: body.query, revision: 0,
      updated: new Date().toISOString(), progress: { have: [], done: [], last: 0 } };
    return route.fulfill({ json: { buildId } });
  });
  await page.route(`**/api/v1/builds/${buildId}`, (route) => {
    const body = route.request().postDataJSON();
    server.changes.push(body);
    server.build = { ...server.build!, version: 2, query: body.query, revision: 1, updated: new Date().toISOString(),
      progress: { have: [], done: [], last: 0 } };
    return route.fulfill({ status: 204 });
  });
  await page.route(`**/api/v1/builds/${buildId}/progress`, (route) => {
    const body = route.request().postDataJSON();
    server.writes.push(body);
    server.build = { ...server.build!, updated: new Date().toISOString(),
      progress: { have: body.have, done: body.done, last: body.last } };
    return route.fulfill({ status: 204 });
  });
  return server;
}

test('CR13_AC1 CR13_AC2 a version 1 build opens from My plans with its cut list and ticks, and the player saves to it', async ({ page }, info) => {
  const server = await twoVersions(page);
  await page.goto('/plans');
  const card = page.getByRole('region', { name: 'My plans' }).getByRole('listitem');
  await expect(card).toContainText(sizeLine(build));
  await expect(card.getByRole('link')).toHaveAttribute('href', guide + '?version=1');
  await card.scrollIntoViewIfNeeded();
  await shot(page, info, 'my-plans');

  await card.getByRole('link').click();
  await expect(title(page)).toBeVisible();
  await expect(tick(page)).toBeChecked();
  await expect(page.getByText(sizeLine(build), { exact: true })).toBeVisible();
  expect(quantities(build)).not.toEqual(quantities(sizedBuild));
  expect(await cutList(page)).toEqual(quantities(build));
  await page.locator('#cut').scrollIntoViewIfNeeded();
  await shot(page, info, 'guide');

  // CR13_AC2
  await page.getByRole('link', { name: /Walk through it in 3D/ }).click();
  await expect(page).toHaveURL(guide + '/steps?version=1');
  await page.getByRole('button', { name: 'Pick up at step 2' }).click();
  await page.getByRole('button', { name: /^Next/ }).click();
  await expect.poll(() => server.writes.at(-1)).toEqual({ have: [], done: [1, 2], last: 2, version: 1, query: '', revision: 0 });
  await shot(page, info, 'player');
  await expect(page.getByRole('link', { name: 'Build guide' })).toHaveAttribute('href', guide + '?version=1');
  expect(server.changes).toEqual([]);
  expect(server.saves).toEqual([]);
});

test('CR13_AC3 with no version the newest is used: My plans, the guide and a new build', async ({ page }) => {
  const server = await twoVersions(page, { version: null });
  await page.goto(guide + '/save');
  await page.getByLabel('Your email').fill('builder@example.com');
  await page.getByRole('button', { name: 'Start building →' }).click();
  await expect(title(page)).toBeVisible();
  await expect(page).toHaveURL(guide);
  expect(server.saves).toEqual([{ email: 'builder@example.com', planId: build.plan.id, version: 2, query: expect.any(String) }]);
  expect(server.asked).not.toContainEqual(expect.objectContaining({ version: expect.anything() }));

  await page.goto('/plans');
  const link = page.getByRole('region', { name: 'My plans' }).getByRole('link', { name: /Pick up at step/ });
  await expect(link).not.toHaveAttribute('href', /version/);
});

test('CR13_AC4 a default that version 2 changed stays as it was for the version 1 build', async ({ page }) => {
  const server = await twoVersions(page);
  await page.goto(guide + '?version=1');
  await expect(tick(page)).toBeChecked();
  // The address leaves bays out: version 1 is asked with no inputs, so its default (4) holds.
  await expect(page.getByText(sizeLine(build), { exact: true })).toBeVisible();
  expect(server.asked).toEqual([{ version: 1 }]);
  // Edit plan goes to the newest version, whose default is 3, so it says 4.
  const edit = new URL((await page.getByRole('link', { name: '← Edit plan' }).getAttribute('href'))!, 'http://localhost');
  expect(edit.pathname).toBe('/tote-wall');
  expect(edit.searchParams.get('bays')).toBe(String(build.inputs.bays));
  expect(edit.searchParams.has('version')).toBe(false);
});

test('CR13_AC8 Edit plan goes to the plan page at the same sizes with no version', async ({ page }) => {
  await twoVersions(page, { query: sized });
  await page.goto(`${guide}?${sized}&version=1`);
  await expect(tick(page)).toBeChecked();
  const edit = page.getByRole('link', { name: '← Edit plan' });
  await expect(edit).not.toHaveAttribute('href', /version/);
  for (const pair of sized.split('&')) await expect(edit).toHaveAttribute('href', new RegExp(`[?&]${pair}(&|$)`));
  await edit.click();
  // The plan page then leaves out what is the newest version's default (bays 3).
  await expect(page).toHaveURL(/\/tote-wall\?(?!.*version).*rows=4/);
});

test('CR13_AC1 the newest guide asks before moving a version 1 build, and Keep my build goes back to version 1', async ({ page }) => {
  const server = await twoVersions(page);
  await page.goto(guide);
  await expect(page.getByRole('heading', { name: 'Change your build?' })).toBeVisible();
  await expect(page.getByText(`You're on step 1 of this build: ${sizeLine(build)}.`)).toBeVisible();
  await page.getByRole('link', { name: 'Keep my build' }).click();
  await expect(page).toHaveURL(guide + '?version=1');
  await expect(tick(page)).toBeChecked();
  expect(server.changes).toEqual([]);
});

test('CR13_AC8 another size at an old version moves the build and drops the version from the address', async ({ page }) => {
  const server = await twoVersions(page, { done: [] });
  await page.goto(`${guide}?${sized}&version=1`);
  await expect(page).not.toHaveURL(/version=/);
  await expect(title(page)).toBeVisible();
  await expectMoved(page, server);
});

test('CR13_AC8 Change to this size from an old version opens the newest guide', async ({ page }) => {
  const server = await twoVersions(page);
  await page.goto(`${guide}?${sized}&version=1`);
  await page.getByRole('button', { name: 'Change to this size' }).click();
  await expect(page).not.toHaveURL(/version=|save/);
  await expect(title(page)).toBeVisible();
  await expectMoved(page, server, true);
});

test('CR13_AC8 Back to the plan from the email form keeps the version 1 size', async ({ page }) => {
  await twoVersions(page, { version: null });
  await page.goto(guide + '/save?version=1');
  const back = page.getByRole('link', { name: '← Back to the plan' });
  await expect(back).toHaveAttribute('href', new RegExp(`[?&]bays=${build.inputs.bays}(&|$)`));
  await expect(back).not.toHaveAttribute('href', /version/);
});

test.describe('a version that does not exist', () => {
  test.use({ expectedError: 'status of 404' });

  test('CR13_AC5 the guide, player and save page show page not found', async ({ page }, info) => {
    await twoVersions(page);
    for (const path of [guide, guide + '/steps', guide + '/save']) {
      for (const version of ['9', 'abc']) {
        await page.goto(`${path}?version=${version}`);
        await expect(page.locator('app-not-found')).toBeVisible();
      }
    }
    await shot(page, info, 'not-found');
  });
});
