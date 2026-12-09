// Tests for release.mjs (EP-Release-Pipeline/ST-02 Req 7). Run: node --test .github/scripts/
// Each test name starts with the acceptance criterion or requirement it proves.
//
// The first part tests the rules with fixture inputs. The second part runs the real command line
// against a throwaway git repository with real commits and tags, the same way the workflows do.

import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync, writeFileSync, mkdirSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { after, before, describe, test } from 'node:test';
import { fileURLToPath } from 'node:url';
import {
  alreadyReleasedMessage,
  changelogSection,
  checkDeploy,
  cardsFromPrs,
  checkGate,
  checkPublish,
  checkPush,
  isDocsOnly,
  nextRc,
  previousRcTag,
  prNumbersBetween,
  prNumbersFromSubjects,
  readVersionPrefix,
  releaseBranchVersion,
  releaseRecordStatus,
  splitReleaseItems,
} from './release.mjs';

const props = (version) => `<Project>\n  <PropertyGroup>\n    <VersionPrefix>${version}</VersionPrefix>\n  </PropertyGroup>\n</Project>\n`;
const changelog = `# Changelog\n\n## [0.3.0]\n\n- Tote wall.\n- Configurator.\n\n## [0.2.0] - 2026-12-08\n\n- Versions.\n`;
const record = (status) => `# REL-0.3.0\n\n| Field | Value |\n|---|---|\n| Version | 0.3.0 |\n| Status | ${status} |\n`;

describe('rules', () => {
  test('Req 7: VersionPrefix is read from Directory.Build.props', () => {
    assert.equal(readVersionPrefix(props('0.2.0')), '0.2.0');
    assert.equal(readVersionPrefix(readFileSync(join(repoRoot(), 'Directory.Build.props'), 'utf8')).split('.').length, 3);
    assert.throws(() => readVersionPrefix('<Project />'), /exactly one <VersionPrefix>/);
    assert.throws(() => readVersionPrefix(props('0.3')), /not a MAJOR.MINOR.PATCH/);
  });

  test('Req 7: release branch names', () => {
    assert.equal(releaseBranchVersion('release/0.3.0'), '0.3.0');
    assert.equal(releaseBranchVersion('refs/heads/release/0.3.1'), '0.3.1');
    assert.equal(releaseBranchVersion('epic/EP-Tote-Wall'), null);
    assert.equal(releaseBranchVersion('release/next'), null);
    assert.equal(releaseBranchVersion('main'), null);
  });

  test('AC2: deploy fails before building on a branch not named release/*', () => {
    const result = checkDeploy({ branch: 'epic/EP-Tote-Wall', versionPrefix: '0.3.0', tags: [] });
    assert.equal(result.version, null);
    assert.match(result.failures.join(), /is not a release branch/);
  });

  test('AC2: deploy fails before building when VersionPrefix does not match the branch', () => {
    const result = checkDeploy({ branch: 'release/0.3.0', versionPrefix: '0.2.0', tags: [] });
    assert.match(result.failures.join(), /VersionPrefix .* is 0\.2\.0, but the branch is release\/0\.3\.0/);
  });

  test('Req 1.1: deploy fails when the version is already released', () => {
    const result = checkDeploy({ branch: 'release/0.3.0', versionPrefix: '0.3.0', tags: ['v0.3.0', 'v0.3.0-rc.2'] });
    assert.match(result.failures.join(), /already released/);
  });

  test('Req 1.1: deploy goes ahead on a matching release branch', () => {
    assert.deepEqual(checkDeploy({ branch: 'release/0.3.0', versionPrefix: '0.3.0', tags: ['v0.2.0'] }), {
      version: '0.3.0',
      failures: [],
    });
  });

  test('AC1 (logic): first deploy is rc.1, a new commit gets rc.2, re-running on that commit reuses rc.2', () => {
    const first = nextRc({ version: '0.0.99', tags: [], headTags: [] });
    assert.deepEqual(first, { rc: 1, rcVersion: '0.0.99-rc.1', tag: 'v0.0.99-rc.1', create: true });

    const second = nextRc({ version: '0.0.99', tags: ['v0.0.99-rc.1'], headTags: [] });
    assert.deepEqual(second, { rc: 2, rcVersion: '0.0.99-rc.2', tag: 'v0.0.99-rc.2', create: true });

    const rerun = nextRc({ version: '0.0.99', tags: ['v0.0.99-rc.1', 'v0.0.99-rc.2'], headTags: ['v0.0.99-rc.2'] });
    assert.deepEqual(rerun, { rc: 2, rcVersion: '0.0.99-rc.2', tag: 'v0.0.99-rc.2', create: false });
  });

  test('Req 1.3: rc numbers count per version, and never collide with an existing tag', () => {
    const tags = ['v0.3.0-rc.1', 'v0.3.0-rc.2', 'v0.4.0-rc.1', 'v0.3.0', 'v0.3.0-rc.x'];
    assert.equal(nextRc({ version: '0.4.0', tags, headTags: [] }).rc, 2);
    assert.equal(nextRc({ version: '0.3.0', tags, headTags: [] }).rc, 3);
    assert.equal(nextRc({ version: '0.3.0', tags: ['v0.3.0-rc.3'], headTags: [] }).rc, 4); // rc.1/rc.2 deleted
    assert.equal(nextRc({ version: '0.3.0', tags, headTags: ['v0.4.0-rc.1'] }).create, true); // another version's rc on head
  });

  test('AC4 (rule): docs-only means only docs/, prototypes/ and *.md', () => {
    assert.equal(isDocsOnly(['docs/requirements/README.md', 'prototypes/tote-wall-model/index.html', 'CLAUDE.md', 'web/README.md']), true);
    assert.equal(isDocsOnly(['docs/a.md', 'src/Plans.Api/Program.cs']), false);
    assert.equal(isDocsOnly(['.github/workflows/publish.yml']), false);
    assert.equal(isDocsOnly(['documentation.txt']), false);
    assert.equal(isDocsOnly([]), false);
    assert.equal(isDocsOnly(['docs/NOTES.MD']), true); // under docs/ anyway
    assert.equal(isDocsOnly(['NOTES.MD']), false); // like paths-ignore '**/*.md': case-sensitive
  });

  test('AC5: an already-released version (tag on another commit) fails publish with the stated message', () => {
    const result = checkPublish({ branch: 'main', versionPrefix: '0.3.0', releasedTagCommit: 'aaa111', headSha: 'bbb222', changelog });
    assert.equal(result.action, 'fail');
    assert.equal(result.message, 'Version 0.3.0 is already released. App changes reach main only through a release branch.');
    assert.equal(alreadyReleasedMessage('0.3.0'), result.message);
  });

  test('Req 2.2: a manual re-run after docs-only pushes rebuilds; app changes since the release fail', () => {
    const base = { branch: 'main', versionPrefix: '0.3.0', releasedTagCommit: 'aaa111', headSha: 'ccc333', changelog };
    assert.equal(checkPublish({ ...base, changedSinceRelease: ['docs/a.md', 'CLAUDE.md'] }).action, 'rebuild');
    assert.equal(checkPublish({ ...base, changedSinceRelease: ['docs/a.md', 'src/x.cs'] }).action, 'fail');
  });

  test('Req 2.2: a re-run on the released commit rebuilds without re-tagging; a new version releases', () => {
    assert.equal(checkPublish({ branch: 'main', versionPrefix: '0.3.0', releasedTagCommit: 'bbb222', headSha: 'bbb222', changelog }).action, 'rebuild');
    assert.equal(checkPublish({ branch: 'main', versionPrefix: '0.3.0', releasedTagCommit: null, headSha: 'bbb222', changelog }).action, 'release');
  });

  test('Req 2.2: publish refuses a branch other than main, and a version with no changelog section', () => {
    assert.match(checkPublish({ branch: 'release/0.3.0', versionPrefix: '0.3.0', releasedTagCommit: null, headSha: 'b', changelog }).message, /only on main/);
    assert.match(checkPublish({ branch: 'main', versionPrefix: '0.4.0', releasedTagCommit: null, headSha: 'b', changelog }).message, /no "## \[0\.4\.0\]" section/);
  });

  test('Req 2.4: the changelog section is the text under ## [version], up to the next ## heading', () => {
    assert.equal(changelogSection(changelog, '0.3.0'), '- Tote wall.\n- Configurator.');
    assert.equal(changelogSection(changelog, '0.2.0'), '- Versions.');
    assert.equal(changelogSection(changelog.replace(/\n/g, '\r\n'), '0.2.0'), '- Versions.');
    assert.equal(changelogSection(changelog, '0.1.0'), null);
    assert.equal(changelogSection(changelog, '0.3'), null); // "## [0.3.0]" is not "## [0.3]"
    assert.equal(changelogSection('## [0.4.0]\n\n## [0.3.0]\n- x\n', '0.4.0'), ''); // empty: callers treat as missing
  });

  test('Req 2.4: the real CHANGELOG.md has sections for 0.2.0 and 0.1.0', () => {
    const real = readFileSync(join(repoRoot(), 'CHANGELOG.md'), 'utf8');
    assert.ok(changelogSection(real, '0.2.0'));
    assert.ok(changelogSection(real, '0.1.0'));
  });

  test('Req 3: the release record status cell', () => {
    assert.equal(releaseRecordStatus(record('Approved')), 'Approved');
    assert.equal(releaseRecordStatus(record('In UAT')), 'In UAT');
    assert.equal(releaseRecordStatus('# nothing'), null);
  });

  const releaseGate = (overrides) =>
    checkGate({
      headBranch: 'release/0.3.0',
      files: ['src/Plans.Api/Program.cs', 'CHANGELOG.md'],
      versionPrefix: '0.3.0',
      tags: ['v0.2.0', 'v0.3.0-rc.1', 'v0.3.0-rc.2'],
      headTags: ['v0.3.0-rc.2'],
      changelog,
      releaseRecord: record('Approved'),
      ...overrides,
    });

  test('AC3: the gate fails for a PR from epic/* that changes src/', () => {
    const result = releaseGate({ headBranch: 'epic/EP-Tote-Wall' });
    assert.equal(result.pass, false);
    assert.deepEqual(result.failures.map((f) => f.name), ['release branch']);
  });

  test('AC3: the gate passes a docs-only PR from any branch', () => {
    const result = releaseGate({ headBranch: 'docs/requirements-review', files: ['docs/requirements/BUILD-ORDER.md', 'CLAUDE.md'] });
    assert.equal(result.pass, true);
    assert.equal(result.docsOnly, true);
  });

  test('AC3: the gate passes an approved, deployed release branch', () => {
    assert.deepEqual(releaseGate({}), { pass: true, docsOnly: false, version: '0.3.0', failures: [] });
  });

  test('AC3: for a release branch the gate reports each unmet condition by name', () => {
    assert.deepEqual(releaseGate({ changelog: '## [0.3.0]\n\n## [0.2.0]\n- x\n' }).failures.map((f) => f.name), ['CHANGELOG']);

    const result = releaseGate({
      versionPrefix: '0.2.0',
      tags: ['v0.3.0', 'v0.3.0-rc.1'],
      headTags: [],
      changelog: '# Changelog\n',
      releaseRecord: record('In UAT'),
    });
    assert.equal(result.pass, false);
    assert.deepEqual(
      result.failures.map((f) => f.name),
      ['VersionPrefix', 'not yet released', 'deployed to UAT', 'CHANGELOG', 'approved'],
    );
    assert.match(result.failures.find((f) => f.name === 'approved').message, /status "In UAT", not Approved/);
  });

  test('AC3: a missing release record is named too', () => {
    const result = releaseGate({ releaseRecord: null });
    assert.deepEqual(result.failures.map((f) => f.name), ['release record']);
    assert.match(result.failures[0].message, /docs\/requirements\/releases\/REL-0\.3\.0\.md does not exist/);
  });

  test('AC3: an rc tag for another version on the head does not count', () => {
    assert.deepEqual(releaseGate({ headTags: ['v0.2.0-rc.4'] }).failures.map((f) => f.name), ['deployed to UAT']);
  });

  // CR-06 (merges deploy to UAT and move board cards). Tests are named CR06_AC<n>.

  test('CR06_AC1: Card lines are read in any case; a PR with none is reported as unlinked', () => {
    const result = cardsFromPrs([
      { number: 101, body: 'Does a thing.\n\nCard: #12\n' },
      { number: 102, body: 'card: #13' },
      { number: 103, body: 'No card here, only #14 in passing.' },
      { number: 104, body: null },
      { number: 105, body: 'Card: #12' }, // the same card twice is one card
    ]);
    assert.deepEqual(result, { cards: [12, 13], unlinked: [103, 104] });
  });

  test('CR06_AC2: the previous rc is the highest earlier rc of the same version, if any', () => {
    const tags = ['v0.3.0-rc.3', 'v0.3.0-rc.4', 'v0.4.0-rc.9', 'v0.3.0'];
    assert.equal(previousRcTag('0.3.0', 4, tags), 'v0.3.0-rc.3');
    assert.equal(previousRcTag('0.3.0', 5, ['v0.3.0-rc.1', 'v0.3.0-rc.3']), 'v0.3.0-rc.3'); // rc.4 never tagged
    assert.equal(previousRcTag('0.3.0', 1, tags), null);
    assert.equal(previousRcTag('0.5.0', 1, tags), null);
  });

  test('CR06_AC2: PR numbers come from squash and merge-commit subjects, once each', () => {
    assert.deepEqual(
      prNumbersFromSubjects(['Add a thing (#21)', 'Merge pull request #22 from r0bduff/x', 'Pushed straight to the branch', 'Add a thing again (#21)']),
      [21, 22],
    );
  });

  test('CR06_AC3: with release/0.3.1 and release/0.4.0 open, a push to 0.3.1 skips with the notice and 0.4.0 deploys', () => {
    const branches = ['release/0.3.1', 'release/0.4.0'];
    assert.deepEqual(checkPush({ branch: 'release/0.3.1', branches }), {
      deploy: false,
      notice: 'release/0.3.1 is open alongside release/0.4.0; use the Deploy to UAT button.',
    });
    assert.equal(checkPush({ branch: 'release/0.4.0', branches }).deploy, true);
    assert.equal(checkPush({ branch: 'release/0.3.0', branches: ['release/0.3.0'] }).deploy, true); // alone
    assert.equal(checkPush({ branch: 'release/0.9.0', branches: ['release/0.9.0', 'release/0.10.0'] }).deploy, false); // 0.10 is newer than 0.9
  });

  test('CR06_AC4: at release time only Release = 0.3.0 items in In UAT move; the rest are listed', () => {
    const item = (number, release, status) => ({ itemId: `PVTI_${number}`, number, release, status });
    const result = splitReleaseItems(
      [
        item(1, '0.3.0', 'In UAT'),
        item(2, '0.3.0', 'In UAT'),
        item(3, '0.3.0', 'In review'), // didn't ship
        item(4, '0.3.0', 'Done'), // a re-run: already finished
        item(5, '0.4.0', 'In UAT'), // another release
        item(6, null, 'In UAT'), // no release
      ],
      '0.3.0',
      { inUat: 'In UAT', done: 'Done' },
    );
    assert.deepEqual(result.move.map((i) => i.number), [1, 2]);
    assert.deepEqual(result.left.map((i) => i.number), [3]);
    assert.deepEqual(result.finished.map((i) => i.number), [4]);
  });

  test('CR06_AC5: the push trigger skips the same docs paths as publish.yml', () => {
    const ignored = (file) => {
      const text = readFileSync(join(repoRoot(), '.github', 'workflows', file), 'utf8');
      return [...text.match(/paths-ignore:[^\n]*\n((?:\s+- '.*'[^\n]*\n)+)/)[1].matchAll(/- '([^']+)'/g)].map((m) => m[1]);
    };
    assert.deepEqual(ignored('deploy-uat.yml'), ignored('publish.yml'));
    assert.match(readFileSync(join(repoRoot(), '.github', 'workflows', 'deploy-uat.yml'), 'utf8'), /push:\s+branches: \['release\/\*\*'\]/);
    assert.equal(isDocsOnly(['docs/requirements/README.md', 'CLAUDE.md']), true); // what paths-ignore skips
  });
});

// ---------------------------------------------------------------------------------------------
// The command line against a real git repository
// ---------------------------------------------------------------------------------------------

const script = join(dirname(fileURLToPath(import.meta.url)), 'release.mjs');

function repoRoot() {
  return join(dirname(fileURLToPath(import.meta.url)), '..', '..');
}

describe('command line in a git repository', () => {
  let repo;
  const env = {
    GIT_AUTHOR_NAME: 'test',
    GIT_AUTHOR_EMAIL: 'test@example.invalid',
    GIT_COMMITTER_NAME: 'test',
    GIT_COMMITTER_EMAIL: 'test@example.invalid',
  };
  const git = (...args) => execFileSync('git', args, { cwd: repo, encoding: 'utf8', env: { ...process.env, ...env } }).trim();
  const write = (path, text) => {
    mkdirSync(dirname(join(repo, path)), { recursive: true });
    writeFileSync(join(repo, path), text);
  };
  const commit = (message) => {
    git('add', '-A');
    git('commit', '-q', '-m', message);
    return git('rev-parse', 'HEAD');
  };
  const run = (command, vars = {}, args = []) => {
    const result = spawnSync(process.execPath, [script, command, ...args], {
      cwd: repo,
      encoding: 'utf8',
      env: { ...process.env, GITHUB_OUTPUT: '', GITHUB_STEP_SUMMARY: '', ...vars },
    });
    return { code: result.status, out: result.stdout, err: result.stderr };
  };

  before(() => {
    repo = mkdtempSync(join(tmpdir(), 'c1x-release-'));
    git('init', '-q', '-b', 'main');
    write('Directory.Build.props', props('0.2.0'));
    write('CHANGELOG.md', changelog);
    write('src/app.txt', 'one');
  });

  after(() => rmSync(repo, { recursive: true, force: true }));

  test('AC5: publish-check fails with the stated message when the tag is on another commit, before any build', () => {
    commit('0.2.0');
    git('tag', '-a', 'v0.2.0', '-m', '0.2.0');
    write('src/app.txt', 'two'); // an app change pushed straight to main, version not bumped
    commit('sneaky change');

    const result = run('publish-check', { BRANCH: 'main' });

    assert.equal(result.code, 1);
    assert.match(result.err, /Version 0\.2\.0 is already released\. App changes reach main only through a release branch\./);
    assert.doesNotMatch(result.out, /action=/); // no output, so the build job never starts
  });

  test('Req 2.2: publish-check on the tagged commit is a rebuild; on a new version it is a release', () => {
    git('checkout', '-q', 'v0.2.0');
    const rerun = run('publish-check', { BRANCH: 'main' });
    assert.match(rerun.out, /action=rebuild/);
    assert.doesNotMatch(rerun.err, /fatal/);
    git('checkout', '-q', 'main');

    write('Directory.Build.props', props('0.3.0'));
    commit('0.3.0');
    const result = run('publish-check', { BRANCH: 'main' });
    assert.equal(result.code, 0);
    assert.match(result.out, /version=0\.3\.0\naction=release/);
    assert.equal(result.err, ''); // v0.3.0 doesn't exist yet: no git error in the log
  });

  test('AC2: deploy-check refuses an epic branch and a mismatched VersionPrefix', () => {
    assert.equal(run('deploy-check', { BRANCH: 'epic/EP-Tote-Wall' }).code, 1);
    const mismatch = run('deploy-check', { BRANCH: 'release/0.4.0' });
    assert.equal(mismatch.code, 1);
    assert.match(mismatch.out, /VersionPrefix in Directory.Build.props is 0\.3\.0/);
    assert.match(run('deploy-check', { BRANCH: 'release/0.3.0' }).out, /version=0\.3\.0/);
  });

  test('AC1 (logic): rc numbering over real tags: rc.1, rc.2 on a new commit, reuse on a re-run', () => {
    const rc = () => run('rc', { VERSION: '0.3.0' }).out;
    assert.match(rc(), /rc_version=0\.3\.0-rc\.1\ntag=v0\.3\.0-rc\.1\ncreate=true/);
    git('tag', '-a', 'v0.3.0-rc.1', '-m', 'rc.1');

    write('src/app.txt', 'three');
    commit('fix');
    assert.match(rc(), /rc_version=0\.3\.0-rc\.2\ntag=v0\.3\.0-rc\.2\ncreate=true/);
    git('tag', '-a', 'v0.3.0-rc.2', '-m', 'rc.2');

    assert.match(rc(), /rc_version=0\.3\.0-rc\.2\ntag=v0\.3\.0-rc\.2\ncreate=false/);
  });

  test('AC3: gate over real diffs and tags', () => {
    const base = git('rev-parse', 'v0.2.0');
    const head = git('rev-parse', 'HEAD');
    const gate = (branch) => run('gate', { HEAD_BRANCH: branch, BASE_SHA: base, HEAD_SHA: head });

    const epic = gate('epic/EP-Tote-Wall');
    assert.equal(epic.code, 1);
    assert.match(epic.out, /\| release branch \|/);

    const unapproved = gate('release/0.3.0');
    assert.equal(unapproved.code, 1);
    assert.match(unapproved.out, /\| release record \|/);

    write('docs/requirements/releases/REL-0.3.0.md', record('Approved'));
    const approvedHead = commit('approve');
    const sinceApproval = run('gate', { HEAD_BRANCH: 'release/0.3.0', BASE_SHA: base, HEAD_SHA: approvedHead });
    assert.equal(sinceApproval.code, 1); // the approval commit itself was never deployed
    assert.match(sinceApproval.out, /\| deployed to UAT \|/);

    git('tag', '-a', 'v0.3.0-rc.3', '-m', 'rc.3');
    const passed = run('gate', { HEAD_BRANCH: 'release/0.3.0', BASE_SHA: base, HEAD_SHA: approvedHead });
    assert.equal(passed.code, 0, passed.out);

    const docsBase = approvedHead;
    write('docs/notes.md', 'notes');
    const docsHead = commit('docs');
    const docs = run('gate', { HEAD_BRANCH: 'docs/notes', BASE_SHA: docsBase, HEAD_SHA: docsHead });
    assert.equal(docs.code, 0);
    assert.match(docs.out, /Docs-only change/);

    // Moving app code into docs/ is not a docs-only change: the old path counts too.
    git('mv', 'src/app.txt', 'docs/app.md');
    const movedHead = commit('move app code into docs');
    const moved = run('gate', { HEAD_BRANCH: 'docs/sneaky', BASE_SHA: docsHead, HEAD_SHA: movedHead });
    assert.equal(moved.code, 1);
    assert.match(moved.out, /\| release branch \|/);
    git('reset', '-q', '--hard', docsHead);
  });

  test('Req 2.4: changelog writes the version section to a file for the GitHub Release', () => {
    const out = join(repo, 'notes.txt');
    assert.equal(run('changelog', {}, ['0.3.0', out]).code, 0);
    assert.equal(readFileSync(out, 'utf8'), '- Tote wall.\n- Configurator.\n');
    assert.equal(run('changelog', {}, ['9.9.9', out]).code, 1);
  });

  test('CR06_AC2: over a real history, only the PRs merged between the two rc tags are selected', () => {
    const merge = (n) => {
      write('src/app.txt', `change ${n}`);
      commit(`Story ${n} (#${n})`);
    };
    merge(10);
    git('tag', '-a', 'v0.5.0-rc.3', '-m', 'rc.3');
    merge(11);
    merge(12);
    write('src/app.txt', 'direct push'); // no PR: nothing to find
    commit('Pushed straight to the branch');
    git('tag', '-a', 'v0.5.0-rc.4', '-m', 'rc.4');
    merge(13);

    assert.deepEqual(prNumbersBetween('v0.5.0-rc.3', 'v0.5.0-rc.4', repo), [11, 12]);
  });

  test('CR06_AC3: push-check lists the open release branches and skips a branch that is not the newest', () => {
    for (const version of ['0.3.1', '0.4.0']) git('update-ref', `refs/remotes/origin/release/${version}`, 'HEAD');

    const old = run('push-check', { BRANCH: 'release/0.3.1' });
    assert.equal(old.code, 0);
    assert.match(old.out, /release\/0\.3\.1 is open alongside release\/0\.4\.0; use the Deploy to UAT button\./);
    assert.match(old.out, /deploy=false/);
    assert.match(run('push-check', { BRANCH: 'release/0.4.0' }).out, /deploy=true/);
  });

  test('CR06 Req 2: the push that creates a release branch does not deploy', () => {
    const created = run('push-check', { BRANCH: 'release/0.4.0', CREATED: 'true' });
    assert.equal(created.code, 0);
    assert.match(created.out, /deploy=false/);
    assert.match(run('push-check', { BRANCH: 'release/0.4.0', CREATED: 'false' }).out, /deploy=true/);
  });

  test('CR06_AC6: with no PROJECT_TOKEN the board commands pass and say the board was not updated', () => {
    for (const command of ['uat-cards', 'release-cards']) {
      const result = run(command, { PROJECT_TOKEN: '', TAG: 'v0.5.0-rc.4', VERSION: '0.5.0' });
      assert.equal(result.code, 0, command);
      assert.match(result.out, /Board not updated: the PROJECT_TOKEN secret is not set\./);
    }
  });

  test('CR06 Req 6: any other board problem also passes, with the reason in the summary', () => {
    // A token is set, but this throwaway repository has no .github/board.json (and no network is needed to find that out).
    const result = run('uat-cards', { PROJECT_TOKEN: 'not-a-real-token', TAG: 'v0.5.0-rc.4', GITHUB_REPOSITORY: 'owner/name' });
    assert.equal(result.code, 0);
    assert.match(result.out, /Board not updated: .*board\.json/);
  });
});
