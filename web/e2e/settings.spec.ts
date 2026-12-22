// EP-Plan-Page/ST-02: the settings panel, in a real browser at phone (375 x 812, touch) and desktop (1280 x 800).
// Every word comes from the recorded plan description; no configure call goes out yet (ST-03 sends the values), so
// fixtures.ts fails any test that sends one.
import type { Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { expect, test } from './fixtures';

type Input = { key: string; label: string; type: string; optional?: boolean; visibleWhen: { key: string } | null; max?: number };
const plan: { inputs: Input[] } = JSON.parse(
  readFileSync(join(__dirname, '../src/testing/fixtures/tote-wall-plan.json'), 'utf8'),
);
const firstNumber = plan.inputs.find((i) => i.type === 'number' && !i.optional && !i.visibleWhen)!;
const catalog = plan.inputs.find((i) => i.type === 'catalog-ref')!;
const optional = plan.inputs.find((i) => i.optional)!;
const custom = plan.inputs.filter((i) => i.visibleWhen?.key === catalog.key);

async function open(page: Page) {
  await page.goto('/tote-wall');
  const panel = page.locator('app-plan-settings');
  await expect(panel.locator('.control').first()).toBeVisible();
  return panel;
}

/** Shows every kind of control: the collapsed group open, the custom sizes and the optional number. */
async function showEverything(page: Page) {
  const panel = await open(page);
  await panel.getByRole('button', { name: 'More options' }).click();
  await panel.getByLabel(catalog.label, { exact: true }).selectOption('custom');
  await panel.locator(`#start-${optional.key}`).click();
  return panel;
}

test('ST02_AC3 + stops at the plan’s limit, disabled there and announced', async ({ page }) => {
  const panel = await open(page);
  const box = panel.locator(`#value-${firstNumber.key}`);
  const plus = panel.getByRole('button', { name: `Increase ${firstNumber.label}` });
  for (let n = Number(await box.inputValue()); n < firstNumber.max!; n++) await plus.click();
  await expect(box).toHaveValue(String(firstNumber.max));
  await expect(plus).toHaveAttribute('aria-disabled', 'true');
  await plus.click({ force: true }); // still focusable and pressable at the limit: it says so instead of moving
  await expect(box).toHaveValue(String(firstNumber.max));
  await expect(panel.locator('p[aria-live]')).toHaveText(`${firstNumber.label} is at its maximum`);
});

test('ST02_AC4 typed text stays in the box as typed, and nothing breaks', async ({ page }) => {
  const panel = await open(page);
  const box = panel.locator(`#value-${firstNumber.key}`);
  for (const typed of ['1 1/2', '3/4', 'abc']) {
    await box.fill(typed);
    await box.press('Enter');
    await expect(box).toHaveValue(typed);
  }
});

test('ST02_AC5 Custom size shows the custom sizes; a named tote hides them again', async ({ page }) => {
  const panel = await open(page);
  const select = panel.getByLabel(catalog.label, { exact: true });
  const named = await select.inputValue();
  for (const i of custom) await expect(panel.locator(`[data-key="${i.key}"]`)).toHaveCount(0);
  await select.selectOption('custom');
  for (const i of custom) await expect(panel.getByLabel(i.label, { exact: true })).toBeVisible();
  await select.selectOption(named);
  for (const i of custom) await expect(panel.locator(`[data-key="${i.key}"]`)).toHaveCount(0);
});

test('ST02_AC6 "+ Set a max" opens the stepper and × takes it away', async ({ page }) => {
  const panel = await open(page);
  // The lazy viewer adds its controls as it finishes drawing. Let that layout settle before clicking below it.
  await page.locator('section.model canvas').scrollIntoViewIfNeeded();
  await expect(page.getByRole('group', { name: 'Zoom', exact: true })).toBeVisible();
  await panel.locator(`#start-${optional.key}`).click();
  await expect(panel.locator(`#value-${optional.key}`)).toBeFocused();
  await panel.getByRole('button', { name: `Clear ${optional.label}` }).click();
  await expect(panel.locator(`#value-${optional.key}`)).toHaveCount(0);
  await expect(panel.locator(`#start-${optional.key}`)).toBeFocused();
});

test('ST02_AC7 "More options" starts closed and opens by tap and by keyboard', async ({ page }) => {
  const panel = await open(page);
  const more = panel.getByRole('button', { name: 'More options' });
  const group = page.locator(`#${await more.getAttribute('aria-controls')}`);
  await expect(more).toHaveAttribute('aria-expanded', 'false');
  await expect(group).toBeHidden();

  await more.tap().catch(() => more.click()); // tap on the phone project, click on desktop
  await expect(more).toHaveAttribute('aria-expanded', 'true');
  await expect(group).toBeVisible();

  await more.focus();
  await page.keyboard.press('Enter');
  await expect(group).toBeHidden();
  await page.keyboard.press('Space');
  await expect(more).toHaveAttribute('aria-expanded', 'true');
  await expect(group).toBeVisible();
});

test('ST02_AC8 every control is reachable by keyboard and at least 44 px, with no sideways scroll', async ({
  page,
  isMobile,
}, info) => {
  test.slow(); // two widths and a tab walk on software WebGL took 32 s on a busy CI runner
  for (const width of isMobile ? [375, 360] : [1280]) {
    await page.setViewportSize({ width, height: isMobile ? 812 : 800 });
    const panel = await showEverything(page);

    // Targets: buttons, typed boxes, selects, and the labels that hold the pills and switches.
    const targets = panel.locator('button, input.value, select, label.option, label.switch');
    expect(await targets.count()).toBeGreaterThan(10);
    for (const b of await targets.evaluateAll((els) =>
      els.map((e) => ({ what: e.outerHTML.slice(0, 60), ...e.getBoundingClientRect().toJSON() })),
    )) {
      expect(b.height, b.what).toBeGreaterThanOrEqual(44);
      expect(b.width, b.what).toBeGreaterThanOrEqual(44);
    }
    for (const w of await panel.locator('button.step').evaluateAll((els) => els.map((e) => e.getBoundingClientRect().width))) {
      expect(w).toBeGreaterThanOrEqual(48);
    }
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(width);

    // Keyboard: Tab from the panel's first control reaches every control in it (one stop per radio group).
    const reachable = await panel
      .locator('button, input:not([type="radio"]), select, [role="radiogroup"]')
      .evaluateAll((els) => els.map((e) => e.id || e.getAttribute('aria-label') || e.textContent!.trim()));
    const reached = new Set<string>();
    await panel.locator('button, input, select').first().focus();
    for (let n = 0; n < reachable.length + 5; n++) {
      reached.add(
        await page.evaluate(() => {
          const e = document.activeElement!;
          const group = e.closest('[role="radiogroup"]');
          const at = group ?? e;
          return at.id || at.getAttribute('aria-label') || at.textContent!.trim();
        }),
      );
      await page.keyboard.press('Tab');
    }
    expect(reachable.filter((name) => !reached.has(name))).toEqual([]);
  }
  await page.evaluate(() => scrollTo(0, 0));
  await page.locator('app-plan-settings').screenshot({ path: `test-results/shots/${info.project.name}-plan-settings.png` });
  await page.screenshot({ path: `test-results/shots/${info.project.name}-plan-settings-page.png`, fullPage: true });
});

test('ST02_AC8 phone: a focused typed box stays in view, above where the keyboard opens', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'phone only');
  const panel = await showEverything(page);
  await page.evaluate(() => scrollTo(0, 0));
  for (const key of [firstNumber.key, custom.at(-1)!.key, optional.key]) {
    await panel.locator(`#value-${key}`).focus();
    await expect(panel.locator(`#value-${key}`)).toHaveAttribute('inputmode', 'decimal');
    const box = (await panel.locator(`#value-${key}`).boundingBox())!;
    const height = await page.evaluate(() => innerHeight);
    expect(box.y, key).toBeGreaterThanOrEqual(0);
    expect(box.y + box.height, key).toBeLessThanOrEqual(height * 0.6); // the keyboard takes the bottom ~40%
    await page.evaluate(() => scrollTo(0, 0));
  }
});
