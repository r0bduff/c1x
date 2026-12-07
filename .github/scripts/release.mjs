#!/usr/bin/env node
// Release logic for the C1X workflows (EP-Release-Pipeline/ST-02).
//
// Every decision the workflows make lives here, as plain functions that the tests in
// release.test.mjs call with fixture inputs (branch names, tags, file contents). The workflows
// only gather facts (git tags, changed files) and act on the answer (tag, build, push). That way
// the rules can be proven locally and in CI, before the workflows themselves can run on `main`.
//
//   deploy-uat.yml   ->  deploy-check, rc
//   publish.yml      ->  publish-check, changelog
//   release-gate.yml ->  gate
//
// Run the tests:  node --test .github/scripts/
// No npm packages: Node's standard library only.

import { execFileSync } from 'node:child_process';
import { appendFileSync, existsSync, readFileSync, writeFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

// ---------------------------------------------------------------------------------------------
// Rules (pure functions: no git, no files, no environment)
// ---------------------------------------------------------------------------------------------

const VERSION = /^\d+\.\d+\.\d+$/;
const RC_TAG = /^v(\d+\.\d+\.\d+)-rc\.(\d+)$/;

/** Paths whose changes never build, tag or deploy (RP-D10): docs/, prototypes/, any *.md. */
export function isDocsPath(path) {
  // Case-sensitive, like publish.yml's paths-ignore ('**/*.md'), so the two always agree.
  return path.startsWith('docs/') || path.startsWith('prototypes/') || path.endsWith('.md');
}

/** True when there is at least one changed file and every one is a docs path. */
export function isDocsOnly(files) {
  const changed = files.filter((f) => f.trim() !== '');
  return changed.length > 0 && changed.every(isDocsPath);
}

/** The `<VersionPrefix>` from Directory.Build.props (RP-D5), or an error if it's missing or not MAJOR.MINOR.PATCH. */
export function readVersionPrefix(propsXml) {
  const matches = [...propsXml.matchAll(/<VersionPrefix>\s*([^<]*?)\s*<\/VersionPrefix>/g)];
  if (matches.length !== 1)
    throw new Error(`Directory.Build.props must contain exactly one <VersionPrefix>; found ${matches.length}.`);
  const version = matches[0][1];
  if (!VERSION.test(version))
    throw new Error(`<VersionPrefix> "${version}" is not a MAJOR.MINOR.PATCH version.`);
  return version;
}

/** `release/0.3.0` (or `refs/heads/release/0.3.0`) -> `0.3.0`; anything else -> null. */
export function releaseBranchVersion(branch) {
  const match = /^(?:refs\/heads\/)?release\/(.+)$/.exec(branch ?? '');
  return match && VERSION.test(match[1]) ? match[1] : null;
}

/** The rc numbers already tagged for `version`, e.g. [1, 2] for v0.3.0-rc.1 and v0.3.0-rc.2. */
export function rcNumbers(version, tags) {
  return tags
    .map((t) => RC_TAG.exec(t.trim()))
    .filter((m) => m && m[1] === version)
    .map((m) => Number(m[2]));
}

/**
 * Deploy to UAT, step 1 (ST-02 Req 1.1): may this branch be deployed? Checked before anything
 * is built. Returns the version and a list of failures (empty = go).
 */
export function checkDeploy({ branch, versionPrefix, tags }) {
  const failures = [];
  const version = releaseBranchVersion(branch);
  if (!version) {
    failures.push(`Branch "${branch}" is not a release branch. Run Deploy to UAT on release/<version>, e.g. release/0.3.0.`);
    return { version: null, failures };
  }
  if (versionPrefix !== version)
    failures.push(`VersionPrefix in Directory.Build.props is ${versionPrefix}, but the branch is release/${version}. Set <VersionPrefix>${version}</VersionPrefix> on the branch.`);
  if (tags.includes(`v${version}`))
    failures.push(`Version ${version} is already released (tag v${version} exists). Plan a new version on a new release branch.`);
  return { version, failures };
}

/**
 * Deploy to UAT, step 3 (ST-02 Req 1.3, RP-D4): the rc number for the head commit. A commit that
 * already has an rc tag for this version keeps it (a re-run). Otherwise the next number: 1 + the
 * highest existing rc (the same as 1 + their count, unless a tag was deleted, when it still
 * can't collide).
 */
export function nextRc({ version, tags, headTags }) {
  const onHead = rcNumbers(version, headTags);
  if (onHead.length > 0) {
    const rc = Math.max(...onHead);
    return { rc, rcVersion: `${version}-rc.${rc}`, tag: `v${version}-rc.${rc}`, create: false };
  }
  const existing = rcNumbers(version, tags);
  const rc = Math.max(0, existing.length, ...existing) + 1;
  return { rc, rcVersion: `${version}-rc.${rc}`, tag: `v${version}-rc.${rc}`, create: true };
}

export const alreadyReleasedMessage = (version) =>
  `Version ${version} is already released. App changes reach main only through a release branch.`;

/**
 * Publish, first step (ST-02 Req 2.2): what to do with a push to main that changed more than docs.
 *  - `release`: v<version> doesn't exist yet: build, push, tag, create the GitHub Release.
 *  - `rebuild`: v<version> is on this commit (a re-run), or on an earlier one with only docs
 *               changed since (a manual re-run after docs pushes): build and push, don't re-tag.
 *  - `fail`:    v<version> is on another commit and app files changed since: the version was
 *               already released; deploy nothing.
 * Also fails when CHANGELOG.md has no section for the version, since the GitHub Release needs it.
 * `changedSinceRelease` lists the files changed between the v<version> commit and the head.
 */
export function checkPublish({ branch, versionPrefix, releasedTagCommit, headSha, changedSinceRelease = [], changelog }) {
  const version = versionPrefix;
  if (branch !== 'main')
    return { action: 'fail', version, message: `Publish runs only on main, not "${branch}".` };
  if (releasedTagCommit && releasedTagCommit !== headSha && !isDocsOnly(changedSinceRelease))
    return { action: 'fail', version, message: alreadyReleasedMessage(version) };
  if (!changelogSection(changelog ?? '', version))
    return { action: 'fail', version, message: `CHANGELOG.md has no "## [${version}]" section for the GitHub Release.` };
  return releasedTagCommit ? { action: 'rebuild', version } : { action: 'release', version };
}

/**
 * The body of CHANGELOG.md's `## [<version>]` section (RP-D12), without its heading, trimmed;
 * null if there is no such section. The section ends at the next `## ` heading. Callers treat an
 * empty section ('') as missing: a release needs notes.
 */
export function changelogSection(changelog, version) {
  const lines = changelog.replace(/\r\n/g, '\n').split('\n');
  const heading = `## [${version}]`;
  const start = lines.findIndex((l) => l.startsWith(heading));
  if (start < 0) return null;
  let end = lines.findIndex((l, i) => i > start && /^## /.test(l));
  if (end < 0) end = lines.length;
  return lines.slice(start + 1, end).join('\n').trim();
}

/** The Status cell of a release record (`| Status | Approved |`), or null. */
export function releaseRecordStatus(markdown) {
  const match = /^\|\s*Status\s*\|\s*([^|]*?)\s*\|/m.exec(markdown ?? '');
  return match ? match[1] : null;
}

/**
 * Release gate (ST-02 Req 3, RP-D9): may this PR merge into main? Passes for a docs-only PR from
 * any branch. Otherwise the head must be release/<version> and every named condition must hold;
 * each one that doesn't is reported by name.
 *
 * `files` are the PR's changed paths; `headTags` the tags on its head commit; `releaseRecord` the
 * text of docs/requirements/releases/REL-<version>.md at the head, or null if it doesn't exist.
 */
export function checkGate({ headBranch, files, versionPrefix, tags, headTags, changelog, releaseRecord }) {
  if (isDocsOnly(files)) return { pass: true, docsOnly: true, version: null, failures: [] };

  const version = releaseBranchVersion(headBranch);
  if (!version)
    return {
      pass: false,
      docsOnly: false,
      version: null,
      failures: [
        {
          name: 'release branch',
          message: `Head branch "${headBranch}" is not release/<version>. App changes reach main only through a release branch that was deployed to UAT and approved.`,
        },
      ],
    };

  const failures = [];
  if (versionPrefix !== version)
    failures.push({ name: 'VersionPrefix', message: `VersionPrefix is ${versionPrefix ?? '(missing)'}, expected ${version}.` });
  if (tags.includes(`v${version}`))
    failures.push({ name: 'not yet released', message: `Tag v${version} already exists: ${version} is already released.` });
  if (rcNumbers(version, headTags).length === 0)
    failures.push({ name: 'deployed to UAT', message: `The head commit has no v${version}-rc.* tag. Run Deploy to UAT on release/${version}, test it, then re-run this check.` });
  if (!changelogSection(changelog ?? '', version))
    failures.push({ name: 'CHANGELOG', message: `CHANGELOG.md has no "## [${version}]" section, or it is empty.` });
  const recordPath = `docs/requirements/releases/REL-${version}.md`;
  if (releaseRecord === null || releaseRecord === undefined)
    failures.push({ name: 'release record', message: `${recordPath} does not exist.` });
  else {
    const status = releaseRecordStatus(releaseRecord);
    if (!/^Approved\b/.test(status ?? ''))
      failures.push({ name: 'approved', message: `${recordPath} has status "${status ?? '(none)'}", not Approved.` });
  }
  return { pass: failures.length === 0, docsOnly: false, version, failures };
}

// ---------------------------------------------------------------------------------------------
// Command line (used by the workflows): gathers facts from git and files, prints the answer,
// writes step outputs and the job summary. Exit code 1 = the check failed.
// ---------------------------------------------------------------------------------------------

function git(...args) {
  return execFileSync('git', args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] }).trim();
}

function lines(text) {
  return text.split('\n').map((l) => l.trim()).filter((l) => l !== '');
}

const allTags = () => lines(git('tag', '--list', 'v*'));
const tagsOn = (commit) => lines(git('tag', '--points-at', commit));
const readIfExists = (path) => (existsSync(path) ? readFileSync(path, 'utf8') : null);
const versionPrefixHere = () => readVersionPrefix(readFileSync('Directory.Build.props', 'utf8'));

/** The commit a tag points at, or null if the tag doesn't exist (quietly: no git error in the log). */
function tagCommit(tag) {
  try {
    return git('rev-parse', '--verify', '--quiet', `refs/tags/${tag}^{commit}`) || null;
  } catch {
    return null;
  }
}

/** Changed paths between two commits. --no-renames lists a moved file's old path too, so moving
 *  app code into docs/ can't pass as a docs-only change. */
const changedFiles = (from, to) => lines(git('diff', '--name-only', '--no-renames', `${from}...${to}`));

function output(values) {
  for (const [key, value] of Object.entries(values)) {
    console.log(`${key}=${value}`);
    if (process.env.GITHUB_OUTPUT) appendFileSync(process.env.GITHUB_OUTPUT, `${key}=${value}\n`);
  }
}

function summary(markdown) {
  console.log(markdown);
  if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, `${markdown}\n`);
}

function required(name) {
  const value = process.env[name];
  if (!value) throw new Error(`Environment variable ${name} is not set.`);
  return value;
}

const commands = {
  /** env BRANCH. Outputs version. */
  'deploy-check'() {
    const result = checkDeploy({ branch: required('BRANCH'), versionPrefix: versionPrefixHere(), tags: allTags() });
    if (result.failures.length > 0) {
      summary(['### Deploy to UAT refused', '', ...result.failures.map((f) => `- ${f}`)].join('\n'));
      return 1;
    }
    output({ version: result.version });
    return 0;
  },

  /** env VERSION. Outputs rc_version, tag, create (true/false) for HEAD. */
  rc() {
    const result = nextRc({ version: required('VERSION'), tags: allTags(), headTags: tagsOn('HEAD') });
    output({ rc_version: result.rcVersion, tag: result.tag, create: String(result.create) });
    return 0;
  },

  /** env BRANCH. Outputs version and action (release | rebuild); fails with the message otherwise. */
  'publish-check'() {
    const versionPrefix = versionPrefixHere();
    const released = tagCommit(`v${versionPrefix}`);
    const result = checkPublish({
      branch: required('BRANCH'),
      versionPrefix,
      releasedTagCommit: released,
      headSha: git('rev-parse', 'HEAD'),
      changedSinceRelease: released ? changedFiles(released, 'HEAD') : [],
      changelog: readIfExists('CHANGELOG.md'),
    });
    if (result.action === 'fail') {
      summary(`### Publish refused\n\n${result.message}`);
      console.error(result.message);
      return 1;
    }
    output({ version: result.version, action: result.action });
    return 0;
  },

  /** args: <version> <out-file>. Writes that version's CHANGELOG.md section to out-file. */
  changelog(version, outFile) {
    const section = changelogSection(readFileSync('CHANGELOG.md', 'utf8'), version);
    if (!section) {
      console.error(`CHANGELOG.md has no "## [${version}]" section.`);
      return 1;
    }
    writeFileSync(outFile, `${section}\n`);
    return 0;
  },

  /** env HEAD_BRANCH, BASE_SHA, HEAD_SHA (the PR head must be checked out). */
  gate() {
    const head = required('HEAD_SHA');
    const files = changedFiles(required('BASE_SHA'), head);
    const headBranch = required('HEAD_BRANCH');
    const version = releaseBranchVersion(headBranch);
    let versionPrefix = null;
    try {
      versionPrefix = versionPrefixHere();
    } catch {
      // reported as a VersionPrefix failure below
    }
    const result = checkGate({
      headBranch,
      files,
      versionPrefix,
      tags: allTags(),
      headTags: tagsOn(head),
      changelog: readIfExists('CHANGELOG.md'),
      releaseRecord: version ? readIfExists(`docs/requirements/releases/REL-${version}.md`) : null,
    });

    if (result.docsOnly) summary('### Release gate: passed\n\nDocs-only change (docs/, prototypes/, *.md): no release needed.');
    else if (result.pass) summary(`### Release gate: passed\n\nrelease/${result.version} was deployed to UAT, is approved and has its changelog.`);
    else
      summary(
        [
          '### Release gate: failed',
          '',
          '| Condition | Problem |',
          '|---|---|',
          ...result.failures.map((f) => `| ${f.name} | ${f.message.replace(/\|/g, '\\|')} |`),
        ].join('\n'),
      );
    return result.pass ? 0 : 1;
  },
};

if (import.meta.url === pathToFileURL(process.argv[1] ?? '').href) {
  const [name, ...args] = process.argv.slice(2);
  const command = commands[name];
  if (!command) {
    console.error(`Usage: node .github/scripts/release.mjs <${Object.keys(commands).join(' | ')}>`);
    process.exit(2);
  }
  try {
    process.exit(command(...args));
  } catch (error) {
    console.error(error.message);
    process.exit(1);
  }
}
