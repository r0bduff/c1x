// Every test imports `test` from here. It serves the built app and the recorded API responses
// itself (no web server, no back end, no network) and fails the test on any console error.
import { test as base, expect } from '@playwright/test';
import { existsSync, readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';

const app = join(__dirname, '../dist/web/browser');
const recorded = join(__dirname, '../src/testing/fixtures');

/** "METHOD /path" → file in src/testing/fixtures/. A call that isn't listed fails the test. */
const api: Record<string, string> = {
  'GET /api/v1/health': 'health.json',
  'GET /api/v1/plans': 'plans.json',
  'GET /api/v1/plans/tote-wall': 'tote-wall-plan.json',
};

/** The tote wall's showcase builds (ST-08), by name; the default build is what a configure call with no inputs returns. */
const showcaseFiles: Record<string, string> = {
  Default: 'tote-wall-default.json',
  'Three by four': 'tote-wall-3x4.json',
  'Five wide': 'tote-wall-5x5.json',
  'On the wall': 'tote-wall-on-the-wall.json',
};
const showcase: { name: string; inputs: unknown }[] = JSON.parse(
  readFileSync(join(recorded, 'tote-wall-plan.json'), 'utf8'),
).showcase;

/** The recorded answer to a tote wall configure call: no inputs is the default build, else the preset with those inputs. */
function configureFile(body: { inputs?: Record<string, string> } | null): string | undefined {
  if (!body || !body.inputs || Object.keys(body.inputs).length === 0) return showcaseFiles['Default'];
  const preset = showcase.find((p) => JSON.stringify(p.inputs) === JSON.stringify(body.inputs));
  return preset && showcaseFiles[preset.name];
}

export const test = base.extend<{ noErrors: void }>({
  noErrors: [
    async ({ context, page, baseURL }, use) => {
      const errors: string[] = [];
      page.on('console', (m) => m.type() === 'error' && errors.push(m.text()));
      page.on('pageerror', (e) => errors.push(e.message));

      await context.route('**/*', (route) => {
        const url = new URL(route.request().url());
        // shortcut: web fonts come back empty so pages use fallback fonts (wider, so the width checks
        // are stricter); ship the fonts with the app if a test ever needs the real ones. The Umami stats
        // scripts (EP-Site-Shell/ST-01) come back empty too, so tests never count as visits.
        if (/^(fonts\.(googleapis|gstatic)\.com|stats\.cutonce\.build)$/.test(url.hostname)) {
          return route.fulfill({ body: '', headers: { 'access-control-allow-origin': '*' } });
        }
        if (url.origin !== new URL(baseURL!).origin) {
          errors.push(`Request to another site: ${url.href}`);
          return route.abort();
        }
        if (url.pathname.startsWith('/api/')) {
          const call = `${route.request().method()} ${url.pathname}`;
          if (api[call]) return route.fulfill({ path: join(recorded, api[call]) });
          if (call === 'POST /api/v1/plans/tote-wall/configure') {
            const file = configureFile(route.request().postDataJSON());
            if (file) return route.fulfill({ path: join(recorded, file) });
          }
          errors.push(`No recorded response for ${call} (add it in e2e/fixtures.ts)`);
          return route.abort();
        }
        const file = join(app, url.pathname);
        // Anything that isn't a file is an app route, so it gets index.html, as the API does live.
        const isFile = existsSync(file) && statSync(file).isFile();
        // Playwright doesn't know .ico; the live server (ASP.NET static files) sends image/x-icon.
        const contentType = isFile && file.endsWith('.ico') ? 'image/x-icon' : undefined;
        return route.fulfill({ path: isFile ? file : join(app, 'index.html'), contentType });
      });

      await use();
      expect(errors, 'console errors').toEqual([]);
    },
    { auto: true },
  ],
});

export { expect };
