// EP-Site-Shell/ST-17: the "Show us your build" page, run as `phone` and `desktop`.
// Screenshots: test-results/shots/<size>-share-*.png.
import type { Page } from '@playwright/test';
import { expect, test } from './fixtures';
import plans from '../src/testing/fixtures/plans.json';
import toteBuild from '../src/testing/fixtures/tote-wall-default.json';

const paid = (id: string, name: string) => ({ ...plans[0], id, name, access: 'paid', released: true });
const listed = [...plans, paid('file-cabinet-workbench', 'File cabinet workbench'), paid('cold-frame', 'Cold frame')];

const tote = { planId: 'tote-wall', name: 'Tote storage wall', bought: false, email: 'r•••@gmail.com', sent: false };
const frame = { planId: 'cold-frame', name: 'Cold frame', bought: true, email: 'b•••@example.com', sent: false };

const onTheWay = 'Your discount code is on its way to r•••@gmail.com.';
const linkOnTheWay =
  'If that address has plans or a saved build here, a link is on the way. It can take a few minutes, and it sometimes lands in spam or promotions.';
const png = {
  name: 'bench.png',
  mimeType: 'image/png',
  buffer: Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAgAAAAGCAIAAABxZ0isAAAAEUlEQVR4nGPYOS0GK2IYSAkAiA9QEQ1qCN8AAAAASUVORK5CYII=', 'base64'),
};

type Sent = { fields: Record<string, string>; photos: { type: string; width: number; height: number; exif: boolean }[] };

/** The device's plans and saved builds, a paid plan on the list, and every form that goes out. */
async function open(
  page: Page,
  { mine = [tote, frame], address = '/share', reply = () => ({ status: 202, json: { message: onTheWay } }) as object, siteKey = '', newest = 1 } = {},
) {
  await page.addInitScript(() => {
    const forms: FormData[] = ((window as unknown as { forms: FormData[] }).forms = []);
    const keep = (body: unknown) => body instanceof FormData && forms.push(body);
    const send = XMLHttpRequest.prototype.send;
    XMLHttpRequest.prototype.send = function (body) {
      keep(body);
      send.call(this, body);
    };
    const get = window.fetch.bind(window);
    window.fetch = (url, init) => {
      keep(init?.body);
      return get(url, init);
    };
  });
  await page.route('**/api/v1/plans', (route) => route.fulfill({ json: listed.map((p) => ({ ...p, version: newest })) }));
  // The next build's card draws the plan's default build; the tote wall's needs no tool models.
  await page.route('**/api/v1/plans/*/configure', (route) => route.fulfill({ json: toteBuild }));
  await page.route('**/api/v1/me', (route) =>
    route.fulfill({ json: { plans: [], builds: [{
      buildId: 'b1', planId: 'tote-wall', version: 1, query: 'rows=4', revision: 0, updated: '2026-12-01T00:00:00Z',
      progress: { have: [], done: [], last: 0 },
    }] } }),
  );
  await page.route('**/api/v1/share-your-build', (route) =>
    route.fulfill(route.request().method() === 'GET' ? { json: { plans: mine } } : reply()),
  );
  if (siteKey) {
    await page.route('**/api/v1/support/config', (route) => route.fulfill({ json: { turnstileSiteKey: siteKey } }));
    await page.route('https://challenges.cloudflare.com/turnstile/**', (route) =>
      route.fulfill({
        contentType: 'text/javascript',
        body: "window.turnstile = { render(el, o) { el.textContent = 'Success'; this.pass = o.callback; o.callback('test-token'); return 'w'; }, reset() { this.pass('fresh-token'); }, remove() {} };",
      }),
    );
  }
  await page.goto(address);
  await expect(page.locator('h1')).toBeVisible();
}

/** Every form sent so far, with each photo opened to see what it really is. */
const sent = (page: Page): Promise<Sent[]> =>
  page.evaluate(async () =>
    Promise.all(
      (window as unknown as { forms: FormData[] }).forms.map(async (form) => ({
        fields: Object.fromEntries([...form].filter(([key]) => key !== 'photos')) as Record<string, string>,
        photos: await Promise.all(
          (form.getAll('photos') as Blob[]).map(async (blob) => {
            const image = await createImageBitmap(blob);
            const exif = new TextDecoder('latin1').decode(await blob.arrayBuffer()).includes('Exif');
            return { type: blob.type, width: image.width, height: image.height, exif };
          }),
        ),
      })),
    ),
  );

const planSelect = (page: Page) => page.getByLabel('Which plan did you build?');
const sendButton = (page: Page) => page.getByRole('button', { name: 'Send my build' });

async function fill(page: Page, plan = 'tote-wall') {
  await planSelect(page).selectOption(plan);
  await page.locator('#sb-photo-0').setInputFiles(png);
  await expect(page.getByRole('img', { name: 'Photo 1' })).toBeVisible();
  await page.locator('.stars label').nth(3).click();
  await page.getByLabel('Tell us about it').fill('Every part fit.');
  await page.getByLabel('Name to show').fill('Robert D.');
  await page.getByLabel("I took these photos and they're mine to share.").check();
  await page.getByLabel(/^Cut Once can show my photos/).check();
}

const shot = (page: Page, name: string) =>
  page.screenshot({ path: `test-results/shots/${test.info().project.name}-share-${name}.png`, fullPage: true });

const sideways = (page: Page) =>
  page.evaluate((width) => Math.max(0, document.documentElement.scrollWidth - width), page.viewportSize()!.width);

test('ST17_AC1 shows the opener and the note, with no star, no consent and no build link', async ({ page }) => {
  await open(page);
  await expect(page).toHaveTitle('Show us your build · Cut Once');
  const main = page.locator('main');
  for (const words of [
    'Built one?',
    "Show us your build and we'll give you a code for 50% off your next purchase!",
    'Add photos of your finished build.',
    'Tell us how it went, good or bad.',
    'Check your email for your code.',
    'Your code',
    '50% off',
    'your next purchase',
    'Works once',
    'Any plan',
    'One code for each plan, the free one included. If we show your review, we\'ll say you got a discount for sending it.',
    "Only the plans you've claimed or bought are listed.",
    'Up to 3. The whole build, in good light.',
    'Did every part fit? Was any step unclear?',
    'First name and last initial.',
  ]) {
    await expect(main).toContainText(words);
  }
  await expect(page.locator('h1')).toHaveText('Show us your build.');
  await expect(planSelect(page).locator('option')).toHaveText(['Choose a plan', 'Tote storage wall (free)', 'Cold frame (bought)']);
  await expect(page.locator('input[type="email"]')).toHaveCount(0);
  await expect(page.locator('input:checked')).toHaveCount(0);
  await expect(main).not.toContainText('/build');
  await shot(page, 'form');
});

test('ST17_AC1 with one plan it is already chosen', async ({ page }) => {
  await open(page, { mine: [tote] });
  await expect(planSelect(page)).toHaveValue('tote-wall');
  await expect(planSelect(page).locator('option')).toHaveText(['Tote storage wall (free)']);
});

const linked = `/share?plan=tote-wall&build=${encodeURIComponent('http://localhost/tote-wall/build?bays=5')}`;

test('ST17_AC2 the address brought is chosen and sent, and not shown', async ({ page }) => {
  await open(page, { address: linked });
  await expect(planSelect(page)).toHaveValue('tote-wall');
  await expect(page.locator('main')).not.toContainText('bays=5');
  await fill(page);
  await sendButton(page).click();
  await expect(page.locator('h1')).toHaveText('Thanks for showing us.');
  expect((await sent(page))[0].fields).toMatchObject({
    planId: 'tote-wall', buildLink: 'http://localhost/tote-wall/build?bays=5', rating: '4', story: 'Every part fit.',
    displayName: 'Robert D.', mine: 'true', mayShow: 'true', place: '', handle: '',
  });
});

test('ST17_AC2 another plan picked sends no such address; its saved build goes instead', async ({ page }) => {
  await open(page, { address: linked });
  await fill(page, 'cold-frame');
  await sendButton(page).click();
  await expect(page.locator('h1')).toHaveText('Thanks for showing us.');
  expect((await sent(page))[0].fields['buildLink']).toBeUndefined(); // no saved cold frame build

  await open(page);
  await fill(page);
  await sendButton(page).click();
  await expect(page.locator('h1')).toHaveText('Thanks for showing us.');
  expect((await sent(page))[0].fields['buildLink']).toBe('http://localhost/tote-wall/build?rows=4');
});

test('ST17_AC2 a saved build older than the newest version is sent with its version', async ({ page }) => {
  await open(page, { mine: [tote], newest: 2 });
  await fill(page);
  await sendButton(page).click();
  await expect(page.locator('h1')).toHaveText('Thanks for showing us.');
  expect((await sent(page))[0].fields['buildLink']).toBe('http://localhost/tote-wall/build?rows=4&version=1');
});

test('ST17_AC2 a plan this device does not have is ignored', async ({ page }) => {
  await open(page, { address: '/share?plan=power-wall&build=/power-wall/build' });
  await expect(planSelect(page)).toHaveValue('');
});

test('ST17_AC3 a 4000 × 3000 photo with a location goes as a 2048 px JPEG without it', async ({ page }) => {
  await open(page, { mine: [tote] });
  const jpeg = Buffer.from(
    await page.evaluate(() => {
      const canvas = Object.assign(document.createElement('canvas'), { width: 4000, height: 3000 });
      const draw = canvas.getContext('2d')!;
      draw.fillStyle = '#b9965c';
      draw.fillRect(0, 0, 4000, 3000);
      return canvas.toDataURL('image/jpeg').split(',')[1];
    }),
    'base64',
  );
  // An EXIF block as a phone writes it, right after the JPEG's first two bytes: an empty TIFF and a place.
  const exif = Buffer.concat([Buffer.from('Exif\0\0II*\0\x08\0\0\0\0\0\0\0\0\0', 'latin1'), Buffer.from('GPS 39.09,-94.57')]);
  const size = Buffer.alloc(2);
  size.writeUInt16BE(exif.length + 2);
  const located = Buffer.concat([jpeg.subarray(0, 2), Buffer.from([0xff, 0xe1]), size, exif, jpeg.subarray(2)]);
  await fill(page);
  await page.getByRole('button', { name: 'Remove photo 1' }).click();
  await page.locator('#sb-photo-0').setInputFiles({ name: 'IMG_1.jpg', mimeType: 'image/jpeg', buffer: located });
  await expect(page.getByRole('img', { name: 'Photo 1' })).toBeVisible();
  await sendButton(page).click();
  await expect(page.locator('h1')).toHaveText('Thanks for showing us.');
  expect((await sent(page))[0].photos).toEqual([{ type: 'image/jpeg', width: 2048, height: 1536, exif: false }]);
});

test('ST17_AC3 up to 3 photos, dropped or chosen; one the browser cannot open says so and the others stay', async ({ page }) => {
  await open(page);
  await page.locator('#sb-photo-0').setInputFiles(png);
  await page.locator('#sb-photo-1').setInputFiles({ name: 'x.jpg', mimeType: 'image/jpeg', buffer: Buffer.from('not a photo') });
  await expect(page.getByText("This photo can't be read here. Save it as a JPG and try again.")).toBeVisible();
  await expect(page.locator('.slot img')).toHaveCount(1);
  const dropped = await page.evaluateHandle((bytes) => {
    const data = new DataTransfer();
    for (const name of ['a.png', 'b.png', 'c.png']) data.items.add(new File([new Uint8Array(bytes)], name, { type: 'image/png' }));
    return data;
  }, [...png.buffer]);
  await page.locator('.slots').dispatchEvent('drop', { dataTransfer: dropped });
  await expect(page.locator('.slot img')).toHaveCount(3);
  await expect(page.getByText('Add a photo')).toHaveCount(0);
  await page.getByRole('button', { name: 'Remove photo 2' }).click();
  await expect(page.locator('.slot img')).toHaveCount(2);
});

test('ST17_AC4 a missing required field sends nothing, says what it needs and takes focus', async ({ page }) => {
  await open(page);
  await sendButton(page).click();
  await expect(planSelect(page)).toBeFocused();
  await expect(planSelect(page)).toHaveAccessibleDescription(/Choose which plan you built\./);
  await expect(planSelect(page)).toHaveAttribute('aria-invalid', 'true');
  for (const words of [
    'Add 1 to 3 photos.',
    'Choose a rating from 1 to 5 stars.',
    'Tell us about your build.',
    'Enter a name to show.',
    "Tick that you took these photos and they're yours to share.",
    'Tick that Cut Once can show your photos, name and review.',
  ]) {
    await expect(page.getByText(words)).toBeVisible();
  }
  await shot(page, 'missing');
  await planSelect(page).selectOption('tote-wall');
  await sendButton(page).click();
  await expect(page.locator('#sb-photo-0')).toBeFocused();
  await page.locator('#sb-photo-0').setInputFiles(png);
  await expect(page.getByRole('img', { name: 'Photo 1' })).toBeVisible();
  await sendButton(page).click();
  await expect(page.locator('#sb-star-1')).toBeFocused();
  expect(await sent(page)).toEqual([]);
});

test('ST17_AC5 a 202 shows the thank-you, reads it out, and offers no plan already bought', async ({ page }) => {
  await open(page);
  await fill(page);
  await sendButton(page).click();
  await expect(page.locator('h1')).toHaveText('Thanks for showing us.');
  await expect(page.locator('h1')).toBeFocused();
  await expect(page.locator('main > [role="status"]')).toHaveText(`Thanks for showing us. ${onTheWay}`);
  await expect(page.locator('.lead')).toHaveText(onTheWay);
  await expect(page.locator('app-code-ticket')).toContainText('On its way');
  await expect(page.locator('form')).toHaveCount(0);
  await expect(page.getByRole('heading', { name: 'Your next build' })).toBeVisible();
  await expect(page.locator('app-plan-card')).toHaveCount(1);
  await expect(page.locator('app-plan-card')).toContainText('File cabinet workbench');
  await expect(page.getByRole('link', { name: 'See the plans' })).toHaveAttribute('href', '/plans');
  await shot(page, 'thanks');
});

test.describe('when the send fails', () => {
  test.use({ expectedError: 'status of 503' });

  test('ST17_AC6 the server words show, every field and photo stays, and a second try sends', async ({ page }) => {
    const words = "That didn't send. Your message is still here. Try again in a minute.";
    let posts = 0;
    await open(page, {
      siteKey: '1x00000000000000000000AA',
      reply: () => (posts++ ? { status: 202, json: { message: onTheWay } } : { status: 503, json: { detail: words } }),
    });
    await expect(page.getByRole('group', { name: 'Spam check' })).toHaveText('Success');
    await fill(page);
    await sendButton(page).click();
    await expect(page.getByRole('alert')).toHaveText(words);
    await expect(page.getByLabel('Tell us about it')).toHaveValue('Every part fit.');
    await expect(page.getByLabel('Name to show')).toHaveValue('Robert D.');
    await expect(planSelect(page)).toHaveValue('tote-wall');
    await expect(page.getByRole('img', { name: 'Photo 1' })).toBeVisible();
    await expect(page.locator('input:checked')).toHaveCount(3);
    await shot(page, 'failed-send');
    await sendButton(page).click();
    await expect(page.locator('h1')).toHaveText('Thanks for showing us.');
    expect((await sent(page)).map((s) => s.fields['turnstileToken'])).toEqual(['test-token', 'fresh-token']);
  });
});

async function noPlans(page: Page) {
  await expect(page.locator('.lead')).toHaveText(
    "We can't find any plans on this device. Enter the email you bought or saved with, and we'll send your plans back. Then come back here.",
  );
  await expect(page.getByRole('button', { name: 'Send my build' })).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'See the plans' })).toHaveAttribute('href', '/plans');
  const posts: unknown[] = [];
  await page.route('**/api/v1/plans-back', (route) => {
    posts.push(route.request().postDataJSON());
    return route.fulfill({ status: 202, body: '' });
  });
  await page.getByLabel('Your email').fill('builder@example.com');
  await page.getByRole('button', { name: 'Get my plans back' }).click();
  await expect(page.getByRole('status').filter({ hasText: linkOnTheWay })).toBeVisible();
  expect(posts).toEqual([{ email: 'builder@example.com' }]);
}

test('ST17_AC7 a device with no plans is shown how to get them back', async ({ page }) => {
  await open(page, { mine: [] });
  await shot(page, 'no-plans');
  await noPlans(page);
});

test.describe('when the server no longer has the plan', () => {
  test.use({ expectedError: 'status of 403' });

  test('ST17_AC7 a 403 on sending shows the same', async ({ page }) => {
    await open(page, { reply: () => ({ status: 403, json: { detail: "We can't find that plan on this device." } }) });
    await fill(page);
    await sendButton(page).click();
    await noPlans(page);
  });
});

test('ST17_AC8 the hidden email follows the chosen plan', async ({ page }) => {
  await open(page);
  const note = page.locator('.send .hint').first();
  await expect(note).toHaveText("We'll email your code to the email for the plan you pick. Your email is never shown on the site.");
  await planSelect(page).selectOption('tote-wall');
  await expect(note).toHaveText("We'll email your code to r•••@gmail.com. Your email is never shown on the site.");
  await planSelect(page).selectOption('cold-frame');
  await expect(note).toHaveText("We'll email your code to b•••@example.com. Your email is never shown on the site.");
});

test('ST17_AC9 a plan already sent cannot be picked', async ({ page }) => {
  await open(page, { mine: [tote, { ...frame, sent: true }] });
  const option = planSelect(page).locator('option', { hasText: 'Cold frame' });
  await expect(option).toHaveText('Cold frame (already sent)');
  await expect(option).toBeDisabled();
  await expect(planSelect(page)).toHaveValue('tote-wall');
});

test('ST17_AC9 with everything sent the page says so', async ({ page }) => {
  await open(page, { mine: [{ ...tote, sent: true }, { ...frame, sent: true }] });
  await expect(page.locator('h1')).toHaveText('All shown.');
  await expect(page.locator('.lead')).toHaveText("You've shown us every plan you have. Thank you! Your codes are in your email.");
  await expect(page.locator('form')).toHaveCount(0);
  await expect(page.locator('app-plan-card')).toContainText('File cabinet workbench');
  await shot(page, 'all-sent');
});

test.describe('when the list fails to load', () => {
  test.use({ expectedError: 'status of 500' });

  test('ST17_AC10 the page says it did not load, never that there are no plans', async ({ page }) => {
    await page.route('**/api/v1/plans', (route) => route.fulfill({ json: listed }));
    await page.route('**/api/v1/share-your-build', (route) => route.fulfill({ status: 500, json: {} }));
    await page.goto('/share');
    await expect(page.locator('.lead')).toHaveText("This didn't load. Reload the page to try again.");
    await expect(page.locator('main')).not.toContainText("We can't find any plans");
    await expect(page.locator('form')).toHaveCount(0);
  });
});

test('ST17_AC11 a site that lists only the tote wall has the not-found page', async ({ page }) => {
  await page.goto('/share');
  await expect(page.locator('h1')).toHaveText('Measured twice. Still not here.');
  await expect(page).toHaveTitle('Page not found · C1X');
});

test('ST17_AC12 a build is sent by keyboard alone, nothing scrolls sideways and controls are 44 px', async ({ page }) => {
  await open(page);
  expect(await sideways(page)).toBe(0);

  await planSelect(page).focus();
  await page.keyboard.press('t'); // type-ahead picks "Tote storage wall"
  await page.keyboard.press('Tab');
  await expect(page.locator('#sb-photo-0')).toBeFocused();
  const chooser = page.waitForEvent('filechooser');
  await page.keyboard.press('Enter');
  await (await chooser).setFiles(png);
  await expect(page.locator('#sb-photo-1')).toBeFocused();

  await page.locator('#sb-star-1').focus();
  await page.keyboard.press('Space');
  await page.keyboard.press('ArrowRight');
  await expect(page.locator('#sb-star-2')).toBeChecked();
  await page.keyboard.press('Tab');
  await page.keyboard.type('Every part fit.');
  await page.keyboard.press('Tab');
  await page.keyboard.type('Robert D.');
  await page.keyboard.press('Tab'); // where
  await page.keyboard.press('Tab'); // handle
  await page.keyboard.press('Tab');
  await page.keyboard.press('Space');
  await page.keyboard.press('Tab');
  await page.keyboard.press('Space');

  const controls = ['#sb-plan', '.slot.empty', '.slot .remove', '.stars label', '#sb-story', '#sb-name', '#sb-place', '#sb-handle',
    '.consent label', '.send .btn'];
  for (const selector of controls) {
    for (const control of await page.locator(selector).all()) {
      const box = (await control.boundingBox())!;
      expect(Math.min(box.width, box.height), selector).toBeGreaterThanOrEqual(43.5);
    }
  }
  expect(await sideways(page)).toBe(0);
  await shot(page, 'filled');

  await page.keyboard.press('Tab');
  await expect(sendButton(page)).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.locator('h1')).toHaveText('Thanks for showing us.');
  expect(await sideways(page)).toBe(0);
});

test('ST17_AC12 holds at 360 px wide', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await open(page);
  expect(await sideways(page)).toBe(0);
});

test('ST17_Req12 Privacy says what happens to the photos', async ({ page }) => {
  await page.goto('/legal');
  await expect(page.locator('#privacy')).toContainText(
    "When you send us a build, your photos, your answers and a link to your build’s plan and size come to our email, and we email you a code. We keep which plan you showed us and your code. We show your photos, name and review only if we approve them, never your email. Ask on the Support page to have them taken down or deleted.",
  );
});
