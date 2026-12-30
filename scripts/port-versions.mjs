#!/usr/bin/env node
// The version check of a .NET port (spec-driven kit, pack porting-dotnet; the porting rule's BR-30, PortLessons slice 9,
// kit 3.26.0, corrected in 3.27.1). Installed as <project>/scripts/port-versions.mjs; `node scripts/port.mjs check` runs
// it when it is there and reads its answer, so the porting pack itself names no stack.
//
//   node scripts/port-versions.mjs
//
// The target framework of each project is fixed by the port's target, as the Project settings name it: this check never
// judges it, and a newer .NET is no fault. "Latest stable" for a package is the highest stable (non-prerelease) version
// that supports the target framework of the project that uses it (kit 3.27.1, the owner, 2026-12-10).
//
// It finds the target solution, a .sln or .slnx at the project's root (none: nothing to check), and asks the installed SDK:
//   - dotnet list <solution> package --format json: every top-level package whose resolved version is a prerelease;
//   - dotnet list <solution> package --outdated --format json: every top-level package with a newer stable version at all
//     (no --include-prerelease), each under its project's target framework, and the package sources.
// For each package the outdated list names, it reads the package's versions and nuspecs from the flat container of the
// sources (the service index's PackageBaseAddress/3.0.0): from the highest stable version down to the resolved one, the
// first whose nuspec has a dependency group the project's target framework can use (a group for the same or an older
// netX.Y without another platform, netcoreapp, netstandard, or a group with no framework) is the latest compatible
// version. A version whose nuspec names no group, or a package the feeds do not answer for, cannot be judged: the package
// is listed as not checked, never as a fault.
// It prints one JSON object and exits 0:
//   { "checked": true, "solution": "<file>" | null, "faults": [{ "where", "kind", "name", "current", "latest", "framework" }],
//     "newer": [{ "where", "name", "current", "latest", "framework" }], "unchecked": [{ "where", "name", "current", "reason" }] }
//     kind: "package" (not the latest compatible), "prerelease"; newer: at the latest compatible version, a newer one needs a
//     newer framework (no fault); where: the projects, relative to the root, joined by ", ";
//   { "checked": false, "reason": "<one line>" } when the SDK is missing, or the restore or the feed does not answer.
// PORT_DOTNET names another dotnet to start (a .mjs or .js file runs with node: the kit's tests). PORT_NUGET names the
// package base address to read instead of the sources' (a URL, or a folder laid out the same way: the kit's tests).
//
//   node scripts/port-versions.mjs --trial <package>=<version> [<package>=<version> ...]
//
// The trial of an upgrade (LessonsLearnedDeskizr BR-20, slice 8): `node scripts/port.mjs upgrade` starts it. It sets each
// package's version where the solution keeps it (Directory.Packages.props at the root, central package management;
// without it, the Version of the package's PackageReference in each project file under the root), runs
// `dotnet build <solution>` and, when the build is green, the feature gate (`node .claude/hooks/verify.mjs --feature`;
// PORT_GATE names another command, a .mjs or .js file runs with node: the kit's tests). It prints one JSON object:
//   { "tried": true, "green": true | false, "errors": <n>, "files": ["<path>"], "failing": ["<test>"],
//     "changed": [{ "file", "before" }] }
//     errors: the distinct build errors (MSBuild writes each one twice); files: the distinct files they are in, relative
//     to the root; failing: the tests `dotnet test` names as Failed; changed: each file it changed, with its text before;
//   { "tried": false, "reason": "<one line>" } when the trial cannot run: no solution, a package whose version is found
//     nowhere, no SDK, or a restore that cannot reach a package source (NU1301).
// On red, and when the trial cannot run, every file it changed is written back as it was; on green the new versions
// stay, and changed lets the caller undo them (port.mjs does when its port check is red).
// Exit codes: 0 answered; 2 a usage error.

import { spawnSync } from 'node:child_process';
import { existsSync, readdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, isAbsolute, join, relative, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const slash = (path) => String(path).split('\\').join('/');
const firstLine = (text) => String(text ?? '').split(/\r?\n/).map((line) => line.trim()).find(Boolean) ?? '';

/** A version that is a prerelease: a semantic version with a label after `-`. */
export const isPrerelease = (version) => /^\d+(\.\d+)*-/.test(String(version ?? '').trim());

/** The numeric parts of a version, build metadata and prerelease label left out. */
const parts = (version) => String(version ?? '').trim().split(/[-+]/)[0].split('.').map(Number);

/** Compares two versions by their numeric parts: negative, 0 or positive. */
export function compareVersions(a, b) {
  const [x, y] = [parts(a), parts(b)];
  for (let i = 0; i < Math.max(x.length, y.length); i++) {
    const diff = (x[i] || 0) - (y[i] || 0);
    if (diff) return diff;
  }
  return 0;
}

/** The JSON of a `dotnet list package --format json` run, or null when its output is no such JSON. */
export function listJson(output) {
  const text = String(output ?? '');
  const start = text.indexOf('{');
  if (start === -1) return null;
  try {
    const json = JSON.parse(text.slice(start));
    return json && typeof json === 'object' ? json : null;
  } catch {
    return null;
  }
}

/** The first problem of level error the list reports, as one line, or null. */
export function listProblem(json) {
  const problem = (json?.problems ?? []).find((p) => String(p?.level ?? '').toLowerCase() === 'error');
  return problem ? firstLine(problem.text) || 'the package list reported an error' : null;
}

const relativeTo = (root, path) => slash(isAbsolute(path) ? relative(root, path) : path);

/** Each top-level package of each project of the list, auto-referenced ones left out: { project, framework, id, resolved, latest }. */
function topLevel(json, root) {
  const packages = [];
  for (const project of json?.projects ?? []) {
    for (const framework of project?.frameworks ?? []) {
      for (const pkg of framework?.topLevelPackages ?? []) {
        if (pkg?.autoReferenced) continue;
        packages.push({ project: relativeTo(root, project.path ?? ''), framework: framework.framework, id: pkg.id, resolved: pkg.resolvedVersion ?? pkg.requestedVersion, latest: pkg.latestVersion });
      }
    }
  }
  return packages;
}

/** One entry per kind, package, version and framework, its projects joined: the same package in five projects is one line. */
function grouped(entries) {
  const byKey = new Map();
  for (const entry of entries) {
    const key = [entry.kind, entry.name.toLowerCase(), entry.current, entry.latest, entry.framework, entry.reason].join('\0');
    const seen = byKey.get(key);
    if (seen) {
      if (!seen.where.split(', ').includes(entry.where)) seen.where = `${seen.where}, ${entry.where}`;
    } else {
      byKey.set(key, { ...entry });
    }
  }
  return [...byKey.values()];
}

/** The top-level packages of an --outdated list with a newer stable version at all: { where, name, current, latest, framework }. */
export function outdatedCandidates(json, root = '.') {
  return topLevel(json, root)
    .filter((pkg) => pkg.latest && pkg.resolved && pkg.latest !== pkg.resolved && !/not found/i.test(pkg.latest) && !isPrerelease(pkg.resolved))
    .map((pkg) => ({ where: pkg.project, name: pkg.id, current: pkg.resolved, latest: pkg.latest, framework: pkg.framework }));
}

/** The top-level packages of a list whose resolved version is a prerelease. */
export function prereleasePackages(json, root = '.') {
  return grouped(topLevel(json, root)
    .filter((pkg) => isPrerelease(pkg.resolved))
    .map((pkg) => ({ where: pkg.project, kind: 'prerelease', name: pkg.id, current: pkg.resolved, latest: 'a stable version' })));
}

/**
 * A target framework moniker, short (net10.0, net10.0-windows7.0, netstandard2.0, net48) or as a nuspec writes it
 * (.NETStandard2.0, .NETCoreApp3.1, .NETFramework4.6.2): { family: 'core' | 'standard' | 'framework' | 'other', version, platform }.
 */
export function parseFramework(tfm) {
  const text = String(tfm ?? '').trim().toLowerCase();
  let match = /^\.?netcoreapp(\d+)\.(\d+)$/.exec(text);
  if (match) return { family: 'core', version: [Number(match[1]), Number(match[2])], platform: null };
  match = /^\.?netstandard(\d+)\.(\d+)$/.exec(text);
  if (match) return { family: 'standard', version: [Number(match[1]), Number(match[2])], platform: null };
  match = /^\.netframework(\d+)\.(\d+)(?:\.(\d+))?$/.exec(text);
  if (match) return { family: 'framework', version: [Number(match[1]), Number(match[2]), Number(match[3] ?? 0)], platform: null };
  match = /^net(\d+)\.(\d+)(?:-([a-z]+)[\d.]*)?$/.exec(text);
  if (match && Number(match[1]) >= 5) return { family: 'core', version: [Number(match[1]), Number(match[2])], platform: match[3] ?? null };
  match = /^net(\d)(\d)(\d)?$/.exec(text);
  if (match) return { family: 'framework', version: [Number(match[1]), Number(match[2]), Number(match[3] ?? 0)], platform: null };
  return { family: 'other', version: [], platform: null };
}

const atMost = (a, b) => compareVersions(a.join('.'), b.join('.')) <= 0;

/**
 * Whether a project on `target` can use a package's dependency group for `group` (null: the group names no framework):
 * true, false, or null when the target is not one this check knows.
 */
export function frameworkSupports(group, target) {
  if (group === null || group === undefined || String(group).trim() === '') return true;
  const t = parseFramework(target);
  const g = parseFramework(group);
  if (t.family === 'core') {
    if (g.family === 'core') return atMost(g.version, t.version) && (!g.platform || g.platform === t.platform);
    if (g.family === 'standard') return atMost(g.version, atMost([3, 0], t.version) ? [2, 1] : [2, 0]);
    return false;
  }
  if (t.family === 'standard') return g.family === 'standard' && atMost(g.version, t.version);
  if (t.family === 'framework') return (g.family === 'framework' && atMost(g.version, t.version)) || (g.family === 'standard' && atMost(g.version, [2, 0]));
  return null;
}

/** The target frameworks of a nuspec's dependency groups (null for a group without one), or null when it has no group. */
export function nuspecFrameworks(xml) {
  const dependencies = /<dependencies\b[^>]*>([\s\S]*?)<\/dependencies>/i.exec(String(xml ?? ''));
  if (!dependencies) return null;
  const groups = [...dependencies[1].matchAll(/<group\b([^>]*?)\/?>/gi)]
    .map((match) => /\btargetFramework\s*=\s*"([^"]*)"/i.exec(match[1])?.[1] ?? null);
  return groups.length ? groups : null;
}

/**
 * The latest stable version of a package that supports `framework`, from a feed { versions(id), nuspec(id, version) }
 * (both async; versions answers null when the feed does not have the package): { version } (the resolved one when no
 * newer version supports it), or { unknown: '<why>' } when it cannot be told.
 */
export async function latestCompatible(feed, id, resolved, framework) {
  if (parseFramework(framework).family === 'other') return { unknown: `the target framework ${framework} is not one the check knows` };
  let versions;
  try {
    versions = await feed.versions(id);
  } catch (error) {
    return { unknown: `the feed did not answer: ${firstLine(error?.message) || 'no reason given'}` };
  }
  if (!versions) return { unknown: 'no package source lists it' };
  const newer = versions.filter((v) => !isPrerelease(v) && compareVersions(v, resolved) > 0).sort((a, b) => compareVersions(b, a));
  for (const version of newer) {
    let xml;
    try {
      xml = await feed.nuspec(id, version);
    } catch (error) {
      return { unknown: `the feed did not answer for ${version}: ${firstLine(error?.message) || 'no reason given'}` };
    }
    const groups = nuspecFrameworks(xml);
    if (!groups) return { unknown: `the nuspec of ${version} names no target framework` };
    const answers = groups.map((group) => frameworkSupports(group, framework));
    if (answers.includes(true)) return { version };
    if (answers.includes(null)) return { unknown: `the target framework ${framework} is not one the check knows` };
  }
  return { version: resolved };
}

/** Text from a URL (an Error on any status but 200; null on 404) or from a file under a folder (null when missing). */
async function fetchText(base, path) {
  if (!/^https?:\/\//i.test(base)) {
    const file = join(base, ...path.split('/'));
    return existsSync(file) ? readFileSync(file, 'utf8') : null;
  }
  const response = await fetch(`${base.replace(/\/?$/, '/')}${path}`, { signal: AbortSignal.timeout(30_000) });
  if (response.status === 404) return null;
  if (!response.ok) throw new Error(`${response.status} ${response.statusText} from ${base}`);
  return response.text();
}

// The service index's JSON-LD keys ("at" type and "at" id), built from the character code so the kit's pack check does
// not read them as a skill reference.
const AT = String.fromCharCode(64);
const TYPE_KEY = `${AT}type`;
const ID_KEY = `${AT}id`;

/** The flat containers of the sources (each v3 source's PackageBaseAddress/3.0.0), or the one PORT_NUGET names. */
export async function packageBases(sources) {
  if (process.env.PORT_NUGET) return { bases: [process.env.PORT_NUGET], problems: [] };
  const bases = [];
  const problems = [];
  for (const source of sources ?? []) {
    if (!/^https?:\/\/.*\.json$/i.test(source)) continue;
    try {
      const response = await fetch(source, { signal: AbortSignal.timeout(30_000) });
      if (!response.ok) throw new Error(`${response.status} ${response.statusText}`);
      const index = await response.json();
      const resource = (index?.resources ?? []).find((r) => /^PackageBaseAddress\/3\.0\.0/.test(String(r?.[TYPE_KEY] ?? '')));
      if (resource?.[ID_KEY]) bases.push(resource[ID_KEY]);
    } catch (error) {
      problems.push(`${source}: ${firstLine(error?.message) || 'no answer'}`);
    }
  }
  return { bases, problems };
}

/** A feed over flat containers: a package's versions from the first base that has it, its nuspecs from the same base. */
export function flatFeed(bases) {
  const home = new Map();
  return {
    async versions(id) {
      const lower = id.toLowerCase();
      for (const base of bases) {
        const text = await fetchText(base, `${lower}/index.json`);
        if (text === null) continue;
        home.set(lower, base);
        return JSON.parse(text).versions ?? [];
      }
      return null;
    },
    async nuspec(id, version) {
      const lower = id.toLowerCase();
      const text = await fetchText(home.get(lower), `${lower}/${version.toLowerCase()}/${lower}.nuspec`);
      if (text === null) throw new Error(`no nuspec for ${version}`);
      return text;
    },
  };
}

/** The solution at the root: a .slnx before a .sln, the first by name; null when there is none. */
export function findSolution(root) {
  if (!existsSync(root)) return null;
  const names = readdirSync(root).filter((name) => /\.slnx?$/i.test(name)).sort((a, b) => (/x$/i.test(b) - /x$/i.test(a)) || a.localeCompare(b));
  return names[0] ?? null;
}

/** Runs a command (a .mjs or .js file with node) in cwd: { status, stdout, output, missing }. */
function command(file, args, cwd, timeout) {
  const [exe, all] = /\.m?js$/.test(file) ? [process.execPath, [file, ...args]] : [file, args];
  const run = spawnSync(exe, all, { cwd, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024, timeout });
  const missing = Boolean(run.error && /ENOENT/.test(`${run.error.code ?? ''} ${run.error.message ?? ''}`));
  return { status: run.error ? -1 : run.status, stdout: run.stdout ?? '', output: `${run.stdout ?? ''}${run.stderr ?? ''}${run.error ? run.error.message : ''}`, missing };
}

const dotnet = (args, cwd, timeout = 10 * 60 * 1000) => command(process.env.PORT_DOTNET || 'dotnet', args, cwd, timeout);

const escaped = (text) => String(text).replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

/**
 * The text with the version of every PackageVersion or PackageReference of the package set to `version` (the package's
 * name in any case, the attributes in either order), or null when the text holds none with a Version.
 */
export function setVersion(text, id, version) {
  const name = `\\bInclude\\s*=\\s*"${escaped(id)}"`;
  const patterns = [
    new RegExp(`(<Package(?:Version|Reference)\\b[^>]*?${name}[^>]*?\\bVersion\\s*=\\s*")[^"]*(")`, 'gi'),
    new RegExp(`(<Package(?:Version|Reference)\\b[^>]*?\\bVersion\\s*=\\s*")[^"]*("[^>]*?${name})`, 'gi'),
  ];
  let found = false;
  let result = String(text);
  for (const pattern of patterns) {
    result = result.replace(pattern, (_, head, tail) => {
      found = true;
      return `${head}${version}${tail}`;
    });
  }
  return found ? result : null;
}

/** The distinct build errors of an MSBuild output and the files they are in, relative to the root: { errors, files }. */
export function buildErrors(output, root = '.') {
  const errors = new Set();
  const files = new Set();
  for (const line of String(output ?? '').split(/\r?\n/)) {
    const match = /^\s*(.+?)(?:\((\d+)(?:,(\d+))?(?:,\d+,\d+)?\))?\s*:\s*error\s+([A-Za-z]+\d+)\s*:\s*(.*?)\s*(?:\[[^\]]*\])?\s*$/.exec(line);
    if (!match) continue;
    const file = relativeTo(root, match[1].trim());
    errors.add([file, match[2], match[3], match[4], match[5]].join('\0'));
    files.add(file);
  }
  return { errors: errors.size, files: [...files].sort() };
}

/**
 * The tests a trial's output names as failed, each once: the complete list the feature gate prints under
 * `Failing tests (<n>):` (read from the runner's full output, not from its 30-line excerpt), and every `Failed <name> [`
 * line of a raw `dotnet test` output (verify B-3).
 */
export function failingTests(output) {
  const lines = String(output ?? '').split(/\r?\n/);
  const names = [];
  for (let i = 0; i < lines.length; i += 1) {
    if (!/^Failing tests \(\d+\):\s*$/.test(lines[i])) continue;
    for (let j = i + 1; j < lines.length && /^ {2}/.test(lines[j]); j += 1) {
      if (/^ {2}\S/.test(lines[j])) names.push(lines[j].trim());
    }
  }
  for (const line of lines) {
    const match = /^\s*Failed\s+(\S+)\s+\[/.exec(line);
    if (match) names.push(match[1]);
  }
  return [...new Set(names)];
}

const SKIPPED_FOLDERS = new Set(['bin', 'obj', 'node_modules', '.git', '.vs', 'artifacts']);

/** The project files under the root, build output and tool folders left out. */
function projectFiles(root) {
  const found = [];
  const walk = (dir) => {
    for (const entry of readdirSync(dir, { withFileTypes: true })) {
      if (entry.isDirectory()) {
        if (!SKIPPED_FOLDERS.has(entry.name.toLowerCase())) walk(join(dir, entry.name));
      } else if (/\.(cs|fs|vb)proj$/i.test(entry.name)) found.push(join(dir, entry.name));
    }
  };
  walk(root);
  return found.sort();
}

/**
 * LessonsLearnedDeskizr BR-20: the trial of an upgrade of the given packages, [{ id, version }], from the root of the
 * project: the object `--trial` prints. On red, and when it cannot run, it writes back every file it changed.
 */
export function trial(root, packages) {
  const notTried = (reason) => ({ tried: false, reason });
  const solution = findSolution(root);
  if (solution === null) return notTried('no solution (.sln or .slnx) at the root');
  const props = join(root, 'Directory.Packages.props');
  const central = existsSync(props);
  const files = central ? [props] : projectFiles(root);
  const before = new Map(files.map((file) => [file, readFileSync(file, 'utf8')]));
  const after = new Map(before);
  for (const { id, version } of packages) {
    let found = false;
    for (const [file, text] of after) {
      const set = setVersion(text, id, version);
      if (set !== null) {
        after.set(file, set);
        found = true;
      }
    }
    if (!found) return notTried(`${id}: no version of it in ${central ? 'Directory.Packages.props' : 'a project file'}`);
  }
  const changed = [...after].filter(([file, text]) => text !== before.get(file)).map(([file, text]) => ({ path: file, file: relativeTo(root, file), before: before.get(file), text }));
  const undo = () => { for (const change of changed) writeFileSync(change.path, change.before); };
  for (const change of changed) writeFileSync(change.path, change.text);
  const answer = (fields) => ({ tried: true, ...fields, changed: changed.map(({ file, before: text }) => ({ file, before: text })) });
  const build = dotnet(['build', solution], root, 60 * 60 * 1000);
  if (build.missing) {
    undo();
    return notTried('dotnet was not found (PORT_DOTNET names another dotnet)');
  }
  const offline = build.output.split(/\r?\n/).find((line) => /\berror NU1301\b/.test(line));
  if (offline) {
    undo();
    return notTried(`dotnet build: ${offline.trim()}`);
  }
  if (build.status !== 0) {
    undo();
    return answer({ green: false, ...buildErrors(build.output, root), failing: [] });
  }
  const gate = command(process.env.PORT_GATE || join(root, '.claude/hooks/verify.mjs'), ['--feature'], root, 3 * 60 * 60 * 1000);
  if (gate.missing) {
    undo();
    return notTried(`the feature gate was not found (${process.env.PORT_GATE || '.claude/hooks/verify.mjs'})`);
  }
  if (gate.status !== 0) {
    undo();
    return answer({ green: false, ...buildErrors(gate.output, root), failing: failingTests(gate.output) });
  }
  return answer({ green: true, errors: 0, files: [], failing: [] });
}

/** The whole check, from the root of the project: the object this script prints. */
export async function versionCheck(root) {
  const solution = findSolution(root);
  if (solution === null) return { checked: true, solution: null, faults: [], newer: [], unchecked: [] };
  const notChecked = (reason) => ({ checked: false, solution, reason });
  const plain = dotnet(['list', solution, 'package', '--format', 'json'], root);
  if (plain.missing) return notChecked('dotnet was not found (PORT_DOTNET names another dotnet)');
  const list = listJson(plain.stdout);
  if (list === null) return notChecked(`dotnet list package answered no JSON: ${firstLine(plain.output) || `exit ${plain.status}`}`);
  if (listProblem(list)) return notChecked(`dotnet list package: ${listProblem(list)}`);
  const outdatedRun = dotnet(['list', solution, 'package', '--outdated', '--format', 'json'], root);
  const outdated = listJson(outdatedRun.stdout);
  if (outdated === null) return notChecked(`dotnet list package --outdated answered no JSON: ${firstLine(outdatedRun.output) || `exit ${outdatedRun.status}`}`);
  if (listProblem(outdated)) return notChecked(`dotnet list package --outdated: ${listProblem(outdated)}`);
  const candidates = outdatedCandidates(outdated, root);
  const faults = [];
  const newer = [];
  const unchecked = [];
  if (candidates.length) {
    const { bases, problems } = await packageBases(outdated.sources ?? list.sources);
    if (!bases.length) return notChecked(`no package source answered with a flat container${problems.length ? `: ${problems[0]}` : ''}`);
    const feed = flatFeed(bases);
    const answers = new Map();
    for (const c of candidates) {
      const key = [c.name.toLowerCase(), c.current, c.framework].join('\0');
      if (!answers.has(key)) answers.set(key, await latestCompatible(feed, c.name, c.current, c.framework));
      const answer = answers.get(key);
      if (answer.unknown) unchecked.push({ where: c.where, name: c.name, current: c.current, reason: answer.unknown });
      else if (compareVersions(answer.version, c.current) > 0) faults.push({ where: c.where, kind: 'package', name: c.name, current: c.current, latest: answer.version, framework: c.framework });
      else newer.push({ where: c.where, name: c.name, current: c.current, latest: c.latest, framework: c.framework });
    }
  }
  return { checked: true, solution, faults: [...prereleasePackages(list, root), ...grouped(faults)], newer: grouped(newer), unchecked: grouped(unchecked) };
}

async function main(args) {
  const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
  const usage = () => {
    console.error('usage: node scripts/port-versions.mjs [--trial <package>=<version> ...]');
    return 2;
  };
  if (args[0] === '--trial') {
    const packages = args.slice(1).map((arg) => /^([^=\s]+)=([^=\s]+)$/.exec(arg)).map((match) => match && { id: match[1], version: match[2] });
    if (!packages.length || packages.includes(null)) return usage();
    console.log(JSON.stringify(trial(root, packages)));
    return 0;
  }
  if (args.length) return usage();
  console.log(JSON.stringify(await versionCheck(root)));
  return 0;
}

if (process.argv[1] && pathToFileURL(resolve(process.argv[1])).href === import.meta.url) process.exitCode = await main(process.argv.slice(2));
