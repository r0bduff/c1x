// EP-Model-Viewer/ST-01 AC4: no hand-written copy of an API type in the app. A type, interface or
// enum named after one in the API's description (with or without "Dto") must point at the generated
// types (`Schemas[...]` or `components[...]`), not spell the shape out. Run: npm run api:test
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join, relative } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const src = fileURLToPath(new URL('../src/', import.meta.url));
const generated = join(src, 'app', 'api', 'schema.ts');

const apiNames = new Set(
  Object.keys(
    JSON.parse(readFileSync(join(src, 'app', 'api', 'openapi.json'), 'utf8')).components.schemas,
  ).flatMap((name) => [name, name.replace(/Dto$/, '')]),
);

/** Names declared in `source` that copy an API type's name without pointing at the generated one. */
export function copies(source) {
  const declaration = /^\s*(?:export\s+)?(?:declare\s+)?(interface|type|enum)\s+(\w+)([^\n]*)/gm;
  return [...source.matchAll(declaration)]
    .filter(([, , name]) => apiNames.has(name))
    .filter(
      ([, kind, , rest]) => !(kind === 'type' && /=\s*(Schemas|components)\b[^{]*;/.test(rest)),
    )
    .map(([, , name]) => name);
}

test('ST01_AC4 the check catches a hand-written copy and allows an alias of the generated type', () => {
  assert.deepEqual(copies('export interface Vec3 {\n  x: number;\n}'), ['Vec3']);
  assert.deepEqual(copies("type PartRole = 'cut' | 'reference';"), ['PartRole']);
  assert.deepEqual(copies("export type Vec3 = Schemas['Vec3Dto'];"), []);
});

test('ST01_AC4 no hand-written duplicate of any API type remains in web/', () => {
  const found = readdirSync(src, { recursive: true })
    .map((file) => join(src, file))
    .filter((file) => file.endsWith('.ts') && file !== generated)
    .flatMap((file) =>
      copies(readFileSync(file, 'utf8')).map((name) => `${relative(src, file)}: ${name}`),
    );

  assert.deepEqual(found, []);
});
