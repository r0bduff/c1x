// The build page of a plan that draws its own steps (PE-D40), at phone and desktop size.
import { build, serveDrawn, wall } from './drawn';
import { expect, test } from './fixtures';

test.use({ reducedMotion: 'reduce' } as object);

test('PE40 every step has its words, its picture and its letters, and Finish opens the end of the page', async ({ page }) => {
  await serveDrawn(page);
  await page.goto('/tote-wall/build');
  await expect(page.getByRole('heading', { name: 'Do you have everything?' })).toBeVisible();
  await expect(page.locator('#finish')).toHaveCount(0);
  await page.getByRole('button', { name: 'Go to the next step' }).click();
  await expect(page.locator('app-step-player canvas')).toBeVisible();

  for (const [i, step] of build.steps.entries()) {
    await expect(page.locator('.card h3')).toHaveText(step.title);
    const marks = step.picture.marks.length;
    await expect(page.locator('.lab')).toHaveCount(marks);
    if (/\([A-Z]\)/.test(step.caption)) await expect(page.locator('.tag').first()).toBeVisible();
    await page.getByRole('button', { name: i === build.steps.length - 1 ? 'Finish' : 'Next step', exact: true }).click();
  }
  await expect(page.locator('#finish')).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth - innerWidth)).toBe(0);
});

test('PE40 a letter lights its part, the list jumps to a step, and ticks and steps are kept', async ({ page, isMobile }) => {
  await serveDrawn(page);
  await page.goto('/tote-wall/build');
  await page.locator('.have input').first().check();
  await page.getByRole('button', { name: 'Go to the next step' }).click();
  await page.getByRole('button', { name: 'Next step', exact: true }).click();
  const letter = page.locator('.uses button').first();
  await (isMobile ? letter.tap() : letter.hover());
  await expect(letter).toHaveClass(/on/);
  await page.getByRole('button', { name: 'All steps' }).click();
  await page.getByRole('dialog').getByRole('button', { name: /Stand the frames/ }).click();
  await expect(page.locator('.card h3')).toHaveText('Stand the frames');

  await page.reload();
  await expect(page.locator('.have input').first()).toBeChecked();
  await expect(page.locator('.card .where')).toContainText('Step 2 of');
});

test('ST10 the step that screws the build to the wall waits for its tick', async ({ page }) => {
  // No live plan with pictures marks such a step yet, so this answer's own wall step is marked here.
  const title = 'Anchor the rack';
  await serveDrawn(page, { ...wall, steps: wall.steps.map((s) => ({ ...s, anchor: s.title === title })) } as typeof wall);
  await page.goto('/tote-wall/build/steps?mounting=wall'); // the old step player's address
  await expect(page).toHaveURL(/\/tote-wall\/build\?mounting=wall/);
  await page.getByRole('button', { name: 'All steps' }).click();
  await page.getByRole('dialog').getByRole('button', { name: title }).click();
  const next = page.getByRole('button', { name: 'Next step', exact: true });
  await expect(next).toBeDisabled();
  await page.getByLabel("I checked it's in the studs").check();
  await expect(next).toBeEnabled();
});

test('finishing saves the last step, and never a position past it', async ({ page }) => {
  await serveDrawn(page);
  const sent: { done: number[]; last: number }[] = [];
  await page.route('**/api/v1/builds/*/progress', (r) => {
    sent.push(r.request().postDataJSON());
    return r.fulfill({ status: 204 });
  });
  await page.goto('/tote-wall/build');
  await page.getByRole('button', { name: 'All steps' }).click();
  await page.locator('dialog[open] li button').last().click();
  await page.getByRole('button', { name: 'Finish', exact: true }).click();
  await expect.poll(() => sent.at(-1)?.done).toContain(build.steps.length);
  expect(sent.at(-1)!.last).toBe(build.steps.length);
});
