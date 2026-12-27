// A plan whose steps describe their own pictures (PE-D40): the plans list, the plan and its answers as the server sends them.
import type { Page } from '@playwright/test';
import plan from '../src/testing/fixtures/drawn-plan.json';
import build from '../src/testing/fixtures/drawn-default.json';
import wall from '../src/testing/fixtures/drawn-on-the-wall.json';
import plans from '../src/testing/fixtures/plans.json';

export { build, wall };

export async function serveDrawn(page: Page, answer: typeof build | typeof wall = build) {
  const { id, version } = plan;
  await page.route('**/api/v1/plans', (r) => r.fulfill({ json: plans.map((p) => (p.id === id ? { ...p, version, picturesFrom: version } : p)) }));
  await page.route(`**/api/v1/plans/${id}`, (r) => r.fulfill({ json: plan }));
  await page.route(`**/api/v1/plans/${id}/configure`, (r) => r.fulfill({ json: answer }));
  await page.route('**/api/v1/me', (r) => r.fulfill({ json: { plans: [], builds: [{
    buildId: 'fixture-tote-build', planId: id, version, query: answer.inputs.mounting === 'wall' ? 'mounting=wall' : '', revision: 0,
    updated: '2020-01-01T00:00:00Z', progress: { have: [], done: [], last: 0 },
  }] } }));
}
