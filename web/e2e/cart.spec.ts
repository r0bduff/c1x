// EP-Paid-Plans PA-D34: the cart, from Add to cart to My plans, at phone and desktop size.
// Screenshots: test-results/shots/<size>-cart-*.png.
import type { Page } from '@playwright/test';
import detail from '../src/testing/fixtures/tote-wall-plan.json';
import plans from '../src/testing/fixtures/plans.json';
import defaults from '../src/testing/fixtures/tote-wall-default.json';
import wider from '../src/testing/fixtures/tote-wall-5x5.json';
import { expect, test } from './fixtures';

const paid = (id: string, name: string, priceCents: number, priceNowCents: number) =>
  ({ ...plans[0], id, name, access: 'paid', build: 'firstBuild', priceCents, priceNowCents });
const bench = paid('bench', 'File cabinet workbench', 1500, 1500);
const shelf = paid('shelf', 'Power tool shelf', 1000, 500);
const stripe = 'https://checkout.stripe.com/c/pay/cs_test_fixture';
const key = 'fixture-device-key';

async function serve(page: Page) {
  await page.route('**/api/v1/plans', (r) => r.fulfill({ json: [...plans, bench, shelf] }));
  for (const plan of [bench, shelf]) {
    await page.route(`**/api/v1/plans/${plan.id}`, (r) => r.fulfill({ json: { ...detail, ...plan, owned: false } }));
    await page.route(`**/api/v1/plans/${plan.id}/configure`, (r) => {
      const answer = r.request().postDataJSON().inputs?.bays === '5' ? wider : defaults;
      return r.fulfill({ json: { ...answer, locked: true, plan: { ...answer.plan, id: plan.id, name: plan.name } } });
    });
  }
  await page.route(stripe, (r) => r.fulfill({ body: 'Hosted checkout fixture' }));
}
const fill = (page: Page, ids: string[]) => page.addInitScript((ids) => {
  if (!sessionStorage.getItem('filled')) localStorage.setItem('c1x-cart', JSON.stringify({ ids, sizes: {} }));
  sessionStorage.setItem('filled', '1');
}, ids);
const button = (page: Page) => page.getByRole('button', { name: /^Cart, / });
const cart = (page: Page) => page.getByRole('region', { name: 'Cart' });

test('PAD34 two plans go in the cart, check out together, and open from My plans at their sizes', async ({ page, isMobile }, info) => {
  test.slow();
  await serve(page);
  await page.goto('/shelf');
  await expect(page.getByRole('button', { name: 'Add to cart' })).toBeVisible();
  await expect(button(page)).toHaveCount(0);
  await page.getByRole('button', { name: 'Add to cart' }).click();
  await expect(cart(page)).toBeVisible();
  await expect(cart(page).getByRole('listitem')).toContainText(['Power tool shelf']);
  expect(await cart(page).evaluate((el) => el.getBoundingClientRect().width)).toBe(isMobile ? 375 : 420);

  await page.goto('/bench?bays=5');
  await page.getByRole('button', { name: 'Add to cart' }).click();
  await expect(cart(page).getByRole('listitem')).toHaveCount(2);
  await expect(cart(page).locator('.total .price')).toHaveText('$20.00');
  await expect(cart(page).locator('.sale')).toHaveText('New project 50% off');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-cart-open.png` });
  await page.keyboard.press('Escape');
  await expect(cart(page)).toBeHidden();
  await page.getByRole('button', { name: 'In your cart' }).click();

  await page.route('**/api/v1/checkout', (r) => {
    expect(r.request().postDataJSON()).toEqual({ planIds: ['shelf', 'bench'] });
    return r.fulfill({ json: { url: stripe } });
  });
  await cart(page).getByRole('button', { name: 'Check out' }).click();
  await expect(page).toHaveURL(stripe);

  let claims = 0;
  await page.route('**/api/v1/purchases/claim', (r) => {
    expect(r.request().postDataJSON()).toEqual({ sessionId: 'cs_test_return' });
    return ++claims === 1 ? r.fulfill({ status: 202 })
      : r.fulfill({ json: { planIds: ['shelf', 'bench'], orderNumber: 'C1X-12345', deviceKey: key } });
  });
  await page.route('**/api/v1/me', (r) => r.fulfill({ json: { builds: [], plans: r.request().headers()['x-device-key'] === key
    ? [{ planId: 'bench', orderNumber: 'C1X-12345' }, { planId: 'shelf', orderNumber: 'C1X-12345' }] : [] } }));
  await page.goto('/plans?session_id=cs_test_return');
  await expect(page.locator('.payment')).toHaveText('Confirming your payment…');
  await expect(page.locator('.payment')).toHaveText("They're yours. We've emailed your links too. Order C1X-12345");
  await expect(page).toHaveURL(/\/plans$/);
  await expect(button(page)).toHaveCount(0);
  const mine = page.getByRole('region', { name: 'My plans' }).getByRole('link', { name: /Start building/ });
  await expect(mine).toHaveCount(2);
  await expect(mine.first()).toHaveAttribute('href', '/bench/build?bays=5');
  await page.screenshot({ path: `test-results/shots/${info.project.name}-cart-paid.png` });
  await page.reload();
  await expect(mine).toHaveCount(2);
  await expect(button(page)).toHaveCount(0);
});

test('PAD34 the header holds the cart button on every page and nothing is wider than the page', async ({ page, isMobile }, info) => {
  await serve(page);
  await fill(page, ['bench', 'shelf', 'tote-wall', 'gone']); // a free plan and one that left the list drop out
  if (isMobile) await page.setViewportSize({ width: 360, height: 812 });
  for (const path of ['/', '/plans', '/support']) {
    await page.goto(path);
    await expect(button(page)).toHaveAccessibleName('Cart, 2 plans');
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), path).toBe(true);
    const box = (await button(page).boundingBox())!;
    expect(box.x + box.width).toBeLessThanOrEqual(page.viewportSize()!.width - 12);
    await page.locator('app-site-header header').screenshot({ path: `test-results/shots/${info.project.name}-cart-header${path.replace('/', '-')}.png` });
  }
});

test('PAD34 taking the last plan out closes the cart, and the button goes', async ({ page, isMobile }) => {
  await serve(page);
  await fill(page, ['bench', 'shelf']);
  await page.goto('/support');
  await button(page).click();
  await cart(page).getByRole('button', { name: 'Remove Power tool shelf' }).click();
  await expect(cart(page).getByRole('listitem')).toHaveCount(1);
  if (isMobile) await cart(page).getByRole('button', { name: 'Close cart' }).click();
  else await button(page).click();
  await expect(cart(page)).toBeHidden();
  await button(page).click();
  await cart(page).getByRole('button', { name: 'Remove File cabinet workbench' }).click();
  await expect(cart(page)).toHaveCount(0);
  await expect(button(page)).toHaveCount(0);
});

test.describe('the server says no', () => {
  test.use({ expectedError: 'status of' });

  test('PAD34 a refused plan leaves the cart with a note, and a failed checkout says so', async ({ page }) => {
    await serve(page);
    await fill(page, ['bench', 'shelf']);
    let status = 409;
    await page.route('**/api/v1/checkout', (r) => r.fulfill({ status, json: status === 409 ? { planIds: ['shelf'] } : {} }));
    await page.goto('/support');
    await button(page).click();
    await cart(page).getByRole('button', { name: 'Check out' }).click();
    await expect(cart(page).getByRole('status')).toHaveText('Power tool shelf left your cart: already yours or no longer for sale.');
    await expect(cart(page).getByRole('listitem')).toHaveCount(1);
    status = 502;
    await cart(page).getByRole('button', { name: 'Check out' }).click();
    await expect(cart(page).getByRole('status')).toHaveText("Checkout didn't open. Try again.");
  });
});

test('PAD34 a payment that stays unconfirmed stops asking after 30 seconds', async ({ page }) => {
  await page.clock.install();
  await serve(page);
  await page.route('**/api/v1/purchases/claim', (r) => r.fulfill({ status: 202 }));
  await page.goto('/plans?session_id=cs_test_return');
  await expect(page.locator('.payment')).toHaveText('Confirming your payment…');
  await page.clock.fastForward(30_000);
  await expect(page.locator('.payment')).toHaveText('Your payment is still confirming. Your link is on its way by email.');
  await expect(page).toHaveURL(/\/plans$/);
});
