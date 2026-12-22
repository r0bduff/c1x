// Browser tests of the built app (EP-Model-Viewer/ST-05). How to run and add one: e2e/README.md.
import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  // Playwright's default is half the cores: 12 browsers on a 24-core PC, pinning the CPU and making the
  // timing tests flaky. 2 per run because the loop's agents test at once. CI keeps the default (1 on a 2-core runner); `--workers=N` still overrides.
  workers: process.env['CI'] ? undefined : 2,
  forbidOnly: !!process.env['CI'],
  reporter: process.env['CI'] ? [['list'], ['html', { open: 'never' }]] : 'list',
  // GitHub's machines draw the 3D viewer on the CPU, so a page can take over 5 s to finish there.
  expect: { timeout: process.env['CI'] ? 15_000 : 5_000 },
  use: {
    // Nothing listens here: e2e/fixtures.ts answers every request from the build and the fixtures.
    baseURL: 'http://localhost',
    screenshot: 'only-on-failure',
    trace: 'retain-on-failure',
    // No host name resolves, so anything the fixtures miss can't reach the network (AC4).
    launchOptions: {
      args: [
        '--host-resolver-rules=MAP * ~NOTFOUND',
        // On GitHub, draw the 3D viewer without edge smoothing: a quarter less CPU time, and no test looks at it.
        ...(process.env['CI'] ? ['--webgl-antialiasing-mode=none'] : []),
        // Local Windows runs draw the 3D viewer on the graphics card, not the CPU.
        ...(process.platform === 'win32' && !process.env['CI']
          ? ['--use-angle=d3d11', '--enable-gpu']
          : []),
      ],
    },
  },
  projects: [
    // Pixel 7 brings touch, the mobile viewport behaviour and a mobile user agent.
    // On GitHub it draws at 1x, not the phone's 2.6x: half the CPU time, and the page's layout is the same.
    {
      name: 'phone',
      use: {
        ...devices['Pixel 7'],
        viewport: { width: 375, height: 812 },
        ...(process.env['CI'] ? { deviceScaleFactor: 1 } : {}),
      },
    },
    {
      name: 'desktop',
      use: { ...devices['Desktop Chrome'], viewport: { width: 1280, height: 800 } },
    },
  ],
});
