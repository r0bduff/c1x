// The list of affected browser tests (e2e/affected.mjs) can't go stale: every web file and every browser test is on it.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { readdirSync } from 'node:fs';
import { test } from 'node:test';
import { AREAS, ON_DEMAND, pick } from '../e2e/affected.mjs';

const root = new URL('../..', import.meta.url);

test('every file under web/ has an entry, so a new page or folder is never forgotten', () => {
  const files = execFileSync('git', ['ls-files', 'web'], { cwd: root, encoding: 'utf8' }).trim().split('\n');
  assert.deepEqual(pick(files).unknown, []);
});

test('every browser test is run by some change, or is on demand', () => {
  const listed = new Set([...AREAS.flatMap(([, specs]) => specs.split(/\s+/)), ...ON_DEMAND]);
  const specs = readdirSync(new URL('web/e2e/', root)).filter((f) => f.endsWith('.spec.ts')).map((f) => f.slice(0, -8));
  assert.deepEqual(specs.filter((s) => !listed.has(s)), []);
});

test('the examples Robert approved', () => {
  const specs = (...files) => pick(files).specs;
  assert.deepEqual(specs('src/Plans.Api/Program.cs', 'web/src/app/api/openapi.json', 'web/src/app/api/schema.ts'), []);
  assert.deepEqual(specs('web/src/app/pages/legal/legal.html'), ['legal']);
  assert.ok(!specs('web/src/app/pages/steps/steps.html').includes('about'));
  assert.ok(specs('web/src/app/viewer/orbit.ts').includes('orbit'));
  assert.ok(specs('web/src/app/layout/site-footer/site-footer.html').includes('smoke'));
  assert.deepEqual(specs('web/e2e/about.spec.ts'), ['about']);
  assert.ok(pick(['web/package-lock.json']).everything);
  assert.deepEqual(pick(['web/src/app/new-thing/x.ts']).unknown, ['src/app/new-thing/x.ts']);
});
