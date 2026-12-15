// EP-Site-Shell/ST-01 AC8: index.html is the app's only page shell, so both Umami tags (stats, then session
// recorder) must stay in its <head>. Run: npm test.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';

const head = readFileSync(new URL('../src/index.html', import.meta.url), 'utf8').split('</head>')[0];
const websiteId = 'd867f973-c38c-414f-a4c8-f6733bcdd81a';

for (const file of ['script.js', 'recorder.js']) {
  test(`ST01_AC8_index_html_head_has_umami_${file}`, () => {
    const src = `https://stats.cutonce.build/${file}`;
    const tag = head.split('<script').find((t) => t.includes(`src="${src}"`));
    assert.ok(tag, `${file} tag missing from <head>`);
    assert.ok(tag.includes(`data-website-id="${websiteId}"`), `${file} tag has the wrong data-website-id`);
    assert.ok(tag.includes('data-domains="www.cutonce.build"'), `${file} tag lost data-domains`);
  });
}
