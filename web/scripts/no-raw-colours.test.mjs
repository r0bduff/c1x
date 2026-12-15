// EP-Site-Shell/ST-02 AC6: a colour is written once, in the token file. Nothing else under web/src/ may hold
// a hex colour or an rgb()/rgba() call. Run: npm test (or npm run api:test, which CI runs).
// Not scanned: the token file itself, the theme-color line of index.html, and *.spec.ts (tests compare
// computed colours, which the browser reports as rgb()).
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join, relative, sep } from 'node:path';
import { test } from 'node:test';
import { fileURLToPath } from 'node:url';

const web = fileURLToPath(new URL('../', import.meta.url));
const src = join(web, 'src');
const tokenFile = join('src', 'styles', 'c1x-tokens.css');
const extensions = ['.css', '.ts', '.html', '.json', '.svg'];

// #rgb, #rgba, #rrggbb, #rrggbbaa, and the rgb()/hsl()/hwb()/lab()/lch()/oklab()/oklch() functions.
// shortcut: named colours (`color: white`) are not caught; add them if one ever slips in.
// shortcut: a link like href="#add" also looks like a colour; rename the anchor.
const rawColour = /#(?:[0-9a-f]{8}|[0-9a-f]{6}|[0-9a-f]{3,4})\b|\b(?:rgba?|hsla?|hwb|lab|lch|oklab|oklch)\(/i;

/** The lines of `text` that hold a raw colour, as { line, text }. `index.html`'s theme-color line is allowed. */
export function colourLines(text, { allowThemeColor = false } = {}) {
  return text
    .split('\n')
    .map((line, i) => ({ line: i + 1, text: line }))
    .filter(({ text }) => rawColour.test(text) && !(allowThemeColor && /name="theme-color"/.test(text)));
}

function* filesUnder(dir) {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const path = join(dir, entry.name);
    if (entry.isDirectory()) yield* filesUnder(path);
    else if (extensions.some((e) => entry.name.endsWith(e)) && !entry.name.endsWith('.spec.ts')) yield path;
  }
}

/** "file:line: text" for every raw colour under web/src/, so a failure says where. */
export function rawColourReport() {
  return [...filesUnder(src)]
    .filter((file) => relative(web, file) !== tokenFile)
    .flatMap((file) => {
      const name = relative(web, file).split(sep).join('/');
      const allow = name === 'src/index.html';
      return colourLines(readFileSync(file, 'utf8'), { allowThemeColor: allow }).map(
        ({ line, text }) => `${name}:${line}: ${text.trim()}`,
      );
    });
}

test('ST02_AC6 no raw colour outside the token file', () => {
  assert.deepEqual(rawColourReport(), []);
});

test('ST02_AC6 the check finds a hex colour in a component stylesheet and names the line', () => {
  const css = '.a {\n  color: var(--ink);\n}\n.b {\n  color: #a84a1a;\n}\n';
  assert.deepEqual(colourLines(css), [{ line: 5, text: '  color: #a84a1a;' }]);
});

test('ST02_AC6 the check finds every colour form', () => {
  for (const text of ['#fff', '#FFFF', '#fbfbf8', '#fbfbf8cc', 'rgb(0 0 0 / 0.1)', 'rgba(0,0,0,.1)', 'hsl(20 90% 55%)', 'oklch(0.7 0.15 50)']) {
    assert.equal(colourLines(`x: ${text};`).length, 1, text);
  }
});

test('ST02_AC6 the check leaves tokens, anchors and index.html theme-color alone', () => {
  for (const text of ['color: var(--orange-ink);', 'href="#safety"', 'id="#top"', 'mix(in srgb, var(--ink) 12%, transparent)']) {
    assert.deepEqual(colourLines(text), [], text);
  }
  const meta = '<meta name="theme-color" content="#232325">';
  assert.equal(colourLines(meta).length, 1);
  assert.deepEqual(colourLines(meta, { allowThemeColor: true }), []);
});
