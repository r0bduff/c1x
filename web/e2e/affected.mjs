// Runs only the browser tests a change can affect (RP-D26). GitHub and the build loop both use it.
//   node e2e/affected.mjs [playwright options]   the tests for what changed since BASE (default: the open release)
//   node e2e/affected.mjs --plan                 only say what would run, for the CI workflow
// Everything runs only on the release pull request into main and when a release is published (ALL=true in ci.yml).
import { execFileSync, spawnSync } from 'node:child_process';
import { appendFileSync, existsSync, readdirSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const web = fileURLToPath(new URL('..', import.meta.url));
const words = (list) => list.trim().split(/\s+/).filter(Boolean);

const VIEWER = `parts-viewer orbit model-fills-frame model-update model-follows dimension-lines frame-by-extent limit-box
  exploded-view moving-parts watch-build tote-pull turned-parts wall-hung bevels-and-hardware cr19-tools shared-look`;
const SITE = 'smoke site-header site-footer favicon not-found'; // one load of each page, and the frame around it
const ANY_PAGE = 'drawn-build drawn-plan smoke home plans plan paid-plan build steps saved-build'; // services most pages call
const EVERYTHING = 'everything';

// First match wins. '' = no browser test can notice this file.
export const AREAS = [
  [/\.(md|spec\.ts)$|^\.|^scripts\/|^proxy\.conf\.json$/, ''],
  [/^src\/app\/api\/(openapi\.json|schema\.ts|models\.ts)$/, ''], // types only: the build fails if a page no longer fits
  [/^(package(-lock)?|angular|tsconfig.*)\.json$|^playwright\.config\.ts$/, EVERYTHING],
  [/^e2e\//, 'smoke plan parts-viewer'], // the shared helpers; a changed test always runs itself

  [/^src\/app\/viewer\//, VIEWER],
  [/^src\/app\/ink\//, 'home about drawn-build drawn-plan'],
  [/^src\/app\/drawing\//, 'drawing build figures'],
  [/^src\/app\/length\//, 'drawn-build drawn-plan fractions figures shopping drawing dimension-lines'],
  [/^src\/app\/settings\/size-card/, 'drawn-plan'],
  [/^src\/app\/settings\//, 'drawn-plan settings size-panel limit-box model-follows address'],
  [/^src\/app\/shopping\/receipt/, 'drawn-plan'],
  [/^src\/app\/shopping\//, 'drawn-plan shopping plan-price'],
  [/^src\/app\/share\//, 'share share-removed'],
  [/^src\/app\/plans\/next-plan/, 'drawn-plan drawn-build'],
  [/^src\/app\/plans\//, 'plans home plan-price share-build'],
  [/^src\/app\/share-offer\//, 'share-offer'],
  [/^src\/app\/core\/spam-check\.ts$/, 'support share-build'],
  [/^src\/app\/(core|layout)\/cart/, 'cart site-header drawn-plan plans paid-plan'],
  [/^src\/app\/(core|api)\//, ANY_PAGE],

  [/^src\/app\/pages\/home\//, 'home shared-look'],
  [/^src\/app\/pages\/plan\/(drawn-plan|ink-drawing|take-it)/, 'drawn-plan'],
  [/^src\/app\/pages\/plan\//, 'drawn-plan plan plan-top plan-tail pdf-box plan-price paid-plan address settings share size-panel'],
  [/^src\/app\/pages\/top-row\.css$/, 'plan plan-top build saved-build'],
  [/^src\/app\/pages\/plans\//, 'plans plans-recovery saved-versions cart'],
  [/^src\/app\/pages\/build\/(drawn-build|step-player)/, 'drawn-build'],
  [/^src\/app\/pages\/build\//, 'drawn-build build build-extra build-steps progress saved-build saved-versions wall-hung no-tip-jar'],
  [/^src\/app\/pages\/steps\//, 'steps progress exploded-view saved-versions wall-hung no-tip-jar'],
  [/^src\/app\/pages\/about\//, 'about no-tip-jar'],
  [/^src\/app\/pages\/legal\//, 'legal'],
  [/^src\/app\/pages\/(fine-print|resend|recovery)/, 'fine-print plans-recovery saved-build'],
  [/^src\/app\/core\/open-emailed-link/, 'plans-recovery saved-build'],
  [/^src\/app\/pages\/save-build\//, 'saved-build saved-versions'],
  [/^src\/app\/pages\/share-build\//, 'share-build share-removed share-offer'],
  [/^src\/app\/pages\/support\//, 'support'],
  [/^src\/app\/pages\/not-found\//, 'not-found'],
  [/^src\/app\/pages\/drawing-test\//, 'drawing'],

  [/^src\/app\/layout\/|^src\/app\/app\.|^src\/(index\.html|main\.ts|styles)|^public\//, SITE],

  [/^src\/testing\/fixtures\/plans\.json$/, 'plans home plan-price'],
  [/^src\/testing\/fixtures\/tote-wall-plan\.json$/, 'plan settings size-panel'],
  [/^src\/testing\/fixtures\/drawn-/, 'drawn-build drawn-plan'],
  [/^src\/testing\/fixtures\/(bevels|moving|turned|viewer)-/, 'bevels-and-hardware moving-parts turned-parts'],
  [/^src\/testing\/fixtures\//, 'plan build build-steps figures shopping'], // recorded sample builds
  [/^src\/testing\//, 'saved-build model-fills-frame'],
];
/** Pictures for a pull request, not checks: run by name when wanted (README.md). */
export const ON_DEMAND = ['screenshots'];

/** The tests for some changed files (paths from the repo root), and any file the list above doesn't know. */
export function pick(files) {
  const specs = new Set();
  const unknown = [];
  for (const file of files.filter((f) => f.startsWith('web/')).map((f) => f.slice(4))) {
    const own = /^e2e\/(.+)\.spec\.ts$/.exec(file);
    const area = own ? own[1] : AREAS.find(([paths]) => paths.test(file))?.[1];
    if (area === undefined) unknown.push(file);
    else words(area).forEach((s) => specs.add(s));
  }
  return { everything: specs.has(EVERYTHING), specs: [...specs].filter((s) => s !== EVERYTHING).sort(), unknown };
}

function changed() {
  const base = process.env.BASE || 'origin/main';
  const list = execFileSync('git', ['diff', '--name-only', `${base}...${process.env.HEAD || 'HEAD'}`], { cwd: web, encoding: 'utf8' });
  return words(list);
}

function choose() {
  if (process.env.ALL === 'true') return { everything: true, specs: [] };
  if (process.env.SPECS) return { everything: process.env.SPECS === EVERYTHING, specs: words(process.env.SPECS) };
  const { unknown: all, ...picked } = pick(changed());
  const unknown = all.filter((f) => existsSync(join(web, f))); // a removed page needs no entry
  if (unknown.length) {
    console.error(`Which browser tests cover these? Add them to AREAS in web/e2e/affected.mjs:\n  ${unknown.join('\n  ')}`);
    process.exit(1);
  }
  const there = new Set(readdirSync(join(web, 'e2e'))); // a deleted test is a change too
  return { ...picked, specs: picked.specs.filter((s) => there.has(`${s}.spec.ts`)) };
}

function playwright(specs, options) {
  const cli = join(web, 'node_modules/@playwright/test/cli.js');
  const only = specs.map((s) => `[\\\\/]${s}\\.spec\\.ts$`);
  const { status } = spawnSync(process.execPath, [cli, 'test', ...only, '--pass-with-no-tests', ...options], { cwd: web, stdio: 'inherit' });
  if (status !== 0) process.exit(status ?? 1);
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const options = process.argv.slice(2);
  const { everything, specs } = choose();
  const what = everything ? EVERYTHING : specs.join(' ');
  console.log(`Browser tests for this change: ${what || 'none'}`);
  if (options[0] === '--plan') {
    const shards = everything || specs.length > 8 ? [1, 2, 3] : [1]; // GitHub machines per screen size
    appendFileSync(process.env.GITHUB_OUTPUT, `specs=${what}\nshards=${JSON.stringify(shards)}\n`);
    appendFileSync(process.env.GITHUB_STEP_SUMMARY, `Browser tests for this change: ${what || 'none'}\n`);
  } else if (everything && process.env.CI) {
    playwright([], options);
  } else if (everything) {
    console.log('That is the whole suite: a short set runs here, and GitHub runs all of it on the pull request.');
    playwright(['smoke', 'plan', 'parts-viewer'], options);
  } else if (specs.length) {
    // The quick look at every page stays quick: over 60 seconds it fails. Raising this needs Robert's OK (RP-D26).
    if (specs.includes('smoke')) playwright(['smoke'], [...options, '--global-timeout=60000']);
    const rest = specs.filter((s) => s !== 'smoke');
    if (rest.length) playwright(rest, options);
  }
}
