// Every test imports `test` from here. It serves the built app and the recorded API responses
// itself (no web server, no back end, no network) and fails the test on any console error.
import { test as base, expect } from '@playwright/test';
import { existsSync, statSync } from 'node:fs';
import { join } from 'node:path';

const app = join(__dirname, '../dist/web/browser');
const recorded = join(__dirname, '../src/testing/fixtures');

/** "METHOD /path" → file in src/testing/fixtures/. A call that isn't listed fails the test. */
const api: Record<string, string> = {
  'GET /api/v1/health': 'health.json',
  'GET /api/v1/plans': 'plans.json',
  'POST /api/v1/plans/tote-wall/configure': 'tote-wall-default.json',
};

export const test = base.extend<{ noErrors: void }>({
  noErrors: [
    async ({ context, page, baseURL }, use) => {
      const errors: string[] = [];
      page.on('console', (m) => m.type() === 'error' && errors.push(m.text()));
      page.on('pageerror', (e) => errors.push(e.message));

      await context.route('**/*', (route) => {
        const url = new URL(route.request().url());
        // shortcut: web fonts come back empty so pages use fallback fonts (wider, so the width checks
        // are stricter); ship the fonts with the app if a test ever needs the real ones.
        if (/^fonts\.(googleapis|gstatic)\.com$/.test(url.hostname)) {
          return route.fulfill({ body: '', headers: { 'access-control-allow-origin': '*' } });
        }
        if (url.origin !== new URL(baseURL!).origin) {
          errors.push(`Request to another site: ${url.href}`);
          return route.abort();
        }
        if (url.pathname.startsWith('/api/')) {
          const call = `${route.request().method()} ${url.pathname}`;
          if (api[call]) return route.fulfill({ path: join(recorded, api[call]) });
          errors.push(`No recorded response for ${call} (add it in e2e/fixtures.ts)`);
          return route.abort();
        }
        const file = join(app, url.pathname);
        // Anything that isn't a file is an app route, so it gets index.html, as the API does live.
        const isFile = existsSync(file) && statSync(file).isFile();
        return route.fulfill({ path: isFile ? file : join(app, 'index.html') });
      });

      await use();
      expect(errors, 'console errors').toEqual([]);
    },
    { auto: true },
  ],
});

export { expect };
