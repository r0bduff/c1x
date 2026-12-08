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
  // The declaration runs to its first `;` or `{`, so an alias prettier wraps onto two lines is read whole.
  const declaration =
    /^\s*(?:export\s+)?(?:default\s+)?(?:declare\s+)?(?:abstract\s+)?(?:const\s+)?(interface|type|enum|class)\s+(\w+)([^;{]*)([;{]?)/gm;
  return [...source.matchAll(declaration)]
    .filter(([, , name]) => apiNames.has(name))
    .filter(
      ([, kind, , rest, end]) =>
        !(kind === 'type' && end === ';' && /=\s*(Schemas|components|paths)\b/.test(rest)),
    )
    .map(([, , name]) => name);
}

test('ST01_AC4 the check catches a hand-written copy and allows an alias of the generated type', () => {
  assert.deepEqual(copies('export interface Vec3 {\n  x: number;\n}'), ['Vec3']);
  assert.deepEqual(copies("type PartRole = 'cut' | 'reference';"), ['PartRole']);
  assert.deepEqual(copies('export class Vec3 {\n  x = 0;\n}'), ['Vec3']);
  assert.deepEqual(copies("export const enum PartRole {\n  Cut = 'cut',\n}"), ['PartRole']);
  assert.deepEqual(copies("export type Vec3 = Schemas['Vec3Dto'] & { w: number };"), ['Vec3']);
  assert.deepEqual(copies("export type Vec3 = Schemas['Vec3Dto'];"), []);
  assert.deepEqual(copies("export type PartDto =\n  components['schemas']['PartDto'];"), []);
  assert.deepEqual(copies("type Vec3 = paths['/x']['get']['responses'][200];"), []);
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
