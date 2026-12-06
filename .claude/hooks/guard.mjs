#!/usr/bin/env node
// PreToolUse hook of the spec-driven kit, installed as <project>/.claude/hooks/guard.mjs. Reads the
// hook input on stdin; exit 2 blocks the tool call and shows the reason to Claude; a JSON decision
// on stdout asks the user for a confirmation. Does nothing until .claude/spec-driven.json exists.
//
// Guards:
//   1. No source edits on a protected branch (Claude's own files are allowed), and no spec files
//      there either: every spec is written on a branch of its own.
//   2. No slice file (_specs/<Feature>/slice-<n>.md, written by builds before kit 2.6.0) while the
//      Verification Commands fail.
//   3. No git command that changes files, history or branches inside the review agents; the
//      read-only review agents write nothing but their report under artifacts/.
//   4. git commit and git push: refused on a protected branch (the project's list, and always
//      main, master, dev and release/*); a force-push and a tag deletion are refused always;
//      otherwise the user is asked in an attended session, and an unattended job (ZYGGY_JOB set,
//      nobody there to answer) passes them on to the job's own permissions.
//   5. The read-only folders (readOnlyDirs: the original of a port): no Edit, Write or NotebookEdit of a file under
//      one, from any session or agent, on any branch; a git command that reaches one passes only with a reading
//      subcommand. Checked before every other verdict. Paths are compared in their real form (links followed); letter
//      case is ignored on Windows only. A shell command that writes there otherwise cannot be seen by a hook.
//
// With a process in the config (a process pack such as porting), every message that cites a rule file cites the
// process's rule and names its unit of work; without one, a project without the spec-driven rules file is cited none.

import { execFileSync } from 'node:child_process';
import { existsSync, readFileSync, realpathSync } from 'node:fs';
import { basename, dirname, isAbsolute, join, relative, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { loadConfig, projectRoot, readState, runVerify, treeFingerprint, writeState } from './verify.mjs';

const REVIEW_AGENTS = ['spec-critic', 'spec-reviewer'];
/** Review agents that change no file but their report. */
const REPORT_ONLY_AGENTS = ['spec-critic', 'spec-reviewer'];
/** The report channel of the review agents: one file per report, ignored by git. */
const REPORT_FILE = /^artifacts\/[^/]+-report\.md$/;
/** Branches on which commit and push are refused whatever the project's list says. */
export const ALWAYS_PROTECTED = ['main', 'master', 'dev', 'release/*'];
const MUTATING_GIT =
  /\bgit\b[^|;&\n]*?\s(commit|push|add|rm|mv|reset|checkout|switch|restore|stash|clean|merge|rebase|cherry-pick|revert|apply|am|tag)\b/;
/** Global git options that take a value as the next token (git -C <path> commit ...). */
const GIT_OPTIONS_WITH_VALUE = new Set(['-C', '-c', '--git-dir', '--work-tree', '--namespace', '--exec-path', '--super-prefix', '--config-env']);
const SHORT_FLAG = (letter) => new RegExp(`^-[a-zA-Z]*${letter}[a-zA-Z]*$`);
/** The git subcommands that only read: the only ones that pass on a read-only folder. */
const READING_GIT = new Set(['log', 'show', 'status', 'diff', 'rev-parse', 'rev-list', 'ls-files', 'ls-tree', 'cat-file', 'blame', 'grep', 'describe']);
/** Shell commands that change the session's folder for the rest of the command. */
const CHANGE_DIR = /^(cd|pushd|set-location|sl|chdir)$/i;
/** The rules file the spec-driven workflow installs at level 3. */
const RULES_FILE = '.claude/rules/spec-driven.md';
const HOW_TO_BRANCH = '(git fetch, then git switch -c <branch> origin/<base>)';

const SPEC_DRIVEN_WORDING = {
  protectedGit: (subcommand) => `Create or switch to the spec's branch as ${RULES_FILE} § One branch per spec says, then ${subcommand} there.`,
  commit: `git commit is the user's acceptance of the work; the user confirms it (${RULES_FILE} § Commit and push).`,
  push: `git push publishes the branch; the user confirms it (${RULES_FILE} § Commit and push).`,
  howToBranch: `Switch to the branch named in the spec's Status, or create one as ${RULES_FILE} § One branch per spec says ${HOW_TO_BRANCH}, then continue there.`,
  specOwnBranch: true,
};

/**
 * The guard's words for the project (BR-16): with a process, its rule file and its unit of work, never the spec;
 * without one, today's texts when the spec-driven rules file is installed, and no rule file cited when it is not.
 */
export function wordingFor(root, config) {
  const proc = config?.process;
  if (proc?.rule) {
    const rule = `.claude/rules/${proc.rule}.md`;
    const unit = proc.unit || 'unit of work';
    return {
      protectedGit: (subcommand) => `Create or switch to the ${unit}'s branch as ${rule} says, then ${subcommand} there.`,
      commit: `git commit is the user's acceptance of the work; the user confirms it (${rule}).`,
      push: `git push publishes the branch; the user confirms it (${rule}).`,
      howToBranch: `Create or switch to the ${unit}'s branch as ${rule} says ${HOW_TO_BRANCH}, then continue there.`,
      specOwnBranch: false,
    };
  }
  if (existsSync(join(root, RULES_FILE))) return SPEC_DRIVEN_WORDING;
  return {
    protectedGit: (subcommand) => `Create or switch to a branch of its own ${HOW_TO_BRANCH}, then ${subcommand} there.`,
    commit: 'git commit is the user\'s acceptance of the work; the user confirms it.',
    push: 'git push publishes the branch; the user confirms it.',
    howToBranch: `Create or switch to a branch of its own ${HOW_TO_BRANCH}, then continue there.`,
    specOwnBranch: true,
  };
}

const CASELESS = process.platform === 'win32';
const slashes = (path) => String(path).split('\\').join('/');

/**
 * The real form of a path (BR-14): absolute (a relative one from base), either slash and `..` resolved, every link and
 * junction followed through its nearest existing parent; in lower case on Windows, where letter case does not count.
 */
export function realForm(path, base) {
  const resolved = resolve(base, slashes(path));
  let current = resolved;
  const rest = [];
  while (!existsSync(current)) {
    const parent = dirname(current);
    if (parent === current) break;
    rest.unshift(basename(current));
    current = parent;
  }
  let real = resolved;
  if (existsSync(current)) {
    try {
      real = join(realpathSync.native(current), ...rest);
    } catch {
      real = resolved;
    }
  }
  return CASELESS ? real.toLowerCase() : real;
}

/** The read-only folders of the config, each as listed and in its real form. */
function readOnlyFolders(root, config) {
  return (config.readOnlyDirs ?? []).map((listed) => ({ listed, real: realForm(listed, root) }));
}

/** The read-only folder (as listed) a path lies under, compared on whole folder names, or null. */
function readOnlyFolder(path, base, folders) {
  if (!folders.length) return null;
  const real = realForm(path, base);
  const under = (dir) => real === dir || real.startsWith(dir.endsWith(sep) ? dir : dir + sep);
  return folders.find((folder) => under(folder.real))?.listed ?? null;
}

const readOnlyMessage = (path, dir) => `${path} is under the read-only folder ${dir}: the original of a port is never changed. Write in the target project.`;

function block(reason) {
  console.error(`spec-driven guard: ${reason}`);
  process.exit(2);
}

function ask(reason) {
  const output = { hookSpecificOutput: { hookEventName: 'PreToolUse', permissionDecision: 'ask', permissionDecisionReason: `spec-driven guard: ${reason}` } };
  console.log(JSON.stringify(output));
  process.exit(0);
}

function relativePath(root, file) {
  const rel = relative(root, isAbsolute(file) ? file : resolve(root, file));
  if (rel.startsWith('..') || isAbsolute(rel)) return null; // outside the project
  return rel.split('\\').join('/');
}

function allowedOnProtected(rel, entries) {
  return entries.some((entry) => (entry.endsWith('/') ? rel.startsWith(entry) : rel === entry));
}

/** Whether a branch name matches one of the patterns (an exact name, or a glob with `*`). */
export function matchesBranch(branch, patterns) {
  return patterns.some((pattern) => {
    if (!pattern.includes('*')) return branch === pattern;
    const parts = pattern.split('*').map((part) => part.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'));
    return new RegExp(`^${parts.join('.*')}$`).test(branch);
  });
}

function currentBranch(root) {
  try {
    return execFileSync('git', ['rev-parse', '--abbrev-ref', 'HEAD'], { cwd: root, encoding: 'utf8' }).trim();
  } catch {
    return null; // not a repository, or no commit yet
  }
}

/** The lines of a shell command without heredoc bodies: a commit message is not a command. */
function commandLines(command) {
  const lines = [];
  let marker = null;
  for (const line of String(command).split(/\r?\n/)) {
    if (marker !== null) {
      if (line.trim() === marker) marker = null;
      continue;
    }
    lines.push(line);
    const heredoc = /<<-?\s*(?:'([^']+)'|"([^"]+)"|(\w+))/.exec(line);
    if (heredoc) marker = heredoc[1] ?? heredoc[2] ?? heredoc[3];
  }
  return lines;
}

/** Splits a line into simple commands (on |, ||, ;, &, &&), each as quote-aware tokens. */
function simpleCommands(line) {
  const commands = [];
  let tokens = [];
  let token = '';
  let inToken = false;
  let quote = null;
  const endToken = () => {
    if (inToken) tokens.push(token);
    token = '';
    inToken = false;
  };
  const endCommand = () => {
    endToken();
    if (tokens.length) commands.push(tokens);
    tokens = [];
  };
  for (let i = 0; i < line.length; i++) {
    const char = line[i];
    if (quote) {
      if (char === quote) quote = null;
      else token += char;
      continue;
    }
    if (char === '"' || char === "'") {
      quote = char;
      inToken = true;
    } else if (char === '\\' && i + 1 < line.length) {
      token += line[++i];
      inToken = true;
    } else if (/\s/.test(char)) {
      endToken();
    } else if (char === '|' || char === ';' || char === '&') {
      endCommand();
    } else {
      token += char;
      inToken = true;
    }
  }
  endCommand();
  return commands;
}

/** The git subcommand and its arguments of a token list, or null when it is not a git command. */
function gitInvocation(tokens) {
  let i = tokens.findIndex((token) => token === 'git' || /[\\/]git(\.exe)?$/i.test(token));
  if (i < 0) return null;
  for (i += 1; i < tokens.length; i++) {
    const token = tokens[i];
    if (!token.startsWith('-')) break;
    if (GIT_OPTIONS_WITH_VALUE.has(token)) i += 1;
  }
  if (i >= tokens.length) return null;
  return { subcommand: tokens[i], args: tokens.slice(i + 1) };
}

/**
 * The first git command of a shell command that reaches a read-only folder with a subcommand outside the reading list,
 * as { path, dir }, or null (BR-14). It reaches the folder when -C, --git-dir or --work-tree names it or a folder under
 * it (the value as the next word or after =, a relative one from the current folder), when a cd, pushd or Set-Location
 * into it stands earlier in the same command, or when the session's folder lies under it.
 */
export function gitIntoReadOnly(command, cwd, folders) {
  if (!folders.length) return null;
  let here = cwd;
  for (const line of commandLines(command)) {
    for (const tokens of simpleCommands(line)) {
      if (CHANGE_DIR.test(tokens[0] ?? '')) {
        const target = tokens.slice(1).find((token) => !token.startsWith('-'));
        if (target) here = resolve(here, slashes(target));
        continue;
      }
      const at = tokens.findIndex((token) => token === 'git' || /[\\/]git(\.exe)?$/i.test(token));
      if (at < 0) continue;
      let dir = here;
      const reached = [here];
      let i = at + 1;
      for (; i < tokens.length && tokens[i].startsWith('-'); i++) {
        const token = tokens[i];
        const inline = /^(--git-dir|--work-tree)=(.*)$/.exec(token);
        if (inline) {
          reached.push(resolve(dir, slashes(inline[2])));
        } else if (GIT_OPTIONS_WITH_VALUE.has(token)) {
          const value = slashes(tokens[++i] ?? '');
          if (token === '-C') {
            dir = resolve(dir, value);
            reached.push(dir);
          } else if (token === '--git-dir' || token === '--work-tree') {
            reached.push(resolve(dir, value));
          }
        }
      }
      if (READING_GIT.has(tokens[i] ?? '')) continue;
      for (const path of reached) {
        const found = readOnlyFolder(path, cwd, folders);
        if (found) return { path, dir: found };
      }
    }
  }
  return null;
}

/** The branch a push refspec writes to (`src:dst` gives dst), without refs/heads/. */
function pushTarget(refspec) {
  const dst = refspec.includes(':') ? refspec.slice(refspec.indexOf(':') + 1) : refspec;
  return dst.replace(/^refs\/heads\//, '');
}

/**
 * What the guard does with a shell command, as { action: 'block' | 'ask' | 'pass', reason }.
 * context: { branch, protectedBranches, unattended, wording } (wording from wordingFor; today's texts without it).
 */
export function judgeGitCommand(command, context) {
  const protectedBranches = [...new Set([...ALWAYS_PROTECTED, ...(context.protectedBranches ?? [])])];
  const wording = context.wording ?? SPEC_DRIVEN_WORDING;
  let confirm = null;
  for (const line of commandLines(command)) {
    for (const tokens of simpleCommands(line)) {
      const git = gitInvocation(tokens);
      if (!git) continue;
      const { subcommand, args } = git;
      if (subcommand === 'tag' && args.some((arg) => arg === '--delete' || SHORT_FLAG('d').test(arg))) {
        return { action: 'block', reason: 'a tag is never deleted by Claude (git tag -d). Leave the tag and report it.' };
      }
      if (subcommand !== 'commit' && subcommand !== 'push') continue;
      if (subcommand === 'push') {
        const options = args.filter((arg) => arg.startsWith('-'));
        const operands = args.filter((arg) => !arg.startsWith('-'));
        const forced = options.some((arg) => arg === '--force' || arg.startsWith('--force-with-lease') || arg === '--force-if-includes' || SHORT_FLAG('f').test(arg));
        if (forced || operands.some((arg) => arg.startsWith('+'))) {
          return { action: 'block', reason: 'a force-push (git push --force, -f, --force-with-lease, +refspec) is never run by Claude. Push without force, or leave it to the user.' };
        }
        if (options.some((arg) => arg === '--delete' || SHORT_FLAG('d').test(arg)) || operands.some((arg) => arg.startsWith(':'))) {
          return { action: 'block', reason: 'a remote branch or tag is never deleted by Claude (git push --delete, git push <remote> :<ref>). Leave it and report it.' };
        }
        const named = operands.slice(1).map(pushTarget).find((target) => target !== 'HEAD' && matchesBranch(target, protectedBranches));
        if (named) return { action: 'block', reason: `"${named}" is a protected branch and is never pushed to by Claude; it changes through a pull request.` };
      }
      if (context.branch && matchesBranch(context.branch, protectedBranches)) {
        return {
          action: 'block',
          reason: `"${context.branch}" is a protected branch: no git ${subcommand} there. ${wording.protectedGit(subcommand)}`,
        };
      }
      confirm ??= subcommand === 'push' ? wording.push : wording.commit;
    }
  }
  if (confirm === null) return { action: 'pass', reason: null };
  if (context.unattended) return { action: 'pass', reason: 'unattended job: the job\'s own permissions decide' };
  return { action: 'ask', reason: confirm };
}

function main() {
  const input = JSON.parse(readFileSync(0, 'utf8') || '{}');
  const root = projectRoot();
  const config = loadConfig(root);
  if (!config) return;

  const tool = input.tool_name;
  const args = input.tool_input ?? {};
  const agent = String(input.agent_type ?? '').split(':').pop();
  const inReviewAgent = (config.reviewAgents ?? REVIEW_AGENTS).includes(agent);
  const specsDir = (config.specsDir ?? '_specs').replace(/\/+$/, '');
  const wording = wordingFor(root, config);
  const folders = readOnlyFolders(root, config);

  if (tool === 'Bash' || tool === 'PowerShell') {
    const command = String(args.command ?? '');
    // First: before the review agents' limits and the commit and push verdicts.
    const reach = gitIntoReadOnly(command, input.cwd ? String(input.cwd) : process.cwd(), folders);
    if (reach) block(readOnlyMessage(reach.path, reach.dir));
    const match = inReviewAgent && MUTATING_GIT.exec(command);
    if (match) {
      block(`the ${agent} agent reviews and does not run "git ${match[1]}". Report what you found instead.`);
    }
    const verdict = judgeGitCommand(command, {
      branch: currentBranch(root),
      protectedBranches: config.protectedBranches ?? [],
      unattended: Boolean(process.env.ZYGGY_JOB),
      wording,
    });
    if (verdict.action === 'block') block(verdict.reason);
    if (verdict.action === 'ask') ask(verdict.reason);
    return;
  }

  if (tool !== 'Edit' && tool !== 'Write' && tool !== 'NotebookEdit') return;
  const file = args.file_path ?? args.notebook_path;
  if (!file) return;
  const readOnly = readOnlyFolder(file, root, folders);
  if (readOnly) block(readOnlyMessage(file, readOnly)); // first: before the outside-the-project return and the report channel
  const rel = relativePath(root, file);
  if (rel === null) return;

  if (inReviewAgent && REPORT_FILE.test(rel)) return; // the report channel, on any branch
  if (REPORT_ONLY_AGENTS.includes(agent)) {
    block(`the ${agent} agent changes no file: the only file it writes is its report, artifacts/<name>-report.md. Report what you found there.`);
  }
  if (inReviewAgent && rel.startsWith(`${specsDir}/`)) {
    block(`the ${agent} agent does not change specs. Report what you found instead.`);
  }

  const allowed = config.allowOnProtected ?? [`${specsDir}/`, '.claude/', 'CLAUDE.md'];
  const branch = currentBranch(root);
  const onProtected = branch && matchesBranch(branch, config.protectedBranches ?? []);
  const { howToBranch } = wording;
  if (onProtected && new RegExp(`^${specsDir}/[^/]+/`).test(rel)) {
    block(wording.specOwnBranch
      ? `"${branch}" is a protected branch, and every spec is written on a branch of its own. ${howToBranch}`
      : `"${branch}" is a protected branch, and ${rel} is written on a branch of its own. ${howToBranch}`);
  }
  if (onProtected && !allowedOnProtected(rel, allowed)) {
    block(`"${branch}" is a protected branch and ${rel} is not one of Claude's own files. ${howToBranch}`);
  }

  if (new RegExp(`^${specsDir}/[^/]+/slice-\\d+\\.md$`).test(rel)) {
    const fingerprint = treeFingerprint(root, specsDir);
    if (readState(root).verifiedFingerprint === fingerprint) return;
    const outcome = runVerify(root, config);
    if (outcome.empty) return; // nothing established yet; the slice file says so
    if (!outcome.ok) {
      const failed = outcome.results.at(-1);
      block(
        'a slice file is written after the proof, and the Verification Commands fail.\n' +
          `FAIL  ${failed.command}  (${failed.reason})\n${failed.output}\n` +
          'Make them pass (node .claude/hooks/verify.mjs), then write it.',
      );
    }
    writeState(root, { verifiedFingerprint: fingerprint });
  }
}

const isMain = process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) {
  try {
    main();
  } catch (error) {
    // A broken guard must be seen, not silently skipped: exit 1 shows the error without blocking.
    console.error(`spec-driven guard failed: ${error.message}`);
    process.exit(1);
  }
}
