// The plan page of a plan that draws its own steps (SS-D28), at phone and desktop size.
import { join } from 'node:path';
import paid from '../src/testing/fixtures/file-cabinet-workbench-default.json';
import paidPlan from '../src/testing/fixtures/file-cabinet-workbench-plan.json';
import plans from '../src/testing/fixtures/plans.json';
import { build, serveDrawn } from './drawn';
import { expect, test } from './fixtures';

test.use({ reducedMotion: 'reduce' } as object);

test('SSD28 the model, its sizes, the front view and the pulled apart parts are drawn, and nothing is wider than the page', async ({ page }) => {
  await serveDrawn(page);
  await page.goto('/tote-wall');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Tote storage wall');
  await expect(page.locator('.model .lab')).toHaveCount(2);
  await expect(page.locator('.warn')).toHaveCount(build.checks.filter((c) => c.status !== 'ok').length);

  await page.locator('#dim-h').scrollIntoViewIfNeeded();
  await expect(page.locator('app-ink-drawing').nth(1).locator('.lab')).toHaveCount(2 + 5); // width, height and five rail heights
  await page.locator('#asm-h').scrollIntoViewIfNeeded();
  await expect(page.locator('app-ink-drawing').nth(2).locator('.bub')).toHaveText(build.assembly!.flatMap((a) => a.letters).sort());
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBe(0);
});

test('SSD28 the model pulls apart, zooms and plays its steps', async ({ page }) => {
  await serveDrawn(page);
  await page.goto('/tote-wall');
  await page.getByRole('button', { name: 'Exploded' }).click();
  await expect(page.locator('.model .lab')).toHaveCount(0);
  await page.getByRole('button', { name: 'Zoom in' }).click();
  await page.getByRole('button', { name: 'Reset view' }).click();
  await expect(page.getByRole('button', { name: 'Reset view' })).toHaveCount(0);

  await page.getByRole('button', { name: 'Watch it build' }).click();
  await expect(page.locator('.say')).toContainText('Lay out the back frame'); // past the measuring and cutting
  await expect(page.locator('.model canvas:visible')).toHaveCount(1);
  await expect(page.locator('.say')).toContainText('Screw in the back uprights');
  await page.getByRole('button', { name: 'Stop' }).click();
  await expect(page.locator('.model .lab')).toHaveCount(2);
});

test('SSD28 a changed size goes to the engine, the address and the build link', async ({ page }) => {
  await serveDrawn(page);
  await page.goto('/tote-wall');
  const asked = page.waitForRequest((r) => r.url().endsWith('/configure') && r.postDataJSON()?.inputs?.bays === '5');
  await page.route('**/api/v1/plans/tote-wall/configure', (r) => r.fulfill({ json: { ...build, inputs: { ...build.inputs, ...r.request().postDataJSON()?.inputs } } }));
  await page.getByRole('button', { name: 'Increase Bays' }).click();
  await asked;
  await expect(page).toHaveURL(/bays=5/);
  await expect(page.getByRole('link', { name: 'Start building' }).first()).toHaveAttribute('href', /\/tote-wall\/build\?bays=5/);

  const estimate = page.locator('.total b');
  const before = await estimate.innerText();
  await page.getByRole('textbox', { name: /^Price each/ }).first().fill('0');
  await page.keyboard.press('Tab');
  await expect(estimate).not.toHaveText(before);
  await page.getByRole('button', { name: 'Reset prices' }).click();
  await expect(estimate).toHaveText(before);
});

test('PE40 a paid plan shows its overall sizes, letters and price, never a part\'s size, and its preview ends at the price', async ({ page }) => {
  test.setTimeout(90_000); // every assembly step rests on screen
  await page.route('**/api/v1/plans', (r) => r.fulfill({ json: [...plans, { ...paidPlan, picturesFrom: paidPlan.version }] }));
  await page.route('**/api/v1/tools/*', (r) => r.fulfill({ path: join(__dirname, '../../src/Plans.Data/Reference/Tools', `${r.request().url().split('/').pop()}.json`) }));
  await page.goto(`/${paidPlan.id}`);
  await expect(page.getByRole('button', { name: 'Add to cart' })).toHaveCount(3);
  await expect(page.locator('.model .lab')).toHaveText([paid.extent.widthText, paid.extent.top.text]);
  for (const summary of paid.summary) if (summary.kind === 'single' && !summary.isHeadline) await expect(page.locator('main')).not.toContainText(summary.label!);
  await page.getByRole('button', { name: 'Watch it build' }).click();
  await expect(page.locator('.say')).toContainText('Get the plan for the instructions.', { timeout: 60_000 });
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBe(0);
});

test('DF009 the shelf under the saw stays dark: no MDF shows through its laminate', async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 800 }); // the shelf is found by its place on this page
  await page.route('**/api/v1/plans', (r) => r.fulfill({ json: [...plans, { ...paidPlan, picturesFrom: paidPlan.version }] }));
  await page.route('**/api/v1/tools/*', (r) => r.fulfill({ path: join(__dirname, '../../src/Plans.Data/Reference/Tools', `${r.request().url().split('/').pop()}.json`) }));
  await page.goto(`/${paidPlan.id}`);
  await expect(page.locator('.model .lab')).toHaveCount(2);

  await page.mouse.move(500, 450);
  await page.mouse.down();
  await page.mouse.move(700, 470, { steps: 6 });
  await page.mouse.up();
  for (let i = 0; i < 4; i++) await page.getByRole('button', { name: 'Zoom in' }).click();
  // The open bit of shelf beside the saw: how much redder than blue its reddest point is. Laminate is a grey.
  const brown = async () => {
    const shot = await page.screenshot({ clip: { x: 322, y: 388, width: 12, height: 10 } });
    return page.evaluate(async (base64) => {
      const bitmap = await createImageBitmap(await (await fetch(`data:image/png;base64,${base64}`)).blob());
      const pen = new OffscreenCanvas(bitmap.width, bitmap.height).getContext('2d')!;
      pen.drawImage(bitmap, 0, 0);
      const { data } = pen.getImageData(0, 0, bitmap.width, bitmap.height);
      const reds = Array.from({ length: data.length / 4 }, (_, i) => data[i * 4]);
      return { reddest: Math.max(...reds), warmth: Math.max(...reds.map((r, i) => r - data[i * 4 + 2])) };
    }, shot.toString('base64'));
  };
  await expect.poll(async () => (await brown()).reddest).toBeLessThan(110);
  expect((await brown()).warmth).toBeLessThan(20);
});

test('on a short screen the size card says there is more, and brings it into view', async ({ page, isMobile }) => {
  test.skip(isMobile, 'on a phone the card is part of the page');
  await page.setViewportSize({ width: 1024, height: 620 });
  await serveDrawn(page);
  await page.goto('/tote-wall');
  const card = page.locator('section.size');
  await card.getByText('More options').click();
  const more = card.getByRole('button', { name: 'More below' });
  await expect(more).toBeVisible();
  await expect(async () => {
    if (await more.isVisible()) await more.click({ timeout: 500 });
    await expect(more).toHaveCount(0, { timeout: 500 });
  }).toPass();
  await expect(card.locator('details.more .control').last()).toBeInViewport();
});

test('boxes measured together line up, under labels without the repeated word', async ({ page }) => {
  await page.route('**/api/v1/plans', (r) => r.fulfill({ json: [...plans, { ...paidPlan, picturesFrom: paidPlan.version }] }));
  await page.route('**/api/v1/tools/*', (r) => r.fulfill({ path: join(__dirname, '../../src/Plans.Data/Reference/Tools', `${r.request().url().split('/').pop()}.json`) }));
  await page.goto(`/${paidPlan.id}`);
  const boxes = page.locator('.trio input');
  await expect(boxes).toHaveCount(3);
  expect(await page.locator('.trio label').allInnerTexts()).toEqual(['Width', 'Depth', 'Height']);
  const tops = await boxes.evaluateAll((all) => all.map((e) => Math.round(e.getBoundingClientRect().top)));
  expect(new Set(tops).size).toBe(1);
});
