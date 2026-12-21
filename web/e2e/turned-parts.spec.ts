import { expect, test } from './fixtures';
import wall from '../src/testing/fixtures/tote-wall-default.json';
import turns from '../src/testing/fixtures/turned-parts.json';

test('CR36_AC6 the plan shows tilted parts, slope notes and Watch it build', async ({ page }, info) => {
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  await page.route('**/api/v1/plans/tote-wall/configure', (route) => route.fulfill({
    json: { ...wall, parts: turns.parts, extent: turns.extent, steps: turns.steps, summary: [], checks: [] },
  }));

  await page.goto('/tote-wall');
  const model = page.locator('app-parts-viewer');
  await model.scrollIntoViewIfNeeded();
  await expect(model.locator('canvas[data-ready]')).toBeVisible({ timeout: 20_000 });
  const watch = page.getByRole('button', { name: 'Watch it build' });
  await watch.click();
  const skip = page.getByRole('button', { name: 'Skip to the end' });
  await expect(skip).toBeVisible();
  await model.screenshot({ path: info.outputPath('tilted-watch.png') });
  await skip.click();
  await expect(watch).toBeVisible();
  await model.screenshot({ path: info.outputPath('tilted-model.png') });

  const figure = page.locator('app-plan-figures app-plan-drawing').first();
  const polygons = figure.locator('polygon');
  await expect(polygons).toHaveCount(turns.parts.length);
  for (const p of turns.parts) {
    const { rise, run, about } = p.rotation;
    await expect(figure.getByText(`Slope ${rise} in ${run} about ${about}`, { exact: false })).toBeVisible();
  }
  const board = turns.parts.find((p) => p.id === 'PE-GC-62')!;
  const box = await polygons.first().evaluate((p) => {
    const { width, height } = (p as SVGGraphicsElement).getBBox();
    return { width, height };
  });
  expect(box.width / box.height).toBeCloseTo(board.size.x / board.size.y, 3);
  await figure.screenshot({ path: info.outputPath('tilted-drawing.png') });
});
