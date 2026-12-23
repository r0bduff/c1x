// EP-Site-Shell/ST-01 AC8: index.html is the app's only page shell, so both Umami tags (stats, then session
// recorder) must stay in its <head>. Run: npm test.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { runInNewContext } from 'node:vm';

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

// EP-Paid-Plans/ST-06, money code rule 4: script.js keeps the address the page opened with, so its hook must clean it.
test('ST06_stats_never_get_a_link_token_or_checkout_session', () => {
  assert.ok(head.split('<script').find((t) => t.includes('/script.js"')).includes('data-before-send="hidePrivateAddress"'));
  const site = 'https://www.cutonce.build';
  const page = { location: { href: `${site}/unlock` } };
  runInNewContext(head.match(/<script>([\s\S]*?)<\/script>/)[1], page);
  const sent = (url, referrer = '') => ({ ...page.hidePrivateAddress('event', { title: 'C1X', url, referrer }) });

  assert.deepEqual(sent(`${site}/unlock/abc-_123`), { title: 'C1X', url: `${site}/unlock`, referrer: '' });
  assert.equal(sent(`${site}/unlock`, '/unlock/abc').referrer, '/unlock');
  assert.equal(sent(`${site}/tote-wall?bays=5&session_id=cs_1`).url, `${site}/tote-wall?bays=5`);
  assert.equal(sent(`${site}/tote-wall?session_id=cs_1&bays=5`).url, `${site}/tote-wall?bays=5`);
  assert.equal(sent(`${site}/tote-wall`, '/tote-wall?session_id=cs_1').referrer, '/tote-wall');
  assert.equal(sent(`${site}/tote-wall?bays=5`).url, `${site}/tote-wall?bays=5`);

  for (const path of ['/unlock/abc', '/tote-wall?session_id=cs_1', '/tote-wall?bays=5&session_id=cs_1']) {
    page.location.href = site + path;
    assert.equal(page.hidePrivateAddress('event', { url: site + path }), undefined, `${path} was sent`);
  }
});
