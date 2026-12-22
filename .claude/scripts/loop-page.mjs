// Status page for the build loop, with Start, Pause and Stop: node .claude/scripts/loop-page.mjs
// Reads .uat/loop (written by run-loop.sh); the buttons run run-loop.sh. No packages, no model calls.
import { createServer } from 'node:http';
import { execFile, spawn } from 'node:child_process';
import { closeSync, existsSync, fstatSync, openSync, readFileSync, readSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { promisify } from 'node:util';

const run = promisify(execFile);
const ROOT = join(import.meta.dirname, '../..');
const STATE = join(ROOT, '.uat/loop');
const PORT = Number(process.env.LOOP_PAGE_PORT ?? 4517);
const REPO = JSON.parse(readFileSync(join(ROOT, '.claude/story-stick.json'), 'utf8')).repo;
const TROUBLE = /couldn't|could not|can't|cannot|failed|refused|session ended with exit|no commit|no requirement file|no REVIEW comment|gave no result|still not merged|parked with|no progress|timed out|older than|run codex login/i;

const read = (...path) => { try { return readFileSync(join(STATE, ...path), 'utf8').trim(); } catch { return ''; } };

function logLines() {  // the loop's own lines: "2026-12-22 12:22:31 [claude-build-1] text"
  let fd;
  try { fd = openSync(join(STATE, 'loop.log')); } catch { return []; }
  try {
    // shortcut: only the last 512 KB, about two days of log; read more if older errors matter
    const size = fstatSync(fd).size, buffer = Buffer.alloc(Math.min(size, 512 * 1024));
    readSync(fd, buffer, 0, buffer.length, size - buffer.length);
    return [...buffer.toString().matchAll(/^(\d{4}-\d\d-\d\d) (\d\d:\d\d:\d\d) \[([\w-]+)\] (.*?)\r?$/gm)]
      .map(([, day, time, worker, text]) => ({ at: Date.parse(`${day}T${time}`), worker, text }));
  } finally { closeSync(fd); }
}

async function status() {
  const lines = logLines(), now = Date.now();
  const names = existsSync(STATE) ? readdirSync(STATE).filter(name => /^((claude|codex)-)?(build-\d+|review)$/.test(name)) : [];
  // The pids are Git Bash's own, so only bash can check them.
  const pids = names.map(name => read(name, 'lock/pid')).filter(pid => /^\d+$/.test(pid));
  const alive = pids.length
    ? (await run('bash', ['-c', 'for p; do ! kill -0 "$p" 2>/dev/null || echo "$p"; done', '_', ...pids], { windowsHide: true })).stdout.split(/\s+/)
    : [];
  const workers = [];
  for (const name of names) {
    const running = alive.includes(read(name, 'lock/pid') || '-');
    const own = lines.filter(line => line.worker === name);
    if (!running && !(own.at(-1)?.at > now - 12 * 3600e3)) continue;   // left over from another mode
    const cards = running ? read(name, 'card').split(/\s+/).filter(Boolean) : [];
    let since = null;
    try { if (cards.length) since = Math.floor(statSync(join(STATE, name, 'card')).mtimeMs / 1000) * 1000; } catch { /* the step just ended */ }
    const step = since ? own.filter(line => line.at >= since) : [];
    const session = step.findLast(line => /^(build|review) #\d+ on \S+, effort/.test(line.text));
    const model = session?.text.match(/ on (\S+),/)[1] ?? '';
    const error = own.findLast(line => TROUBLE.test(line.text));
    const provider = name.match(/^(claude|codex)-/)?.[1];
    const pausedUntil = Math.max(0, ...names.filter(other => other.startsWith(`${provider}-`)).map(other => Number(read(other, 'cooldown')) * 1000));
    const last = step.at(-1)?.text ?? '';
    let doing = 'Waiting for work';
    if (!running) doing = `Not running. ${own.at(-1).text}`;
    else if (since && !last) doing = 'Getting ready';
    else if (since && step.at(-1) === session) doing = name.endsWith('review') && last.startsWith('review') ? 'Reviewing' : 'Building';
    else if (since && last.startsWith('usage #')) doing = last.includes(' build ') ? 'Opening the pull request' : 'Waiting for checks, then merging';
    else if (since) doing = last;
    else if (pausedUntil > now) doing = 'Waiting for the usage limit to reset';
    workers.push({ name, running, cards, since, doing, model, provider: provider ?? (model && (model.startsWith('claude') ? 'claude' : 'codex')),
      error: error && { at: error.at, text: error.text } });
  }
  return { repo: REPO, now, paused: existsSync(join(STATE, 'pause')), stopping: existsSync(join(STATE, 'stop')), workers };
}

function loop(...args) {
  return new Promise((resolve, reject) => {
    // detached: the workers get no console of ours, so closing this window never stops the loop.
    const child = spawn('bash', ['.claude/scripts/run-loop.sh', ...args], { cwd: ROOT, detached: true, windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'] });
    let output = '';
    child.stdout.on('data', data => output += data);
    child.stderr.on('data', data => output += data);
    child.on('error', reject);
    child.on('close', code => code ? reject(new Error(output || `run-loop.sh ended with exit ${code}`)) : resolve(output));
  });
}

async function findCodex() {  // the Codex app's folder name changes with each update, so look it up
  if (process.platform !== 'win32' || process.env.STORY_STICK_CODEX) return;
  const { stdout } = await run('powershell.exe', ['-NoProfile', '-Command', '(Get-AppxPackage OpenAI.Codex).InstallLocation'], { windowsHide: true }).catch(() => ({ stdout: '' }));
  const exe = stdout.trim() && join(stdout.trim(), 'app/resources/codex.exe');
  return exe && existsSync(exe) ? exe.replaceAll('\\', '/') : undefined;
}

const actions = {
  async start() {
    const codex = await findCodex();
    if (codex) process.env.STORY_STICK_CODEX = codex;
    await loop('resume');
    return loop('--provider', process.env.STORY_STICK_PROVIDER || 'dual', 'start');
  },
  pause: () => loop('pause'),
  stop: () => loop('stop'),
};
let busy = false;

const server = createServer(async (request, response) => {
  const send = (code, type, body) => response.writeHead(code, {
    'content-type': `${type}; charset=utf-8`, 'cache-control': 'no-store', 'x-frame-options': 'DENY', 'x-content-type-options': 'nosniff',
  }).end(body);
  // Only this page may read or press anything: the Host check stops a site that points its own name
  // at 127.0.0.1, the Origin check stops every other site's requests, X-Frame-Options stops framing.
  const host = `127.0.0.1:${server.address().port}`;
  if (request.headers.host !== host) return send(403, 'text/plain', 'Forbidden');
  try {
    if (request.method === 'GET' && request.url === '/') return send(200, 'text/html', PAGE);
    if (request.method === 'GET' && request.url === '/status') return send(200, 'application/json', JSON.stringify({ ...await status(), busy }));
    const action = request.method === 'POST' && Object.hasOwn(actions, request.url.slice(1)) && actions[request.url.slice(1)];
    if (!action) return send(404, 'text/plain', 'Not found');
    if (request.headers.origin !== `http://${host}`) return send(403, 'text/plain', 'Forbidden');
    if (busy) return send(409, 'text/plain', 'Still working on the last button.');
    busy = true;
    try { send(200, 'text/plain', await action()); } finally { busy = false; }
  } catch (error) { send(500, 'text/plain', error.message); }
});

const PAGE = `<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>Build loop</title><link rel="icon" href="data:,">
<style>
  :root { color-scheme: light dark; --line: light-dark(#ddd, #444); --soft: light-dark(#666, #aaa); --bad: light-dark(#a3260f, #ff9c80) }
  body { font: 16px/1.45 system-ui, sans-serif; max-width: 760px; margin: 32px auto; padding: 0 16px; background: light-dark(#fbfbf8, #1d1f21) }
  h1 { font-size: 22px; margin: 0 } h2 { font-size: 16px; margin: 0 }
  header, article > div { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; justify-content: space-between }
  button { font: inherit; padding: 6px 18px; border: 1px solid var(--soft); border-radius: 99px; background: none; color: inherit; cursor: pointer }
  button:disabled { opacity: .4; cursor: default } #start { background: #f47a3c; border-color: #f47a3c; color: #1d1f21 }
  article { border-top: 1px solid var(--line); padding: 14px 0 } p { margin: 4px 0; overflow-wrap: anywhere }
  .soft { color: var(--soft); font-size: 14px } .bad { color: var(--bad); font-size: 14px } #note { white-space: pre-wrap }
</style>
<header><h1>Build loop</h1><div>
  <button id="start" title="Start every worker, or carry on after a pause">Start</button>
  <button id="pause" title="Finish the cards already started, take no new ones">Pause</button>
  <button id="stop" title="Every worker stops after its current step">Stop</button></div></header>
<p id="state" role="status">Loading</p><p id="note" class="bad" role="alert"></p><main></main>
<script>
const $ = id => document.getElementById(id), main = document.querySelector('main');
let pressed = false;
const el = (tag, text, cls) => Object.assign(document.createElement(tag), { textContent: text, className: cls || '' });
const ago = ms => { const m = Math.max(0, Math.floor(ms / 60000)); return m < 60 ? m + ' min' : Math.floor(m / 60) + ' h ' + m % 60 + ' min'; };
const set = text => { if ($('state').textContent !== text) $('state').textContent = text; };
async function refresh() {
  let s;
  try { const r = await fetch('/status'); if (!r.ok) throw new Error(await r.text()); s = await r.json(); }
  catch (e) {
    set(e instanceof TypeError ? 'This page has lost its server. Open it again from the shortcut.' : "Can't read the loop: " + e.message);
    main.replaceChildren(); for (const id of ['start', 'pause', 'stop']) $(id).disabled = true; return;
  }
  const on = s.workers.filter(w => w.running).length, wait = pressed || s.busy;
  set(wait ? 'Working on it' : !on ? 'Stopped' : s.stopping ? 'Stopping: each worker finishes its current step' :
    s.paused ? (s.workers.some(w => w.cards.length) ? 'Paused: finishing the cards already started' : 'Paused') : 'Running: ' + on + ' of ' + s.workers.length + ' workers');
  $('start').textContent = on && s.paused && !s.stopping ? 'Resume' : 'Start';
  $('start').disabled = wait || (on === s.workers.length && on > 0 && !s.paused && !s.stopping);
  $('pause').disabled = wait || !on || s.paused || s.stopping;
  $('stop').disabled = wait || !on || s.stopping;
  main.replaceChildren(...s.workers.map(w => {
    const a = el('article', ''), top = el('div', ''), h = el('h2', w.name + (w.cards.length ? ' on ' : ''));
    w.cards.forEach((c, i) => { if (i) h.append(', '); const l = el('a', '#' + c); l.href = 'https://github.com/' + s.repo + '/issues/' + c; l.target = '_blank'; h.append(l); });
    top.append(h, el('span', w.since ? ago(s.now - w.since) : '', 'soft'));
    a.append(top, el('p', w.doing));
    if (w.provider) a.append(el('p', (w.provider === 'claude' ? 'Claude' : 'Codex') + (w.model ? ', ' + w.model : ''), 'soft'));
    if (w.error) a.append(el('p', 'Last error, ' + ago(s.now - w.error.at) + ' ago: ' + w.error.text, 'bad'));
    return a;
  }));
}
for (const id of ['start', 'pause', 'stop']) $(id).onclick = async () => {
  pressed = true; $('note').textContent = ''; refresh();
  try { const r = await fetch('/' + id, { method: 'POST' }); if (!r.ok) $('note').textContent = await r.text(); }
  catch { $('note').textContent = 'The button did not reach the loop.'; }
  pressed = false; refresh();
};
refresh(); setInterval(() => document.hidden || refresh(), 5000); document.onvisibilitychange = () => document.hidden || refresh();
</script></html>`;

const open = url => { console.log(url); if (process.argv.includes('--open')) spawn('explorer.exe', [url], { stdio: 'ignore' }).on('error', () => {}); };
server.on('error', error => {
  if (error.code !== 'EADDRINUSE') throw error;
  open(`http://127.0.0.1:${PORT}/`);   // already open from an earlier click
});
server.listen(PORT, '127.0.0.1', () => open(`http://127.0.0.1:${server.address().port}/`));
