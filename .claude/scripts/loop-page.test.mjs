// node --test .claude/scripts/loop-page.test.mjs: the page's server against a stub run-loop.sh.
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { once } from 'node:events';
import { cpSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { request } from 'node:http';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { after, before, test } from 'node:test';

const root = mkdtempSync(join(tmpdir(), 'loop page ')), state = join(root, '.uat/loop');
let server, worker, url;

const stamp = date => new Date(date - new Date(date).getTimezoneOffset() * 60e3).toISOString().slice(0, 19).replace('T', ' ');
const post = (path, headers) => new Promise((resolve, reject) => {
  request(url + path, { method: 'POST', headers }, response => { response.resume(); resolve(response.statusCode); }).on('error', reject).end();
});
const calls = () => { try { return readFileSync(join(root, 'calls'), 'utf8').trim().split('\n'); } catch { return []; } };

before(async () => {
  mkdirSync(join(root, '.claude/scripts'), { recursive: true });
  cpSync(join(import.meta.dirname, 'loop-page.mjs'), join(root, '.claude/scripts/loop-page.mjs'));
  writeFileSync(join(root, '.claude/story-stick.json'), '{"repo":"o/r"}');
  writeFileSync(join(root, '.claude/scripts/run-loop.sh'), 'echo "$*" >> calls\n[ "$1" != stop ] || { echo "stub refused"; exit 1; }\n');
  for (const name of ['claude-build-1', 'codex-review', 'build-2']) mkdirSync(join(state, name, 'lock'), { recursive: true });
  writeFileSync(join(state, 'codex-review/lock/pid'), '999999999');
  writeFileSync(join(state, 'claude-build-1/card'), '41\n42\n');
  const now = Date.now() + 1000;
  writeFileSync(join(state, 'loop.log'), [
    `${stamp(now - 3600e3)} [claude-build-1] build #40: session ended with exit 1 (see its log)`,
    `${stamp(now - 3600e3)} [codex-review] nothing to do in 0.6.0; worker finished`,
    'remote: noise',
    `${stamp(now)} [claude-build-1] build #41 on claude-sonnet-5-6, effort high (log: x)`, ''].join('\n'));
  // A bash process, because its pid is what a real lock holds.
  worker = spawn('bash', ['-c', 'echo $$; read -r _'], { stdio: ['pipe', 'pipe', 'inherit'] });
  writeFileSync(join(state, 'claude-build-1/lock/pid'), String((await once(worker.stdout, 'data'))[0]));
  server = spawn(process.execPath, [join(root, '.claude/scripts/loop-page.mjs')], { env: { ...process.env, LOOP_PAGE_PORT: '0', STORY_STICK_PROVIDER: 'dual', STORY_STICK_CODEX: 'codex' }, stdio: ['ignore', 'pipe', 'inherit'] });
  url = String((await once(server.stdout, 'data'))[0]).trim();
});
after(async () => { worker.stdin.end(); server.kill(); await once(server, 'exit'); rmSync(root, { recursive: true, force: true }); });

test('shows each worker: card, model, step, time and last error', async () => {
  const { workers } = await (await fetch(url + 'status')).json();
  assert.deepEqual(workers.map(w => w.name), ['claude-build-1', 'codex-review']);
  const [build, review] = workers;
  assert.deepEqual([build.running, build.cards, build.doing, build.provider, build.model], [true, ['41', '42'], 'Building', 'claude', 'claude-sonnet-5-6']);
  assert.ok(build.since > 0);
  assert.match(build.error.text, /exit 1/);
  assert.deepEqual([review.running, review.doing, review.error], [false, 'Not running. nothing to do in 0.6.0; worker finished', undefined]);
});

test('another site cannot press a button or read the page', async () => {
  const host = new URL(url).host;
  assert.equal(await post('stop', {}), 403);
  assert.equal(await post('stop', { origin: 'https://evil.example' }), 403);
  assert.equal(await post('stop', { host: 'evil.example', origin: 'http://evil.example' }), 403);
  assert.equal((await fetch(url + 'stop')).status, 404);
  assert.equal((await fetch(url)).headers.get('x-frame-options'), 'DENY');
  assert.deepEqual(calls(), []);
  assert.equal(await post('pause', { origin: `http://${host}` }), 200);
  assert.deepEqual(calls(), ['pause']);
});

test('Start resumes and starts dual mode; a refusal reaches the page', async () => {
  const headers = { origin: new URL(url).origin };
  assert.equal(await post('start', headers), 200);
  assert.deepEqual(calls().slice(1), ['resume', '--provider dual start']);
  const stop = await fetch(url + 'stop', { method: 'POST', headers });
  assert.deepEqual([stop.status, (await stop.text()).trim()], [500, 'stub refused']);
});
