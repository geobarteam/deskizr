// DevBranchFlow slice 1 (kit 3.29.0): the owner's branch flow of 2026-12-11. `dev` is the working branch: commit, push
// and merge there without a pull request and without a prompt; its history is never rewritten nor the branch deleted;
// the main line changes only through a pull request from `dev`. The guard is installed by a copy of the kit into a
// temporary project with a git repository, and fed tool calls on stdin the way Claude Code does.

import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { after, before, describe, test } from 'node:test';
import { cleanup, install, KIT, kitCopy, project } from './helpers.mjs';

const GUARD = '.claude/hooks/guard.mjs';
const git = (dir, args) => execFileSync('git', ['-c', 'user.name=kit', '-c', 'user.email=kit@example.org', ...args], { cwd: dir, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });

/**
 * A project at level 2 with its config (plus extra keys) and a git repository whose first branch is `first` (main by
 * default), with the other branches made from it, checked out on `branch`; optionally with a bare origin holding some.
 */
function flowProject(kit, { branch = 'dev', first = 'main', others = ['dev', 'feature/x'], protectedBranches = ['main'], extra = {}, origin = null } = {}) {
  const dir = project();
  const run = install(kit, 'apply', dir, '--level', '2');
  assert.equal(run.status, 0, run.output);
  const config = { specsDir: '_specs', protectedBranches, allowOnProtected: ['_specs/', '.claude/', 'CLAUDE.md'], verify: { shell: null, failPattern: null, commands: [] }, ...extra };
  writeFileSync(join(dir, '.claude/spec-driven.json'), JSON.stringify(config, null, 2));
  git(dir, ['init', '-q', '-b', first]);
  git(dir, ['commit', '-q', '--allow-empty', '-m', 'init']);
  for (const name of others) if (name !== first) git(dir, ['branch', name]);
  if (origin) {
    const bare = project();
    git(bare, ['init', '-q', '--bare']);
    git(dir, ['remote', 'add', 'origin', bare]);
    for (const name of origin) git(dir, ['push', '-q', 'origin', `${first}:refs/heads/${name}`]);
    git(dir, ['fetch', '-q', 'origin']);
  }
  if (branch !== first) git(dir, ['switch', '-q', branch]);
  return dir;
}

function guard(dir, input, { job = false } = {}) {
  const env = { ...process.env };
  delete env.ZYGGY_JOB;
  if (job) env.ZYGGY_JOB = '01TESTJOB';
  const run = spawnSync(process.execPath, [join(dir, GUARD)], { input: JSON.stringify(input), encoding: 'utf8', env, cwd: dir });
  return { status: run.status, stdout: run.stdout, stderr: run.stderr };
}

const bash = (command) => ({ tool_name: 'Bash', tool_input: { command } });
const modes = [{ job: false }, { job: true }];
const silent = (run, what) => {
  assert.equal(run.status, 0, `${what}: ${run.stderr}`);
  assert.equal(run.stdout.trim(), '', `${what} was not passed silently: ${run.stdout}`);
};
const refused = (run, what, pattern) => {
  assert.equal(run.status, 2, `${what} not refused: ${run.stdout}${run.stderr}`);
  if (pattern) assert.match(run.stderr, pattern, what);
};

describe('DevBranchFlow AC-1: on dev, commit, push and merge pass without a prompt, attended and in a job', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('AC-1: on dev (main exists) git commit, git push, git push origin dev, a merge, and creating dev pass silently', () => {
    const dir = flowProject(kit);
    for (const mode of modes) {
      for (const command of [
        'git commit -m "feat: x"',
        'git push',
        'git push origin dev',
        'git push -u origin dev',
        'git push origin HEAD',
        'git merge --no-ff feature/x -m "Merge feature/x"',
        'git merge feature/x && git push origin dev',
        'git switch -c dev origin/main',
      ]) silent(guard(dir, bash(command), mode), `${command} (job: ${mode.job})`);
    }
  });

  test('AC-1: from a feature branch, a push that names dev passes; a push of the feature branch too', () => {
    const dir = flowProject(kit, { branch: 'feature/x' });
    for (const command of ['git push origin feature/x:dev', 'git push origin HEAD:refs/heads/dev']) {
      silent(guard(dir, bash(command), { job: true }), command);
      silent(guard(dir, bash(command)), `${command} attended`);
    }
  });

  test('AC-1: main known only on origin (a fresh clone of dev) still makes dev the working branch', () => {
    const dir = flowProject(kit, { first: 'dev', others: [], origin: ['main', 'dev'] });
    silent(guard(dir, bash('git commit -m "x"'), { job: true }), 'commit on dev with origin/main');
  });
});

describe('DevBranchFlow AC-2: on dev, a force-push, a deletion and a rewrite of history are refused', () => {
  let kit;
  let dir;
  before(() => { kit = kitCopy(); dir = flowProject(kit); });
  after(cleanup);

  for (const command of [
    'git push --force origin dev',
    'git push -f',
    'git push --force-with-lease origin dev',
    'git push origin +dev',
    'git push origin --delete dev',
    'git push origin :dev',
    'git commit --amend -m "x"',
    'git commit --amend --no-edit',
    'git rebase main',
    'git rebase -i HEAD~3',
    'git reset --hard origin/dev',
    'git reset --soft HEAD~1',
    'git reset HEAD~1',
    'git reset ORIG_HEAD',
    'git reset 1a2b3c4d',
    'git filter-branch --tree-filter true HEAD',
    'git filter-repo --path x',
    'git branch -D dev',
    'git branch -d dev',
    'git branch --delete dev',
    'git branch -m dev old-dev',
    'git branch -f dev main',
    'git switch -C dev origin/main',
    'git checkout -B dev origin/main',
  ]) {
    test(`AC-2: on dev, "${command}" is refused attended and in a job`, () => {
      for (const mode of modes) refused(guard(dir, bash(command), mode), `${command} (job: ${mode.job})`);
    });
  }

  test('AC-2: from a feature branch, deleting, renaming or force-moving dev is refused', () => {
    const feature = flowProject(kit, { branch: 'feature/x' });
    for (const command of ['git branch -D dev', 'git branch -M dev x', 'git branch --force dev HEAD', 'git switch -C dev', 'git checkout -B dev', 'git push origin --delete dev']) {
      refused(guard(feature, bash(command), { job: true }), command);
    }
  });

  test('AC-2: on dev, unstaging a file, aborting a rebase and an ordinary branch operation pass', () => {
    for (const command of ['git reset', 'git reset README.md', 'git reset HEAD README.md', 'git reset -- README.md', 'git rebase --abort', 'git branch -d feature/x', 'git switch -c feature/y']) {
      silent(guard(dir, bash(command), { job: true }), command);
    }
  });
});

describe('DevBranchFlow AC-3: the main line stays protected; it changes only through a pull request', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  for (const branch of ['main', 'master', 'release/1.0']) {
    test(`AC-3: on ${branch}, git commit and git push are refused attended and in a job`, () => {
      const dir = flowProject(kit, { branch, others: ['dev', 'master', 'release/1.0'] });
      for (const mode of modes) {
        for (const command of ['git commit -m "x"', 'git push', 'git push origin HEAD']) refused(guard(dir, bash(command), mode), `${command} on ${branch}`, /protected branch/);
      }
    });
  }

  test('AC-3: from dev, a push that names the main line is refused; opening the pull request is not judged', () => {
    const dir = flowProject(kit);
    for (const command of ['git push origin dev:main', 'git push origin HEAD:refs/heads/main', 'git push origin main']) refused(guard(dir, bash(command), { job: true }), command, /protected branch/);
    silent(guard(dir, bash('gh pr create --base main --head dev --title "Release 1.2" --body "x"'), { job: true }), 'gh pr create');
  });

  test('AC-3: a baseBranch of the project (trunk) stays protected', () => {
    const dir = flowProject(kit, { branch: 'trunk', first: 'trunk', others: ['dev'], extra: { baseBranch: 'trunk' } });
    refused(guard(dir, bash('git commit -m "x"'), { job: true }), 'commit on trunk', /protected branch/);
  });
});

describe('DevBranchFlow AC-4: dev stays protected where it is the main line, and nothing is loosened silently', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('AC-4: with baseBranch dev, dev is the main line: commit and push are refused and the refusal says why', () => {
    const dir = flowProject(kit, { extra: { baseBranch: 'dev' } });
    for (const mode of modes) refused(guard(dir, bash('git commit -m "x"'), mode), 'commit on dev as base', /protected branch[\s\S]*main line/);
  });

  test("AC-4: with dev in the project's own protectedBranches, dev stays protected", () => {
    const dir = flowProject(kit, { protectedBranches: ['main', 'dev'] });
    refused(guard(dir, bash('git push origin dev'), { job: true }), 'push on listed dev', /protected branch/);
    refused(guard(dir, { tool_name: 'Write', tool_input: { file_path: join(dir, 'src/app.js'), content: 'x' } }, { job: true }), 'edit on listed dev', /protected branch/);
  });

  test('AC-4: without a main line (no baseBranch, main or master, locally or on origin), dev is the main line and stays protected', () => {
    const dir = flowProject(kit, { first: 'dev', others: ['feature/x'] });
    for (const mode of modes) refused(guard(dir, bash('git commit -m "x"'), mode), 'commit on dev without a main line', /main line/);
    const feature = flowProject(kit, { branch: 'feature/x', first: 'dev', others: ['feature/x'] });
    refused(guard(feature, bash('git push origin feature/x:dev'), { job: true }), 'push naming dev without a main line', /protected branch/);
  });

  test('AC-4: workingBranch develop moves the flow to develop; dev stays protected as before', () => {
    const dir = flowProject(kit, { branch: 'develop', others: ['dev', 'develop'], extra: { workingBranch: 'develop' } });
    silent(guard(dir, bash('git commit -m "x"'), { job: true }), 'commit on develop');
    refused(guard(dir, bash('git commit --amend --no-edit'), { job: true }), 'amend on develop');
    const onDev = flowProject(kit, { branch: 'dev', others: ['dev', 'develop'], extra: { workingBranch: 'develop' } });
    refused(guard(onDev, bash('git commit -m "x"'), { job: true }), 'commit on dev with workingBranch develop', /protected branch/);
  });
});

describe('DevBranchFlow AC-5: the kit\'s texts describe one branch flow', () => {
  const read = (rel) => readFileSync(join(KIT, rel), 'utf8');
  const flat = (rel) => read(rel).replace(/\s+/g, ' ');

  test('AC-5: the rules say dev is the working branch, made from the main line, feature branches optional with a title, merged by Claude, dev to main by pull request', () => {
    const rules = flat('.claude/rules/spec-driven.md');
    for (const term of [
      /`dev`[^.]*working branch/i,
      /does not exist[^.]*created from the up-to-date main line/i,
      /feature branch[^.]*optional/i,
      /title[^.]*never only a job id/i,
      /merge[sd]? [^.]*into `dev`[^.]*without a pull request/i,
      /`dev`[^.]*main line[^.]*only through a pull request/i,
      /release[sd]? [^.]*from the main line/i,
    ]) assert.match(rules, term, `the rules do not say ${term}`);
    assert.doesNotMatch(rules, /always `main`, `master`, `dev` and `release\/\*`/, 'the rules still list dev as always protected');
  });

  test('AC-5: setup, new-feature, bugfix, the project-settings template, the config template, the porting rule and the README follow the flow', () => {
    assert.match(flat('.claude/skills/setup/SKILL.md'), /`workingBranch`/, 'setup does not write workingBranch');
    assert.match(flat('.claude/skills/new-feature/SKILL.md'), /into `dev`[^.]*pull request/i, 'new-feature does not merge into dev');
    assert.match(flat('.claude/skills/bugfix/SKILL.md'), /`dev`/, 'bugfix does not name dev');
    assert.match(flat('.claude/templates/project-settings.md'), /\*\*Working branch\*\*/, 'the template has no Working branch value');
    assert.equal(JSON.parse(read('.claude/templates/spec-driven.json')).workingBranch, 'dev', 'the config template has no workingBranch dev');
    assert.match(flat('packs/porting/rules/porting.md'), /merged into `dev`/i, 'the porting rule does not merge into dev');
    const readme = flat('README.md');
    assert.match(readme, /working branch/i, 'the README does not name the working branch');
    assert.doesNotMatch(readme, /always `main`, `master`, `dev`, `release\/\*`/, 'the README still lists dev as always protected');
  });
});
