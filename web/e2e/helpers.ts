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

/** Keep the last WebGL frame readable even after the browser has painted the page. */
export async function preserveModelFrame(page: Page): Promise<void> {
  await page.addInitScript(() => {
    HTMLCanvasElement.prototype.getContext = new Proxy(HTMLCanvasElement.prototype.getContext, {
      apply(getContext, canvas, [kind, options]) {
        return Reflect.apply(getContext, canvas, [
          kind,
          kind === 'webgl2' ? { ...options, preserveDrawingBuffer: true } : options,
        ]);
      },
    });
  });
}

/** Read the settled model without resampling it or including the page's font overlays. */
export async function modelPixels(canvas: Locator): Promise<Buffer> {
  await settled(canvas);
  const png = await canvas.evaluate((element: HTMLCanvasElement) => element.toDataURL().split(',')[1]);
  return Buffer.from(png, 'base64');
}

/**
 * Hands the drawn model a new build, the way a page will give it new inputs. No page changes the model yet
 * (ST-08 and the configurator will), so PartsViewer listens for this event on its canvas (ST-07).
 */
export const giveModel = (canvas: Locator, build: { parts: unknown; extent: unknown }) =>
  canvas.evaluate((el, b) => el.dispatchEvent(new CustomEvent('c1x:set-model', { detail: b })), {
    parts: build.parts,
    extent: build.extent,
  });

/**
 * Turns the drawn model to a preset view, as the 3D / Front / Side buttons did before EP-Plan-Page/ST-01 took them
 * off the page: PartsViewer listens for this event on its canvas. Like the buttons, it stops the spin.
 */
export const showView = (page: Page, preset: '3D' | 'Front' | 'Side' | 'Top') =>
  page
    .locator('app-parts-viewer canvas')
    .first()
    .evaluate((el, view) => el.dispatchEvent(new CustomEvent('c1x:set-view', { detail: view })), {
      '3D': 'iso',
      Front: 'front',
      Side: 'side',
      Top: 'top',
    }[preset]);

/**
 * The model's screen bounds as fractions of the canvas (0 to 1): the smallest box around every pixel
 * that is darker than the page and its grid lines. Pine, charcoal, orange and the graphite edges are
 * all darker; the page (#FBFBF8) and the floor grid (#D9D7D0 and paler) are not. Orange-hued pixels are
 * left out: the dimension lines (ST-09) are orange and lie outside the build, and totes' orange lids lie inside it.
 */
export async function modelBounds(canvas: Locator, picture?: Buffer) {
  // A picture already taken (settled() returns one) saves a screenshot: about 1 s each on CI (CR-14).
  const png = (picture ?? (await canvas.screenshot({ style: 'app-parts-viewer .zoom { visibility: hidden; }' }))).toString('base64');
  return canvas.page().evaluate(async (base64) => {
    const bytes = Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
    const bitmap = await createImageBitmap(new Blob([bytes], { type: 'image/png' }));
    const context = new OffscreenCanvas(bitmap.width, bitmap.height).getContext('2d')!;
    context.drawImage(bitmap, 0, 0);
    const { data, width, height } = context.getImageData(0, 0, bitmap.width, bitmap.height);
    let [x0, y0, x1, y1] = [width, height, -1, -1];
    for (let y = 0; y < height; y++) {
      for (let x = 0; x < width; x++) {
        const i = (y * width + x) * 4;
        const [r, g, b] = [data[i], data[i + 1], data[i + 2]];
        // Orange's hue stays the same as a thin line blends into the page: green is a third of the way from blue
        // to red. Pine, in any light, is three fifths of the way.
        const orange = r - b > 25 && g - b < 0.45 * (r - b);
        if (data[i + 3] > 0 && !orange && 0.299 * r + 0.587 * g + 0.114 * b < 200) {
          [x0, y0, x1, y1] = [Math.min(x0, x), Math.min(y0, y), Math.max(x1, x + 1), Math.max(y1, y + 1)];
        }
      }
    }
    return { x0: x0 / width, y0: y0 / height, x1: x1 / width, y1: y1 / height };
  }, png);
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
