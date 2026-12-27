// EP-Model-Viewer/ST-02 AC5: the viewer knows no plan. Nothing in its code (not its tests, which
// read the fixtures) may name a plan, a part id pattern, a stock id or a tote. Run: npm run api:test
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join, relative } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const web = fileURLToPath(new URL('../', import.meta.url));
const viewer = join(web, 'src', 'app', 'viewer');

/** What one plan calls things: the word tote (also in its plan id), its part id patterns, its stock ids. */
const planWords = [
  /tote/i,
  /\b(upright|stringer|rail|brace)s?-/i, // part ids look like "upright-0-back"
  /\b[1-9]\d?x\d{1,2}\b|greenmade/i, // stock ids: "2x4", "2x4-treated", "greenmade-27"
];

/** The lines of `source` that name a plan, so a failure says where. */
export function planLines(source) {
  return source
    .split('\n')
    .map((text, i) => ({ line: i + 1, text }))
    .filter(({ text }) => planWords.some((word) => word.test(text)));
}

// The flat drawing (EP-Drawings/ST-01.AC11) is held to the same rule as the 3D viewer.
for (const [dir, ac] of [[viewer, 'ST02_AC5'], [join(web, 'src', 'app', 'drawing'), 'DR_ST01_AC11']]) {
  test(`${ac} no plan, part id, stock id or tote in ${relative(web, dir)}`, () => {
    const files = readdirSync(dir).filter((f) => f.endsWith('.ts') && !f.endsWith('.spec.ts'));
    assert.ok(files.length >= 2, 'found the folder');
    const found = files.flatMap((f) =>
      planLines(readFileSync(join(dir, f), 'utf8')).map(
        ({ line, text }) => `${relative(web, join(dir, f))}:${line}: ${text.trim()}`,
      ),
    );
    assert.deepEqual(found, []);
  });
}

test("ST01_AC3 the plan page names no plan, none of its summary's fields and none of the plan words", () => {
  const read = (path) => readFileSync(join(web, 'src', path), 'utf8');
  const { summary } = JSON.parse(read('testing/fixtures/tote-wall-default.json'));
  const plans = JSON.parse(read('testing/fixtures/plans.json'));
  const code = ['ts', 'html', 'css'].map((ext) => read(`app/pages/plan/plan.${ext}`)).join('\n');
  assert.ok(summary.length > 0 && plans.length > 0);
  assert.deepEqual(
    summary.map((v) => v.key).filter((key) => code.includes(key)),
    [],
  );
  assert.deepEqual(
    plans.flatMap((p) => [p.id, p.name]).filter((word) => code.toLowerCase().includes(word.toLowerCase())),
    [],
  );
  assert.deepEqual(planLines(code), []);
});

// The Plans menu (ST-04) is part of the header, so the one check covers both stories.
for (const ac of ['ST03_AC6', 'ST04_AC8']) test(`${ac} the site header, its Plans menu and the shared plan list name no plan, and no plan's name or id`, () => {
  const read = (path) => readFileSync(join(web, 'src', path), 'utf8');
  const plans = JSON.parse(read('testing/fixtures/plans.json'));
  const code = [
    ...['ts', 'html', 'css'].map((ext) => read(`app/layout/site-header/site-header.${ext}`)),
    read('app/core/plans.service.ts'),
  ].join('\n');
  assert.ok(plans.length > 0);
  assert.deepEqual(
    plans.flatMap((p) => [p.id, p.name]).filter((word) => code.toLowerCase().includes(word.toLowerCase())),
    [],
  );
  assert.deepEqual(planLines(code), []);
});

test("ST05_AC7 the site footer names no plan, and no plan's name or id", () => {
  const read = (path) => readFileSync(join(web, 'src', path), 'utf8');
  const plans = JSON.parse(read('testing/fixtures/plans.json'));
  const code = ['ts', 'html', 'css'].map((ext) => read(`app/layout/site-footer/site-footer.${ext}`)).join('\n');
  assert.ok(plans.length > 0);
  assert.deepEqual(
    plans.flatMap((p) => [p.id, p.name]).filter((word) => code.toLowerCase().includes(word.toLowerCase())),
    [],
  );
  assert.deepEqual(planLines(code), []);
});

test("PP_ST02_AC2 the plan settings name none of the tote wall's input keys, labels, help, options or groups", () => {
  const read = (path) => readFileSync(join(web, 'src', path), 'utf8');
  const plan = JSON.parse(read('testing/fixtures/tote-wall-plan.json'));
  // The whole settings folder (CR-11.AC8: catalog-facts.ts is gone, and nothing replaced it with plan knowledge). The
  // panel's own heading says "Size", which is also a tote wall group, so it is taken out before the words are matched.
  const dir = join(web, 'src', 'app', 'settings');
  const files = readdirSync(dir).filter((f) => /\.(ts|html|css)$/.test(f) && !f.endsWith('.spec.ts'));
  assert.ok(files.includes('plan-settings.ts') && !files.includes('catalog-facts.ts'), 'found the folder');
  const code = files.map((f) => readFileSync(join(dir, f), 'utf8')).join('\n').replace("'Size your '", '');
  const escape = (w) => w.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  // Keys and option values as quoted strings (CSS has its own `gap`); words people read as whole words, case as
  // written ("Size", a group, is not "Custom size").
  const keys = plan.inputs.flatMap((i) => [i.key, ...(i.options ?? []).map((o) => o.value)]);
  const texts = [
    ...plan.inputs.flatMap((i) => [i.label, i.help, ...(i.options ?? []).map((o) => o.label)]),
    ...plan.groups.map((g) => g.name),
  ].filter(Boolean);
  assert.ok(keys.length > 10 && texts.length > 20, 'read the plan');
  assert.deepEqual(
    [
      ...keys.filter((k) => new RegExp(`['"\`]${escape(k)}['"\`]`).test(code)),
      ...texts.filter((w) => new RegExp(`\\b${escape(w)}\\b`).test(code)),
    ],
    [],
  );
  assert.deepEqual(planLines(code), []);
});

test('ST02_AC5 the check itself catches each kind of plan knowledge', () => {
  for (const text of [
    "const id = 'tote-wall'",
    'draw the Totes',
    "if (part.id.startsWith('brace-'))",
    'match(/^upright-\\d/)',
    "stock === '2x4-treated'",
  ]) {
    assert.equal(planLines(text).length, 1, text);
  }
  assert.equal(planLines('const spin = angle * 0.18').length, 0);
});

test('PE40 the drawn plan and build pages and what draws them name no plan, part id, stock id or tote', () => {
  const read = (path) => readFileSync(join(web, 'src', 'app', path), 'utf8');
  const files = ['ink/ink-model.ts', 'ink/step-poses.ts', 'ink/step-scene.ts', 'ink/model-scene.ts', 'pages/plan/ink-drawing.ts', 'pages/plan/take-it.ts',
    ...['pages/build/step-player', 'pages/build/drawn-build', 'pages/plan/drawn-plan', 'settings/size-card', 'shopping/receipt'].flatMap((f) => ['ts', 'html', 'css'].map((ext) => `${f}.${ext}`))];
  assert.deepEqual(files.flatMap((f) => planLines(read(f)).map(({ line, text }) => `${f}:${line}: ${text.trim()}`)), []);
});
