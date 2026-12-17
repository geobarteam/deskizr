#!/usr/bin/env node
// Installs the kit from this folder into a project folder, without overwriting what the project owns.
//
//   node tools/install.mjs plan   <project> [--level 1|2|3] [--manual-skills] [--packs <name>[,<name>]...|none]
//   node tools/install.mjs apply  <project> [--level 1|2|3] [--manual-skills] [--packs ...] [--overwrite <path>]...
//   node tools/install.mjs update <project> [--overwrite <path>]...
//   node tools/install.mjs remove <project>
//   node tools/install.mjs browser <project>
//
// browser (kit 3.25.0): the browser tool of a port's walk-through as the project's own MCP server: the server in
// .mcp.json unless the project has one of the same package (an entry there is never replaced), enabledMcpjsonServers and
// permissions.allow in .claude/settings.json. /setup runs it for a port; the update's checklist names it while a part lacks.
//
// update (kit 3.4.0): apply with what the project's record holds, for a project the kit is installed in already. It
// keeps the recorded level, options and packs (refusing --level, --manual-skills and --packs: apply changes them),
// installs what is new, and ends with a checklist of what is left to do by hand: the upgrade notes of every kit version
// after the recorded one, each Pack value of an installed pack that CLAUDE.md lacks, each kit file kept because the
// project changed it, a new session, the verification run and the commit. Without a record it refuses: /setup installs.
//
// Levels:  1 review agents   2 + guards (hooks, settings entries)   3 + the workflow (skills, templates, rules)
// --manual-skills   new-feature and bugfix run only when typed (disable-model-invocation)
// --packs           the packs (packs/<name>/) the project has after this run, at any level; replaces the
//                   recorded list. "none" takes every pack away. Not given: the recorded list, or none.
//                   A pack whose pack.json names "needs" is only installed together with those packs.
// --overwrite       replace a file reported as "modified" or "collision"; repeat per path
//
// What was installed is recorded in <project>/.claude/spec-driven.install.json. On a later run,
// a file is replaced only when the project has not changed it since; plan and apply end by listing
// every kit file kept because the project changed it ("kept, differs from kit <version>: <path>"). This script never touches
// CLAUDE.md, .claude/spec-driven.json or .gitignore, and never runs git.
// Kit 3.21.0: the record also holds the kit it came from (kit.commit read from the kit's .git files; since 3.24.0 no
// kit.folder, a machine path in a file the project commits) and
// updatedFrom, the version before the recorded one, so an update run again prints the same checklist; a replaced file
// keeps the line ending it has in the project, an added file is written with LF; a file left as it is is "kept". A pack's scripts land in the project's scripts/ folder, and
// the local .NET tools a pack needs are pinned in .config/dotnet-tools.json next to the project's own (kit 2.6.4).
// A pack's templates land in .claude/templates/ at any level. A process pack (one whose pack.json declares a process,
// such as porting) has its process recorded as "process" ({ name, rule, unit }) and named in the output; without one
// the record holds no process.

import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { templatePackValues } from './pack-checks.mjs';
import { exclusions, kitPacks, missingNeeds, packFiles, packTools, processPacks } from './packs.mjs';

const KIT = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const MANIFEST = '.claude/spec-driven.install.json';
/** The project's local .NET tool manifest (kit 2.6.4: a pack's scripts may need a tool there). */
const TOOLS = '.config/dotnet-tools.json';
const SETTINGS = '.claude/settings.json';
const FRAGMENT = '.claude/templates/settings-fragment.json';
const MANUAL_SKILLS = ['.claude/skills/new-feature/SKILL.md', '.claude/skills/bugfix/SKILL.md'];

// Kit folders per level. The setup skill and tools/ stay in the kit folder. The hooks are kept
// under hooks/ in the kit (the kit's own .claude/hooks/ is not read) and land in .claude/hooks/.
const LAYERS = [
  { level: 1, dir: '.claude/agents' },
  { level: 2, dir: 'hooks', target: '.claude/hooks' },
  { level: 2, file: '.claude/templates/settings-fragment.json' },
  { level: 2, file: '.claude/templates/spec-driven.json' },
  { level: 3, dir: '.claude/skills', skip: (rel) => rel.startsWith('.claude/skills/setup/') },
  { level: 3, dir: '.claude/templates' },
  { level: 3, dir: '.claude/rules' },
];

const text = (file) => readFileSync(file, 'utf8');
const sha = (content) => createHash('sha256').update(content.replace(/\r\n/g, '\n')).digest('hex');
const readJson = (file, fallback) => (existsSync(file) ? JSON.parse(text(file)) : fallback);
const writeJson = (file, value) => {
  mkdirSync(dirname(file), { recursive: true });
  writeFileSync(file, JSON.stringify(value, null, 2) + '\n');
};

function walk(dir) {
  return readdirSync(dir).flatMap((name) => {
    const path = join(dir, name);
    return statSync(path).isDirectory() ? walk(path) : [path];
  });
}

function kitVersion() {
  const match = /spec-driven-kit (\d+\.\d+\.\d+)/.exec(text(join(KIT, '.claude/rules/spec-driven.md')));
  return match ? match[1] : 'unknown';
}

/**
 * Kit 3.21.0 (PortLessons BR-19): the kit this run installs from, { folder, commit }; the header names both, the record
 * keeps only the commit (3.24.0). The commit is read from the kit's
 * .git without running git: HEAD (detached, or a branch), the branch file or packed-refs, also through the gitdir file of
 * a worktree (its commondir). No commit when the kit is no checkout or the commit cannot be read.
 */
function kitSource() {
  const folder = KIT.split('\\').join('/');
  const firstLine = (file) => (existsSync(file) && statSync(file).isFile() ? text(file).split(/\r?\n/)[0].trim() : '');
  const isCommit = (value) => /^[0-9a-f]{40}([0-9a-f]{24})?$/.test(value);
  let gitDir = join(KIT, '.git');
  try {
    if (existsSync(gitDir) && statSync(gitDir).isFile()) {
      const pointer = /^gitdir:\s*(.+)$/.exec(firstLine(gitDir));
      if (!pointer) return { folder };
      gitDir = resolve(KIT, pointer[1]);
    }
    const head = firstLine(join(gitDir, 'HEAD'));
    if (isCommit(head)) return { folder, commit: head };
    const ref = /^ref:\s*(\S+)$/.exec(head)?.[1];
    if (!ref) return { folder };
    const common = firstLine(join(gitDir, 'commondir'));
    for (const dir of [...new Set([gitDir, common ? resolve(gitDir, common) : gitDir])]) {
      const loose = firstLine(join(dir, ref));
      if (isCommit(loose)) return { folder, commit: loose };
      const packed = existsSync(join(dir, 'packed-refs')) ? text(join(dir, 'packed-refs')).split(/\r?\n/) : [];
      const line = packed.find((entry) => entry.endsWith(` ${ref}`) && isCommit(entry.split(' ')[0]));
      if (line) return { folder, commit: line.split(' ')[0] };
    }
  } catch {
    // an unreadable .git: the folder alone
  }
  return { folder };
}

/** Kit 3.21.0 (PortLessons BR-22): the content to write, with the line ending the replaced file has (CRLF stays CRLF), LF for a new one. */
function withLineEnding(target, content) {
  const lf = content.replace(/\r\n/g, '\n');
  return existsSync(target) && text(target).includes('\r\n') ? lf.replace(/\n/g, '\r\n') : lf;
}

/** Kit 3.21.0 (PortLessons BR-21): the .gitignore lines /setup adds, with why, for the level and packs. */
function setupIgnoreLines(level, packs) {
  return [
    { line: 'artifacts/', why: 'the review agents\' and the mutation check\'s reports' },
    ...(level >= 2 ? [{ line: '.claude/spec-driven.state.json', why: 'the verification runner\'s state' }] : []),
    ...(packs.includes('porting') ? [{ line: '.playwright-mcp/', why: 'the browser tool\'s output; a change there discards a parity review' }] : []),
    // Kit 3.24.0 (PortLessons BR-21 amended): the job runner's lock file, never project content.
    { line: '.claude/zyggy.lock', why: 'the job runner\'s lock file while a job runs in the project' },
  ];
}

/**
 * Kit 3.25.0 (PortLessons BR-36): the browser tool of a port's walk-through as a project MCP server. A job session gets
 * no MCP server from a user-level plugin; it gets the project's own .mcp.json servers that .claude/settings.json enables.
 * This is the one place the kit names the server: its name, its package and its arguments. The project's .mcp.json may
 * name another server of the same package under any name; that one is kept and used.
 */
const MCP = '.mcp.json';
const BROWSER_SERVER = 'playwright';
const BROWSER_PACKAGE = '@playwright/mcp';
const BROWSER_ARGS = [`${BROWSER_PACKAGE}@latest`, '--headless', '--isolated'];
/**
 * Kit 3.25.1: npx on every OS, no cmd /c on Windows: Claude Code starts it there too (a job on Windows got the server
 * from a .mcp.json with command npx), and a committed .mcp.json stays the same on every machine.
 */
const browserEntry = () => ({ command: 'npx', args: [...BROWSER_ARGS] });
/**
 * Kit 3.25.1: the browser package's MCP tools, one by one. A job's tool rule with a wildcard (mcp__playwright__*) is
 * refused by job runners whose rule parser accepts only letters, digits, '_' and '-' (zyggy up to v0.33.x, before its
 * spec 66), and such a job then starts with no MCP server at all; a job names these tools one by one instead.
 * permissions.allow of .claude/settings.json keeps the wildcard: Claude Code accepts it.
 */
const BROWSER_TOOLS = ['click', 'close', 'console_messages', 'drag', 'drop', 'emulate_media', 'evaluate', 'file_upload', 'fill_form',
  'find', 'handle_dialog', 'hover', 'navigate', 'navigate_back', 'network_request', 'network_requests', 'press_key', 'resize',
  'select_option', 'snapshot', 'tabs', 'take_screenshot', 'type', 'wait_for'];
/** The tool rules a job names for the server, one per tool. */
const jobToolRules = (server) => BROWSER_TOOLS.map((tool) => `mcp__${server}__browser_${tool}`);
/** The name of a server of the browser package the project already has, or null. */
const browserServerOf = (servers) => Object.entries(servers ?? {})
  .find(([name, entry]) => name === BROWSER_SERVER || JSON.stringify(entry ?? {}).includes(BROWSER_PACKAGE))?.[0] ?? null;
const allowEntry = (server) => `mcp__${server}__*`;
/**
 * Kit 3.31.0 (PortLessons BR-38): the browser's culture, set where a walk needs no script runner: the Playwright server's
 * own configuration file. Its browser.contextOptions.locale sets the page's language and its Accept-Language, so every
 * walk starts in the original's culture. The server reads it through `--config <file>`.
 */
const BROWSER_CONFIG = '.claude/browser-server.json';
const CULTURE = /^[a-z]{2,3}(-[A-Z][a-z]{3})?(-([A-Z]{2}|\d{3}))?$/;
/** The kit's own entry, as browser wrote it before 3.31.0: the only entry the kit extends with --config. */
const isKitEntry = (entry) => entry?.command === 'npx' && JSON.stringify(entry.args) === JSON.stringify(BROWSER_ARGS);
const hasConfig = (entry) => (entry?.args ?? []).includes('--config');

/**
 * BR-36: what the browser tool still lacks in the project, and, unless dryRun, adds it: the server in .mcp.json (never
 * replacing an entry there), the server in enabledMcpjsonServers and its tools in permissions.allow of .claude/settings.json.
 * Returns { server, missing } with one line per part it added (or would add).
 */
function browserSetup(project, dryRun, locale = null) {
  // Kit 3.25.2: both files are read before either is written, so an invalid one leaves both as they were.
  const parsed = (rel) => {
    try {
      return readJson(join(project, rel), {});
    } catch (error) {
      throw Object.assign(new Error(`${rel} is not valid JSON (${error.message}); fix it: nothing was written`), { invalidJson: rel });
    }
  };
  const mcpFile = join(project, MCP);
  const mcp = parsed(MCP);
  const settingsFile = join(project, SETTINGS);
  const settings = parsed(SETTINGS);
  const configFile = join(project, BROWSER_CONFIG);
  const config = locale ? parsed(BROWSER_CONFIG) : null;
  const existing = browserServerOf(mcp.mcpServers);
  const server = existing ?? BROWSER_SERVER;
  const missing = [];
  // BR-38 (kit 3.31.0): the culture by hand stays a step for the owner when the server is the project's own entry.
  let byHand = null;
  if (!existing) {
    const entry = browserEntry();
    if (locale) entry.args.push('--config', BROWSER_CONFIG);
    mcp.mcpServers = { ...(mcp.mcpServers ?? {}), [server]: entry };
    missing.push(`${MCP}: the server ${server} (${[entry.command, ...entry.args].join(' ')})`);
    if (!dryRun) writeJson(mcpFile, mcp);
  } else if (locale && !hasConfig(mcp.mcpServers[server])) {
    if (isKitEntry(mcp.mcpServers[server])) {
      mcp.mcpServers[server] = { ...mcp.mcpServers[server], args: [...BROWSER_ARGS, '--config', BROWSER_CONFIG] };
      missing.push(`${MCP}: --config ${BROWSER_CONFIG} on the server ${server}`);
      if (!dryRun) writeJson(mcpFile, mcp);
    } else {
      byHand = `add \`--config ${BROWSER_CONFIG}\` to the args of the server ${server} in ${MCP} by hand (the kit never changes an entry it did not write)`;
    }
  }
  if (locale && config.browser?.contextOptions?.locale !== locale) {
    config.browser = { ...(config.browser ?? {}), contextOptions: { ...(config.browser?.contextOptions ?? {}), locale } };
    missing.push(`${BROWSER_CONFIG}: browser.contextOptions.locale ${locale}`);
    if (!dryRun) writeJson(configFile, config);
  }
  let changed = false;
  if (!(settings.enabledMcpjsonServers ?? []).includes(server)) {
    settings.enabledMcpjsonServers = [...(settings.enabledMcpjsonServers ?? []), server];
    missing.push(`${SETTINGS}: enabledMcpjsonServers ${server}`);
    changed = true;
  }
  const allow = settings.permissions?.allow ?? [];
  if (!allow.some((rule) => rule === allowEntry(server) || rule === `mcp__${server}`)) {
    (settings.permissions ??= {}).allow = [...allow, allowEntry(server)];
    missing.push(`${SETTINGS}: permissions.allow ${allowEntry(server)}`);
    changed = true;
  }
  if (!dryRun && changed) writeJson(settingsFile, settings);
  return { server, missing, byHand, disabled: (settings.disabledMcpjsonServers ?? []).includes(server) };
}

/** The kit files of the chosen level, as { relativePath: contentToInstall }. */
function kitFiles(level, manualSkills) {
  const files = {};
  for (const layer of LAYERS.filter((l) => l.level <= level)) {
    const paths = layer.file ? [join(KIT, layer.file)] : walk(join(KIT, layer.dir));
    for (const path of paths) {
      const source = path.slice(KIT.length + 1).split('\\').join('/');
      const rel = layer.target ? `${layer.target}/${source.slice(layer.dir.length + 1)}` : source;
      if (layer.skip?.(rel)) continue;
      let content = text(path);
      if (manualSkills && MANUAL_SKILLS.includes(rel) && !content.includes('disable-model-invocation')) {
        content = content.replace(/^---\r?\n/, (start) => `${start}disable-model-invocation: true\n`);
      }
      files[rel] = content;
    }
  }
  return files;
}

/**
 * add        not in the project yet
 * same       already identical
 * update     installed by the kit earlier and unchanged since: safe to replace
 * modified   installed by the kit earlier, then changed in the project
 * collision  the project's own file at the same path
 * remove     installed earlier, no longer part of the install (level or packs), unchanged since
 */
function plan(project, files, manifest) {
  const rows = [];
  for (const [rel, content] of Object.entries(files)) {
    const target = join(project, rel);
    let status = 'add';
    if (existsSync(target)) {
      const current = sha(text(target));
      if (current === sha(content)) status = 'same';
      else if (manifest.files?.[rel] === current) status = 'update';
      else status = manifest.files?.[rel] ? 'modified' : 'collision';
    }
    rows.push({ status, path: rel });
  }
  for (const [rel, hash] of Object.entries(manifest.files ?? {})) {
    if (rel in files) continue;
    const target = join(project, rel);
    if (!existsSync(target)) continue;
    rows.push({ status: sha(text(target)) === hash ? 'remove' : 'modified', path: rel, note: 'no longer part of the install' });
  }
  return rows;
}

const isGuardEntry = (entry) => JSON.stringify(entry).includes('guard.mjs');
/** A permission rule on git commit or git push: with it in deny, the guard cannot ask the user. */
const isCommitOrPush = (rule) => /\bgit (commit|push)\b/.test(rule);

/** Drops empty permission lists and an empty permissions block, so a project without rules shows none. */
function tidyPermissions(settings) {
  const permissions = settings.permissions;
  if (!permissions) return;
  for (const key of Object.keys(permissions)) {
    if (Array.isArray(permissions[key]) && permissions[key].length === 0) delete permissions[key];
  }
  if (Object.keys(permissions).length === 0) delete settings.permissions;
}

/**
 * Adds the guard next to the project's own hooks. Permission rules the fragment ships are added
 * once and recorded in the manifest; rules an earlier kit added and this kit no longer ships (the
 * static ask on commit and push of 2.1.0 to 2.3.0, replaced by the guard's own answer) are taken
 * away again. The project's own rules are never touched.
 */
function mergeSettings(project, manifest, dryRun) {
  const file = join(project, SETTINGS);
  const settings = readJson(file, {});
  const fragment = readJson(join(KIT, FRAGMENT));
  const notes = [];

  const fragmentAsk = fragment.permissions?.ask ?? [];
  const ask = settings.permissions?.ask ?? [];
  const deny = settings.permissions?.deny ?? [];
  const stale = (manifest.addedAsk ?? []).filter((rule) => !fragmentAsk.includes(rule) && ask.includes(rule));
  const addedAsk = fragmentAsk.filter((rule) => !ask.includes(rule));
  const denied = deny.filter((rule) => fragmentAsk.includes(rule) || isCommitOrPush(rule));
  if (stale.length || addedAsk.length) {
    (settings.permissions ??= {}).ask = [...ask.filter((rule) => !stale.includes(rule)), ...addedAsk];
  }
  tidyPermissions(settings);
  if (stale.length) notes.push(`permissions.ask: removed ${stale.length} entries an earlier kit added for commit and push; the guard asks now`);
  if (addedAsk.length) notes.push(`permissions.ask: ${addedAsk.length} entries added`);
  if (denied.length) notes.push(`permissions.deny already blocks: ${denied.join(', ')} (left as it is; the guard cannot ask for a denied command; ask the user)`);

  const existing = (settings.hooks ??= {}).PreToolUse ?? [];
  const addedHooks = existing.some(isGuardEntry) ? [] : fragment.hooks.PreToolUse;
  settings.hooks.PreToolUse = [...existing, ...addedHooks];
  if (addedHooks.length) notes.push(`hooks.PreToolUse: the guard, next to ${existing.length} existing entries`);

  manifest.addedAsk = [...new Set([...(manifest.addedAsk ?? []).filter((rule) => !stale.includes(rule)), ...addedAsk])];
  if (!dryRun && (stale.length || addedAsk.length || addedHooks.length)) writeJson(file, settings);
  return notes.length ? notes : ['settings.json: nothing to add'];
}

function unmergeSettings(project, manifest) {
  const file = join(project, SETTINGS);
  if (!existsSync(file)) return;
  const settings = readJson(file);
  if (settings.permissions?.ask) {
    settings.permissions.ask = settings.permissions.ask.filter((rule) => !(manifest.addedAsk ?? []).includes(rule));
  }
  tidyPermissions(settings);
  if (settings.hooks?.PreToolUse) {
    settings.hooks.PreToolUse = settings.hooks.PreToolUse.filter((entry) => !isGuardEntry(entry));
  }
  writeJson(file, settings);
}

/**
 * Kit 2.6.4: the local .NET tools the packs need (dotnet-stryker for the dotnet-shared mutation check), pinned in the
 * project's .config/dotnet-tools.json next to the project's own tools. A tool the project already lists is left as it
 * is; a tool an earlier run added and no chosen pack needs any more is taken away again, and the file with it when the
 * kit created it and nothing else is left. Recorded in the manifest as addedTools and toolsFileCreated.
 */
function mergeTools(project, wanted, manifest, dryRun) {
  const file = join(project, TOOLS);
  const existed = existsSync(file);
  const manifestTools = readJson(file, { version: 1, isRoot: true, tools: {} });
  manifestTools.tools ??= {};
  const added = { ...(manifest.addedTools ?? {}) };
  const notes = [];
  let changed = false;
  for (const [name, version] of Object.entries(added)) {
    if (name in wanted) continue;
    if (manifestTools.tools[name]?.version === version) {
      delete manifestTools.tools[name];
      changed = true;
      notes.push(`${TOOLS}: ${name} removed (no chosen pack needs it)`);
    }
    delete added[name];
  }
  for (const [name, version] of Object.entries(wanted)) {
    const current = manifestTools.tools[name];
    if (!current) {
      manifestTools.tools[name] = { version, commands: [name], rollForward: false };
      added[name] = version;
      changed = true;
      notes.push(`${TOOLS}: ${name} ${version} added`);
    } else if (current.version !== version && added[name] !== current.version) {
      notes.push(`${TOOLS}: ${name} ${current.version} left as it is (the kit pins ${version}; change it with the user's go)`);
    } else if (current.version !== version) {
      current.version = version;
      added[name] = version;
      changed = true;
      notes.push(`${TOOLS}: ${name} moved to ${version}`);
    }
  }
  const created = manifest.toolsFileCreated || (!existed && changed);
  const empty = Object.keys(manifestTools.tools).length === 0;
  if (!dryRun && changed) {
    if (empty && created) rmSync(file, { force: true });
    else writeJson(file, manifestTools);
  }
  manifest.addedTools = added;
  manifest.toolsFileCreated = Boolean(created && !(empty && changed));
  return notes;
}

/** BR-6: --packs takes pack names, or none; not both and not empty. */
function parsePacks(value) {
  const names = String(value ?? '').split(',').map((name) => name.trim()).filter(Boolean);
  if (!names.length || (names.includes('none') && names.length > 1)) throw new Error('--packs takes pack names, or none');
  return names[0] === 'none' ? [] : [...new Set(names)];
}

/**
 * BR-7: packs that exclude each other are never installed together (checked first, so the message
 * names the conflict even while one of the two packs is not in the kit yet). BR-1: every pack name
 * must be one the kit has. BR-2: a pack that needs another is only installed with it. Porting BR-15: at most one
 * pack brings a process, and a process pack needs the guards: level 2, or level 3 with manual skills. All of it is
 * checked before anything is written.
 */
function checkPacks(packs, level, manualSkills) {
  for (const { pack, excludes } of exclusions(KIT, packs)) throw new Error(`packs ${pack} and ${excludes} exclude each other; choose one`);
  const available = kitPacks(KIT);
  for (const name of packs) {
    if (!available.includes(name)) throw new Error(`unknown pack ${name}; the kit has: ${available.join(', ') || 'none'}`);
  }
  for (const { pack, needs } of missingNeeds(KIT, packs)) throw new Error(`pack ${pack} needs pack ${needs}; add it to --packs`);
  const processes = processPacks(KIT, packs).map(({ pack }) => pack);
  if (processes.length > 1) throw new Error(`packs ${processes.join(' and ')} each bring a process; choose one`);
  if (processes.length && !(level === 2 || (level === 3 && manualSkills))) {
    throw new Error(`pack ${processes[0]} brings its own process and needs the guards: install it at level 2, or at level 3 with --manual-skills`);
  }
  return packs;
}

/** -1, 0 or 1 as version a is below, equal to or above version b (x.y.z). */
function compareVersions(a, b) {
  const [x, y] = [a, b].map((version) => String(version).split('.').map(Number));
  for (let i = 0; i < 3; i++) if ((x[i] ?? 0) !== (y[i] ?? 0)) return (x[i] ?? 0) < (y[i] ?? 0) ? -1 : 1;
  return 0;
}

/**
 * Kit 3.4.0, update: what is left to do by hand, as checklist lines. The upgrade notes of every version of the kit's
 * CHANGELOG after the recorded one, oldest first (a version without upgrade notes: one line to read its entry); each
 * Pack value of an installed pack that the project's CLAUDE.md lacks; each skipped file; a new session, the
 * verification run (level 2 and up) and the commit. Kit 3.5.1: an upgrade note that says to run the update is left out:
 * the person has just run it. Kit 3.21.0 (PortLessons BR-17): only when running the update is all it says, every clause
 * naming it; a note that goes on with a step by hand is listed whole. Kit 3.21.0 also lists the .gitignore lines /setup
 * adds that the project lacks (BR-21) and, in a CRLF project that got new files, that Git's LF warning is harmless (BR-22).
 */
const RUN_THE_UPDATE = /node tools\/install\.mjs update/;
/** BR-17: true when every clause of the note (split at `;` and at a sentence's end) names the update command. */
const onlyRunsTheUpdate = (note) => note.split(/(?<=;)\s+|(?<=\.)\s+(?=[A-Z`*])/).every((clause) => RUN_THE_UPDATE.test(clause));

/**
 * Kit 3.25.0 (PortLessons BR-37): an upgrade note that starts with a condition is listed only when the condition holds in
 * the project, so the checklist names no step that does not apply:
 *   When `<path>` lacks `<text>`:   the project's file does not hold the text (a missing file lacks every text)
 *   When `<path>` holds `<text>`:   the project's file holds the text
 *   With the `<pack>` pack:         the pack is installed
 *   When `node scripts/<name>.mjs <args>` is red[ on `<text>`]:   that installed pack script exits non-zero in the project
 *                                   (and its output holds the text); a missing script is never red
 * Any other note is listed as before. The condition stays in the listed line: it says why the step is there.
 */
/** A .gitignore line as BR-21 compares it: trimmed, without a leading or a trailing /. */
const ignoreLine = (line) => line.trim().replace(/^\//, '').replace(/\/$/, '');

function noteApplies(project, packs, note) {
  const file = /^When `([^`]+)` (lacks|holds) `([^`]+)`:/.exec(note);
  if (file) {
    const target = join(project, file[1]);
    const content = existsSync(target) && statSync(target).isFile() ? text(target) : null;
    // Kit 3.25.2: in a .gitignore the text is a line (BR-21's reading: trimmed, a leading or trailing / the same line), so a
    // comment or a longer line naming it does not hold it; in any other file it is a substring.
    const holds = content !== null && (file[1] === '.gitignore'
      ? content.split(/\r?\n/).some((line) => ignoreLine(line) === ignoreLine(file[3]))
      : content.includes(file[3]));
    return file[2] === 'holds' ? holds : !holds;
  }
  const pack = /^With the `([^`]+)` pack:/.exec(note);
  if (pack) return packs.includes(pack[1]);
  const script = /^When `node (scripts\/[\w.-]+\.mjs)((?: [\w-]+)*)` is red(?: on `([^`]+)`)?:/.exec(note);
  if (script) {
    if (!existsSync(join(project, script[1]))) return false;
    const run = spawnSync(process.execPath, [script[1], ...script[2].trim().split(' ').filter(Boolean)], { cwd: project, encoding: 'utf8', timeout: 120_000, windowsHide: true });
    return run.status !== 0 && (!script[3] || `${run.stdout ?? ''}${run.stderr ?? ''}`.includes(script[3]));
  }
  return true;
}

function handChecklist(project, from, level, packs, skipped, added) {
  const items = [];
  const changelog = existsSync(join(KIT, 'CHANGELOG.md')) ? text(join(KIT, 'CHANGELOG.md')) : '';
  const entries = changelog.split(/^(?=## \d+\.\d+\.\d+)/m).filter((entry) => /^## \d/.test(entry)).map((entry) => {
    const [heading] = entry.split(/\r?\n/);
    const version = /^## (\d+\.\d+\.\d+)/.exec(heading)[1];
    const notes = /^### Upgrade notes\s*$([\s\S]*?)(?=^##|(?![\s\S]))/m.exec(entry)?.[1] ?? '';
    return { version, title: heading.replace(/^## /, ''), bullets: notes.split(/\r?\n/).filter((line) => line.startsWith('- ')).map((line) => line.slice(2).trim()).filter((note) => !onlyRunsTheUpdate(note) && noteApplies(project, packs, note)) };
  });
  const newer = entries.filter(({ version }) => compareVersions(version, from) > 0 && compareVersions(version, kitVersion()) <= 0)
    .sort((a, b) => compareVersions(a.version, b.version));
  // Kit 3.6.0: each distinct note once, under the last version that has it, naming the others.
  const versionsOf = new Map();
  for (const { version, bullets } of newer) for (const bullet of bullets) versionsOf.set(bullet, [...(versionsOf.get(bullet) ?? []), version]);
  for (const { version, title, bullets } of newer) {
    if (!bullets.length) items.push(`${version}: no upgrade notes; read its entry in CHANGELOG.md (${title})`);
    for (const bullet of new Set(bullets)) {
      const versions = versionsOf.get(bullet);
      if (versions[versions.length - 1] !== version) continue;
      const earlier = [...new Set(versions.slice(0, -1))];
      items.push(`${version}: ${bullet}${earlier.length ? ` (the same note in ${earlier.join(', ')})` : ''}`);
    }
  }
  const claude = existsSync(join(project, 'CLAUDE.md')) ? text(join(project, 'CLAUDE.md')) : '';
  const template = existsSync(join(KIT, '.claude/templates/project-settings.md')) ? text(join(KIT, '.claude/templates/project-settings.md')) : '';
  for (const { label, pack } of templatePackValues(template)) {
    if (!packs.includes(pack)) continue;
    if (!claude.split(/\r?\n/).some((line) => line.startsWith(`- **${label}**:`))) {
      items.push(`CLAUDE.md § Project settings: write the Pack value **${label}** of pack ${pack} (see the kit's .claude/templates/project-settings.md)`);
    }
  }
  for (const row of skipped) items.push(`${row.path}: ${row.status}, kept: compare it with the kit's copy, or take the kit's with --overwrite ${row.path}`);
  // BR-21: the installer never writes .gitignore; it names what /setup would have added. A leading / counts as the same line.
  const ignoreFile = join(project, '.gitignore');
  const ignored = existsSync(ignoreFile) ? text(ignoreFile).split(/\r?\n/).map(ignoreLine) : [];
  for (const { line, why } of setupIgnoreLines(level, packs)) {
    if (!ignored.includes(ignoreLine(line))) items.push(`.gitignore: add the line \`${line}\` (${why}); /setup adds it, the update leaves .gitignore to the project`);
  }
  // BR-36 (kit 3.25.0): a port whose browser tool is no project MCP server gets no browser in a job session.
  if (packs.includes('porting')) {
    // Kit 3.25.2: an invalid .mcp.json (or settings.json) is an item of the checklist, not the end of the update.
    let browser;
    try {
      browser = browserSetup(project, true);
    } catch (error) {
      if (!error.invalidJson) throw error;
      items.push(`${error.invalidJson} is not valid JSON: fix it, then run the browser command (\`node ${kitSource().folder}/tools/install.mjs browser ${project.split('\\').join('/')}\`)`);
      browser = { missing: [] };
    }
    const { server, missing } = browser;
    if (missing.length) {
      items.push(`the browser tool of the walk-through lacks ${missing.join('; ')}: run \`node ${kitSource().folder}/tools/install.mjs browser ${project.split('\\').join('/')}\` (it adds only what is missing and never replaces an entry of ${MCP}), then write the Project settings' **Browser tool** line as the MCP server \`${server}\` of ${MCP}, its tools \`${allowEntry(server)}\`, and in every job that runs port-item allow its tools one by one (a job runner may refuse a wildcard rule such as \`${allowEntry(server)}\`, zyggy until its spec 66 ships, and then starts no MCP server): ${jobToolRules(server).join(', ')}`);
    }
  }
  // BR-22: a CRLF project (its CLAUDE.md or .gitignore) that got new LF files sees Git warn on add.
  const crlf = ['CLAUDE.md', '.gitignore'].some((name) => existsSync(join(project, name)) && text(join(project, name)).includes('\r\n'));
  if (added && crlf) items.push('git add may warn "LF will be replaced by CRLF" for the files this update added: harmless; the kit writes new files with LF, the form Git stores, and a replaced file keeps its line ending');
  items.push('start a new Claude Code session in the project: the hooks, skills and rules load with it');
  if (level >= 2) {
    // Kit 3.6.0: with no Verification Commands yet (a port before its harness item sets them) the runner cannot be green.
    let commands = [];
    try {
      commands = JSON.parse(text(join(project, '.claude/spec-driven.json')))?.verify?.commands ?? [];
    } catch {
      commands = [];
    }
    if (commands.length) items.push('run `node .claude/hooks/verify.mjs` in the project: it must still be green');
    else {
      items.push('run `node .claude/hooks/verify.mjs` in the project: `verify.commands` is empty in .claude/spec-driven.json, so it says No commands under "verify.commands" and exits 1; that is expected until they are set'
        + (packs.includes('porting') ? ' (in a port by its harness item, the first roadmap item); until then `node scripts/port.mjs check` must be green' : ''));
    }
  }
  items.push('review the diff in the project and commit it');
  return items;
}

function parseArgs(argv) {
  const [command, project, ...rest] = argv;
  const options = { level: null, manualSkills: null, packs: null, overwrite: [], locale: null };
  for (let i = 0; i < rest.length; i++) {
    if (rest[i] === '--level') options.level = Number(rest[++i]);
    else if (rest[i] === '--locale' && command === 'browser') options.locale = rest[++i] ?? '';
    else if (rest[i] === '--manual-skills') options.manualSkills = true;
    else if (rest[i] === '--packs') {
      const value = rest[i + 1];
      if (value !== undefined && !value.startsWith('--')) i++;
      options.packs = parsePacks(value?.startsWith('--') ? undefined : value);
    } else if (rest[i] === '--overwrite') options.overwrite.push(rest[++i].split('\\').join('/'));
    else throw new Error(`unknown option ${rest[i]}`);
  }
  return { command, project, options };
}

function main() {
  const { command, project: projectArg, options } = parseArgs(process.argv.slice(2));
  if (!['plan', 'apply', 'update', 'remove', 'browser'].includes(command) || !projectArg) {
    console.error('usage: node tools/install.mjs plan|apply|update|remove|browser <project> [--level 1|2|3] [--manual-skills] [--packs <name>[,<name>]...|none] [--overwrite <path>] [--locale <culture>, browser only]');
    process.exit(1);
  }
  const project = resolve(projectArg);
  if (!existsSync(project) || !statSync(project).isDirectory()) throw new Error(`${project} is not a folder`);
  if (project === KIT) throw new Error('the project folder is the kit folder; give the path of the project to set up');

  // Kit 3.25.0 (BR-36): the browser tool as a project MCP server, for /setup of a port and the update's checklist.
  if (command === 'browser') {
    if (options.locale !== null && !CULTURE.test(options.locale)) {
      throw new Error(`--locale ${options.locale} is no culture name: give the original's culture, such as en-US; nothing was written`);
    }
    const { server, missing, byHand, disabled } = browserSetup(project, false, options.locale);
    for (const line of missing) console.log(`added      ${line}`);
    // Kit 3.31.0 (BR-38): where every walk's culture comes from.
    if (byHand) console.log(`browser culture: ${byHand}; ${BROWSER_CONFIG} holds ${options.locale}`);
    else if (options.locale) console.log(`browser culture: ${options.locale}, in ${BROWSER_CONFIG}; every walk starts in it`);
    else console.log(`browser culture: not set here; give --locale <the original's culture, such as en-US> to write it into ${BROWSER_CONFIG}`);
    if (!missing.length) console.log(`browser tool: nothing to add; the server ${server} of ${MCP} is enabled and its tools allowed`);
    if (disabled) console.log(`${SETTINGS}: disabledMcpjsonServers names ${server}, which keeps it off: left as it is; ask the owner`);
    console.log(`browser tool: the MCP server ${server} of ${MCP}; its tools ${allowEntry(server)}.`);
    console.log(`job tools: a job that runs port-item allows the browser tools one by one (a wildcard rule works only where the job runner accepts it, zyggy once its spec 66 ships): ${jobToolRules(server).join(', ')}`);
    return;
  }

  const manifestFile = join(project, MANIFEST);
  const manifest = readJson(manifestFile, {});

  // Kit 3.4.0: update is apply with what the record holds; it changes nothing of the choice, and installs nothing new.
  const update = command === 'update';
  if (update && !manifest.kitVersion) throw new Error(`nothing of the kit is recorded in ${project}: run /setup ${projectArg} from the kit folder to install it`);
  if (update && (options.level !== null || options.manualSkills !== null || options.packs !== null)) {
    throw new Error('update keeps the recorded level, options and packs: use apply to change them');
  }

  if (command === 'remove') {
    for (const [rel, hash] of Object.entries(manifest.files ?? {})) {
      const target = join(project, rel);
      if (!existsSync(target)) continue;
      if (sha(text(target)) === hash) {
        rmSync(target);
        for (let dir = dirname(target); dir !== join(project, '.claude') && dir !== project && readdirSync(dir).length === 0; dir = dirname(dir)) {
          rmSync(dir, { recursive: true });
        }
        console.log(`removed    ${rel}`);
      } else {
        console.log(`kept       ${rel}  (changed in the project)`);
      }
    }
    unmergeSettings(project, manifest);
    mergeTools(project, {}, manifest, false).forEach((note) => console.log(note));
    rmSync(manifestFile, { force: true });
    console.log('Removed the guard and any permission entries the kit added from .claude/settings.json.');
    console.log(`Left for you: CLAUDE.md § Project settings, .claude/spec-driven.json, the specs folder${manifest.process ? `, the port folder of the ${manifest.process.name} process` : ''}.`);
    return;
  }

  // Options not given on an update default to what was chosen at the install.
  const level = options.level ?? manifest.level ?? 3;
  const manualSkills = options.manualSkills ?? manifest.manualSkills ?? false;
  if (![1, 2, 3].includes(level)) throw new Error('--level is 1, 2 or 3');
  // A project installed before packs existed has none recorded, and gets none. A recorded pack the kit no longer has
  // (kit 3.0.0 removed several) is dropped: its unchanged files are planned as remove, its changed ones are kept.
  const recorded = manifest.packs ?? [];
  const retired = options.packs ? [] : recorded.filter((name) => !kitPacks(KIT).includes(name));
  const packs = checkPacks(options.packs ?? recorded.filter((name) => !retired.includes(name)), level, manualSkills);

  const files = { ...kitFiles(level, manualSkills), ...packFiles(KIT, packs) };
  const rows = plan(project, files, manifest);
  const dryRun = command === 'plan';
  const installed = { ...(manifest.files ?? {}) };

  const source = kitSource();
  // Kit 3.24.0 (PortLessons BR-19 amended): what is recorded is named by its commit only; a folder an older record holds
  // (3.21.0 to 3.23.0) is another machine's path, never printed, and dropped by this run's record.
  const recordedSource = manifest.kit?.commit ? ` at ${manifest.kit.commit.slice(0, 12)}` : '';
  console.log(`kit ${kitVersion()} from ${source.folder}${source.commit ? ` at ${source.commit.slice(0, 12)}` : ''} -> ${project}`);
  console.log(`installed there: ${manifest.kitVersion ?? 'nothing'}${recordedSource}; level ${level}${manualSkills ? ', manual skills' : ''}, packs: ${packs.join(', ') || 'none'}`);
  for (const name of retired) console.log(`pack ${name} is no longer in kit ${kitVersion()}: dropped; its unchanged files are removed`);
  console.log('');
  for (const row of rows) {
    const force = options.overwrite.includes(row.path);
    let action = row.status;
    if (row.status === 'add' || row.status === 'update' || (force && row.path in files)) {
      if (!dryRun) {
        mkdirSync(dirname(join(project, row.path)), { recursive: true });
        writeFileSync(join(project, row.path), withLineEnding(join(project, row.path), files[row.path]));
      }
      installed[row.path] = sha(files[row.path]);
      if (force && row.status !== 'add' && row.status !== 'update') action = `${row.status}, overwritten`;
    } else if (row.status === 'same') {
      installed[row.path] = sha(files[row.path]);
    } else if (row.status === 'remove') {
      if (!dryRun) rmSync(join(project, row.path));
      delete installed[row.path];
    } else {
      action = `${row.status}, kept`;
    }
    console.log(`${action.padEnd(22)} ${row.path}${row.note ? `  (${row.note})` : ''}`);
  }

  console.log('');
  const chosenProcess = processPacks(KIT, packs)[0]?.process ?? null;
  if (chosenProcess) console.log(`process: ${chosenProcess.name} (rule .claude/rules/${chosenProcess.rule}.md, unit of work: ${chosenProcess.unit})`);
  // BR-18: the version before the recorded one. A run that raises the version records the version it came from; a run at
  // the same version keeps it, so an update run again (with --overwrite or not) prints the same checklist.
  const raises = manifest.kitVersion && compareVersions(manifest.kitVersion, kitVersion()) < 0;
  const updatedFrom = raises ? manifest.kitVersion
    : manifest.kitVersion && compareVersions(manifest.kitVersion, kitVersion()) === 0 ? manifest.updatedFrom : undefined;
  const next = {
    kitVersion: kitVersion(), ...(updatedFrom ? { updatedFrom } : {}), ...(source.commit ? { kit: { commit: source.commit } } : {}), level, manualSkills, packs,
    ...(chosenProcess ? { process: chosenProcess } : {}), files: installed,
    addedAsk: manifest.addedAsk ?? [], addedTools: manifest.addedTools ?? {}, toolsFileCreated: manifest.toolsFileCreated ?? false,
  };
  if (level >= 2) mergeSettings(project, next, dryRun).forEach((note) => console.log(note));
  mergeTools(project, packTools(KIT, packs), next, dryRun).forEach((note) => console.log(note));
  if (Object.keys(next.addedTools).length === 0) delete next.addedTools;
  if (!next.toolsFileCreated) delete next.toolsFileCreated;
  if (!dryRun) writeJson(manifestFile, next);

  const skipped = rows.filter((r) => ['modified', 'collision'].includes(r.status) && !options.overwrite.includes(r.path));
  if (skipped.length) {
    console.log(`\n${skipped.length} file(s) kept. "collision" is the project's own file; "modified" is a kit file the project changed.`);
    console.log('Decide per file with the user: keep the project\'s, or pass --overwrite <path>.');
  }
  // BR-55 (2.5.11): name every kit file kept because the project changed it, so an old kit text is never kept unnoticed.
  const kept = rows.filter((r) => r.status === 'modified' && r.path in files && !options.overwrite.includes(r.path));
  console.log('');
  for (const row of kept) console.log(`kept, differs from kit ${kitVersion()}: ${row.path}`);
  console.log(kept.length
    ? `${kept.length} kept file(s) differ from kit ${kitVersion()}: compare each with its copy in the kit folder, or take the kit version with --overwrite <path>.`
    : 'no kept file differs from the kit');
  console.log(dryRun ? '\nPlan only; nothing was written.' : `\nDone. Recorded in ${MANIFEST}.`);
  if (update) {
    const from = updatedFrom ?? manifest.kitVersion;
    const added = rows.some((row) => row.status === 'add');
    console.log(`\nTo do by hand (kit ${kitVersion()}, from ${from}):`);
    for (const item of handChecklist(project, from, level, packs, skipped, added)) console.log(`- [ ] ${item}`);
  }
}

try {
  main();
} catch (error) {
  console.error(`install: ${error.message}`);
  process.exit(1);
}
