// CR-13.AC1: every token in the design system's file is defined, with the same value, in the app's token file.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const read = (p) => readFileSync(new URL(p, import.meta.url), 'utf8').replace(/\/\*[\s\S]*?\*\//g, '');
const block = (css, selector) => {
  const start = css.indexOf(selector);
  const open = css.indexOf('{', start);
  const body = css.slice(open + 1, css.indexOf('}', open));
  return Object.fromEntries([...body.matchAll(/(--[\w-]+)\s*:\s*([^;]+);/g)].map((m) => [m[1], m[2].replace(/\s+/g, ' ').trim()]));
};

const design = read('../../docs/design/system/c1x-design-tokens.css');
const app = read('../src/styles/c1x-tokens.css');

// The design system's garage block is `[data-theme="dark"],\n.c1x-dark {`; the app only uses the attribute.
for (const [name, designSel] of [['light', ':root {'], ['garage', '.c1x-dark {']]) {
  test(`CR13_AC1_${name}_tokens_match_the_design_system`, () => {
    const want = block(design, designSel);
    const have = block(app, name === 'light' ? ':root {' : '[data-theme="dark"] {');
    assert.ok(Object.keys(want).length > 5, 'design system block found');
    for (const [token, value] of Object.entries(want)) assert.equal(have[token], value, token);
  });
}
