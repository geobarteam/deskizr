// OwnerGrants slice 1 (kit 3.16.0): the guard with the owner's standing grants, installed by a copy of the kit into a
// temporary project with a git repository (and a local bare repository as origin), fed tool calls on stdin the way
// Claude Code does. A file of its own: tests/guard.test.mjs is pinned by its hash (tests/lean.test.mjs, GUARD_TESTS_253).

import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { after, before, describe, test } from 'node:test';
import { cleanup, install, kitCopy, project } from './helpers.mjs';

const GUARD = '.claude/hooks/guard.mjs';
const git = (dir, args) => execFileSync('git', ['-c', 'user.name=kit', '-c', 'user.email=kit@example.org', ...args], { cwd: dir, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });

/** A project at level 2 with its config (plus extra keys) and a git repository on the given branch, and optionally an origin. */
function guardProject(kit, { branch = 'feature/x', protectedBranches = ['main'], extra = {}, origin = null } = {}) {
  const dir = project();
  const run = install(kit, 'apply', dir, '--level', '2');
  assert.equal(run.status, 0, run.output);
  const config = { specsDir: '_specs', protectedBranches, allowOnProtected: ['_specs/', '.claude/', 'CLAUDE.md'], verify: { shell: null, failPattern: null, commands: [] }, ...extra };
  writeFileSync(join(dir, '.claude/spec-driven.json'), JSON.stringify(config, null, 2));
  git(dir, ['init', '-q', '-b', branch]);
  git(dir, ['commit', '-q', '--allow-empty', '-m', 'init']);
  if (origin) bareOrigin(dir, origin);
  return dir;
}

/** A local bare repository as the project's origin (git only, no network), holding the given branches. */
function bareOrigin(dir, { branches = [] } = {}) {
  const bare = project();
  git(bare, ['init', '-q', '--bare']);
  git(dir, ['remote', 'add', 'origin', bare]);
  for (const name of branches) git(dir, ['push', '-q', 'origin', `HEAD:refs/heads/${name}`]);
  return bare;
}

/** Runs the installed guard with a tool call on stdin, attended (no ZYGGY_JOB) or as a job. */
function guard(dir, input, { job = false } = {}) {
  const env = { ...process.env };
  delete env.ZYGGY_JOB;
  if (job) env.ZYGGY_JOB = '01TESTJOB';
  const run = spawnSync(process.execPath, [join(dir, GUARD)], { input: JSON.stringify(input), encoding: 'utf8', env });
  let decision = null;
  if (run.stdout.trim()) decision = JSON.parse(run.stdout).hookSpecificOutput?.permissionDecision ?? null;
  return { status: run.status, stdout: run.stdout, stderr: run.stderr, decision };
}

const bash = (command) => ({ tool_name: 'Bash', tool_input: { command } });
const pwsh = (command) => ({ tool_name: 'PowerShell', tool_input: { command } });

const CONFIG_FILE = '.claude/spec-driven.json';
const modes = [{ job: false }, { job: true }];
const silent = (run, what) => {
  assert.equal(run.status, 0, `${what}: ${run.stderr}`);
  assert.equal(run.stdout.trim(), '', `${what} was not passed silently: ${run.stdout}`);
};

describe('OwnerGrants AC-1: without a grant every commit and push verdict is today\'s', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  for (const [label, ownerGrants] of [
    ['all false', { commit: false, push: false, mergeByPullRequest: false }],
    ['not the literal true', { commit: 'true', push: 1, mergeByPullRequest: 'yes' }],
  ]) {
    test(`AC-1: ownerGrants ${label}: commit and push asked attended, passed in a job, blocked on main`, () => {
      const feature = guardProject(kit, { branch: 'port/x', extra: { ownerGrants } });
      for (const command of ['git commit -m x', 'git push origin port/x', 'git commit -m x && git push']) {
        const attended = guard(feature, bash(command));
        assert.equal(attended.status, 0, attended.stderr);
        assert.equal(attended.decision, 'ask', `${command}: ${attended.stdout}`);
        silent(guard(feature, bash(command), { job: true }), `${command} in a job`);
      }
      const main = guardProject(kit, { branch: 'main', extra: { ownerGrants } });
      for (const mode of modes) {
        const run = guard(main, bash('git commit -m x'), mode);
        assert.equal(run.status, 2, `commit on main not refused (job: ${mode.job})`);
      }
    });
  }
});

describe('OwnerGrants AC-2: with commit and push granted, a commit and a push of the working branch pass without a prompt', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('AC-2: commit and push granted: commit, push and both chained pass silently, Bash and PowerShell', () => {
    const dir = guardProject(kit, { branch: 'port/x', extra: { ownerGrants: { commit: true, push: true, mergeByPullRequest: false } }, origin: { branches: ['main'] } });
    for (const command of ['git commit -m x', 'git push origin port/x', 'git commit -m x && git push', 'git push']) {
      silent(guard(dir, bash(command)), `Bash: ${command}`);
      silent(guard(dir, pwsh(command.replace('&&', ';'))), `PowerShell: ${command}`);
    }
  });

  test('AC-2: only commit granted: a commit passes, a commit chained with a push is asked once, with the push reason', () => {
    const dir = guardProject(kit, { branch: 'port/x', extra: { ownerGrants: { commit: true } } });
    silent(guard(dir, bash('git commit -m x')), 'commit');
    const chained = guard(dir, bash('git commit -m x && git push'));
    assert.equal(chained.status, 0, chained.stderr);
    assert.equal(chained.decision, 'ask', chained.stdout);
    assert.match(chained.stdout, /git push publishes the branch/);
  });
});

describe('OwnerGrants AC-3: what is blocked today stays blocked with every grant', () => {
  let kit;
  let feature;
  let main;
  before(() => {
    kit = kitCopy();
    const ownerGrants = { commit: true, push: true, mergeByPullRequest: true };
    feature = guardProject(kit, { branch: 'port/x', extra: { ownerGrants }, origin: { branches: ['main'] } });
    main = guardProject(kit, { branch: 'main', extra: { ownerGrants }, origin: { branches: ['main'] } });
  });
  after(cleanup);

  for (const command of ['git push origin main', 'git push origin HEAD:main', 'git push -f origin port/x', 'git push --force-with-lease', 'git push origin --delete port/x', 'git push origin :port/x', 'git tag -d v1']) {
    for (const mode of modes) {
      test(`AC-3: ${command} (job: ${mode.job}) -> blocked`, () => {
        const run = guard(feature, bash(command), mode);
        assert.equal(run.status, 2, `${command}: ${run.stdout}${run.stderr}`);
      });
    }
  }

  for (const mode of modes) {
    test(`AC-3: git commit on main (job: ${mode.job}) -> blocked`, () => {
      const run = guard(main, bash('git commit -m x'), mode);
      assert.equal(run.status, 2, run.stdout);
      assert.match(run.stderr, /protected branch/);
    });
  }
});

describe('OwnerGrants AC-4: the base branch of the config is protected', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  for (const mode of modes) {
    test(`AC-4: baseBranch trunk, not in protectedBranches: a commit on trunk is blocked (job: ${mode.job})`, () => {
      const dir = guardProject(kit, { branch: 'trunk', protectedBranches: ['main'], extra: { baseBranch: 'trunk', ownerGrants: { commit: true, push: true } } });
      const run = guard(dir, bash('git commit -m x'), mode);
      assert.equal(run.status, 2, run.stdout);
      assert.match(run.stderr, /"trunk" is a protected branch/);
    });
  }
});

describe('OwnerGrants AC-5: the grants in .claude/spec-driven.json are never changed by Claude', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const GRANTS_MESSAGE = /ownerGrants in \.claude\/spec-driven\.json are the owner's standing permission and are never changed by Claude/;
  const editOf = (dir, old_string, new_string, replace_all) => ({ tool_name: 'Edit', tool_input: { file_path: join(dir, CONFIG_FILE), old_string, new_string, ...(replace_all ? { replace_all: true } : {}) } });
  const writeOf = (dir, content) => ({ tool_name: 'Write', tool_input: { file_path: join(dir, CONFIG_FILE), content } });
  const configOf = (dir) => JSON.parse(readFileSync(join(dir, CONFIG_FILE), 'utf8'));

  for (const branch of ['feature/x', 'main']) {
    for (const mode of modes) {
      test(`AC-5: on ${branch} (job: ${mode.job}): a change of the grants or invalid JSON is blocked; other keys pass`, () => {
        const dir = guardProject(kit, { branch, extra: { ownerGrants: { commit: true, push: false, mergeByPullRequest: false } } });
        const blocked = [
          ['turning a grant on', editOf(dir, '"push": false', '"push": true')],
          ['turning a grant off', editOf(dir, '"commit": true', '"commit": false')],
          ['turning every false grant on (replace_all)', editOf(dir, 'false', 'true', true)],
          ['removing ownerGrants by a Write', writeOf(dir, JSON.stringify({ ...configOf(dir), ownerGrants: undefined }, null, 2))],
          ['a Write that grants merge', writeOf(dir, JSON.stringify({ ...configOf(dir), ownerGrants: { commit: true, push: false, mergeByPullRequest: true } }, null, 2))],
          ['an agent turning a grant on', { ...editOf(dir, '"push": false', '"push": true'), agent_type: 'general-purpose' }],
        ];
        for (const [what, input] of blocked) {
          const run = guard(dir, input, mode);
          assert.equal(run.status, 2, `${what} not blocked: ${run.stdout}`);
          assert.match(run.stderr, GRANTS_MESSAGE, what);
        }
        const invalid = guard(dir, editOf(dir, '"specsDir": "_specs",', '"specsDir": "_specs"'), mode);
        assert.equal(invalid.status, 2, `invalid JSON not blocked: ${invalid.stdout}`);
        assert.match(invalid.stderr, /the edit would leave \.claude\/spec-driven\.json invalid JSON; the guard reads it\. Write valid JSON\./);

        silent(guard(dir, editOf(dir, '"commands": []', '"commands": ["node --test"]'), mode), 'an Edit of verify.commands');
        silent(guard(dir, writeOf(dir, JSON.stringify({ ...configOf(dir), verify: { shell: null, failPattern: null, commands: ['npm test'] } }, null, 2)), mode), 'a Write that keeps the grants');
      });
    }
  }

  test('AC-5: a config without ownerGrants: a Write that adds them all false passes, one that adds a true grant is blocked', () => {
    const dir = guardProject(kit);
    const base = configOf(dir);
    silent(guard(dir, writeOf(dir, JSON.stringify({ ...base, ownerGrants: { commit: false, push: false, mergeByPullRequest: false } }, null, 2))), 'all false added');
    const run = guard(dir, writeOf(dir, JSON.stringify({ ...base, ownerGrants: { commit: true } }, null, 2)));
    assert.equal(run.status, 2, run.stdout);
    assert.match(run.stderr, GRANTS_MESSAGE);
  });
});
