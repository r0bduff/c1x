// EP-Configurator/ST-07 AC6: fractions are drawn in one place, the length component. No other source file under
// web/src/ holds a ready-made fraction character (½ ¼ ¾ ⅛ …) or builds a fraction itself. Run: npm test / npm run api:test.
// Not scanned: *.spec.ts (tests quote examples) and the generated API types.
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join, relative, sep } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const web = fileURLToPath(new URL('../', import.meta.url));
const allowed = 'src/app/length/length.ts';
// Ready-made fraction characters, the fraction slash, or the length component's own fraction markup.
// (Superscript digits alone are not matched: `m²` is not a fraction.)
const drawsFraction = /[½¼¾⅓⅔⅕⅖⅗⅘⅙⅚⅐⅛⅜⅝⅞⅑⅒⁄]|<sup>|<sub>|class="frac"/;

function* filesUnder(dir) {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const path = join(dir, entry.name);
    if (entry.isDirectory()) yield* filesUnder(path);
    else if (/\.(ts|html|css)$/.test(entry.name) && !entry.name.endsWith('.spec.ts')) yield path;
  }
}

test('ST07_AC6 only the length component draws fractions', () => {
  const found = [...filesUnder(join(web, 'src'))]
    .map((file) => relative(web, file).split(sep).join('/'))
    .filter((name) => name !== 'src/app/api/schema.ts' && drawsFraction.test(readFileSync(join(web, name), 'utf8')));
  assert.deepEqual(found, [allowed]);
});
