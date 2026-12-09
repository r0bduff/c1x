// Steps more than one browser test needs.
import type { Locator, Page } from '@playwright/test';

/** Waits until the picture stops changing, then returns it. */
export async function settled(canvas: Locator): Promise<Buffer> {
  let last = await canvas.screenshot();
  for (let tries = 0; tries < 20; tries++) {
    await canvas.page().waitForTimeout(250);
    const next = await canvas.screenshot();
    if (next.equals(last)) return next;
    last = next;
  }
  throw new Error('the model never stopped moving');
}

/** One finger down at `from`, dragged to `to`, then lifted: real touch input through the browser. */
export async function swipe(
  page: Page,
  from: { x: number; y: number },
  to: { x: number; y: number },
) {
  const cdp = await page.context().newCDPSession(page);
  const at = (t: number) => ({
    x: from.x + (to.x - from.x) * t,
    y: from.y + (to.y - from.y) * t,
  });
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [from] });
  for (let i = 1; i <= 10; i++) {
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [at(i / 10)] });
  }
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  await cdp.detach();
}
