// EP-Home-and-About/CR-11: no tip jar anywhere, run as `phone` and `desktop`. Screenshots: test-results/shots/<size>-cr11-*.png.
import { readdirSync, readFileSync } from 'node:fs';
import type { Page, TestInfo } from '@playwright/test';
import { expect, test } from './fixtures';
import build from '../src/testing/fixtures/tote-wall-default.json';

async function noTipJar(page: Page, info: TestInfo, name: string) {
  await expect(page.locator('#coffee')).toHaveCount(0);
  await expect(page.locator('body')).not.toContainText(/tip jar|coffee/i);
  await expect(page.locator('a[href$="/about#coffee"]')).toHaveCount(0);
  await page.screenshot({ path: `test-results/shots/${info.project.name}-cr11-${name}.png`, fullPage: true });
}

test('CR11_AC1 CR11_AC2 Home has no tip jar and the About story spans the section', async ({ page }, info) => {
  await page.goto('/');
  await page.locator('#about-c1x').scrollIntoViewIfNeeded();
  const [story, content] = await page.locator('#about-c1x').evaluate((section) => {
    const css = getComputedStyle(section);
    return [
      section.querySelector('.story')!.getBoundingClientRect().width,
      section.clientWidth - parseFloat(css.paddingLeft) - parseFloat(css.paddingRight),
    ];
  });
  expect(Math.abs(story - content)).toBeLessThan(1);
  await noTipJar(page, info, 'home');
});

test('CR11_AC1 About has no tip jar', async ({ page }, info) => {
  await page.goto('/about');
  await expect(page.locator('h1')).toBeVisible();
  await noTipJar(page, info, 'about');
});

test('CR11_AC1 the build page finish line has no tip jar', async ({ page }, info) => {
  await page.goto('/tote-wall/build');
  await expect(page.locator('#finish')).toBeVisible();
  await noTipJar(page, info, 'finish-line');
});

test('CR11_AC1 the step player finished screen has no tip jar', async ({ page }, info) => {
  await page.goto('/tote-wall/build/steps');
  await expect(page.locator('app-parts-viewer canvas[data-ready]')).toBeAttached({ timeout: 30_000 });
  for (let i = 0; i < build.steps.length; i++) await page.keyboard.press('ArrowRight');
  await expect(page.locator('h1')).toContainText('Finished: your ');
  await noTipJar(page, info, 'finished');
});

test('CR11_AC4 no coffee-card or tip-url file is left', () => {
  const files = readdirSync('src', { recursive: true, encoding: 'utf8' });
  expect(files.filter((f) => /(coffee-card|tip-url)\./.test(f))).toEqual([]);
});

test('CR11_AC5 the design system has no tip jar words', () => {
  expect(readFileSync('../docs/design/system/DESIGN-SYSTEM.md', 'utf8')).not.toMatch(/buy me a coffee|tip jar|tip link/i);
});
