#!/usr/bin/env node
// The design script of the dotnet-shared pack's design files (DesignSkill), installed only where the project answered yes to the setup's
// Blazor UI question. Run in the project's root:
//
//   node scripts/design-system.mjs <feed|check|guide> [options]
//
// It reads what belongs to the Digiverse design system from the data file .claude/templates/dotnet-shared/design-system.json.
// Exit codes: 0 green, 1 faults, 2 usage or a refusal, 3 something is missing outside the project. It starts no other program and
// reaches no network.
//
// feed (kit 3.35.0; nuget.org since kit 3.43.0): the packages come from nuget.org, with no token and no credential (the guideline's
// D-3). Only where the root's nuget.config clears the default sources and lists no nuget.org does it add the source nuget.org, once;
// otherwise it changes nothing. A source of the retired private feed (key digiverse) is reported, never removed. Prints what it would
// write; --apply writes it. The edit is textual: one whole line inserted before the closing tag of packageSources, every other byte kept.
//
// check (kit 3.36.0): the adoption, D-1 to D-4 per UI project and the call of D-9 once per run. The UI projects are the Pack value
// **UI projects** in CLAUDE.md, or --project <csproj>..., which replaces it. One line per fault, `design check: <path>[:<line>]: <rule>
// <what>`, then the count and exit code 1; or `design check: green` and exit code 0. No option and no comment switches a rule off.
// Since kit 3.37.0 also per file of a UI project: D-5 from the parts list up to the pinned version, D-6, D-7 and the Dv name of D-11;
// the legacy list (_docs/design-system/legacy.txt, written by --baseline when there is none) excuses a file from these and only
// shrinks; a gap row (_docs/design-system/gaps.md) with state open, proposed or kept excuses the files it names from D-5 only.
// Since kit 3.38.0 also D-12: the copies of the guide and the changelog in _docs/design-system/ name the pinned version on their first
// line; a pinned version above the data file's knownUpTo is a notice, never a fault.
// Since kit 3.39.0 also D-10: where the Pack value **Design pages test** names a project, every route of the UI projects has exactly one
// row in _docs/design-system/pages.json; with none, a notice.
//
// Since kit 3.44.0 (OD-10): D-2 faults a version below the data file's minimum and a version written twice beside the central file;
// D-3 faults a package source mapping to the retired source, which feed reports; D-4 reads the head as HTML, comments left out; D-6
// reads sizes behind own custom properties and var() fallbacks, the newer units and the longhands; D-10 faults a row with neither an
// address nor a skip; --project needs a path; a project at the root is read with paths without ./; --baseline with no finding writes
// no list.
// Since kit 3.45.0 (OD-11): a project file with ManagePackageVersionsCentrally false keeps its version; the package source mapping is
// resolved to its winning pattern per id (only digiverse: a fault; shared: a notice; another source: nothing); nuget.config's item
// names are read without letter case, its section names with it.
//
// guide (kit 3.38.0): copies adoption-guide.md and CHANGELOG.md of the pinned version into _docs/design-system/, each with the version
// line, from the restored Components package (NUGET_PACKAGES, else the globalPackagesFolder of nuget.config, else the user's default),
// or with --from <folder> from a release or a checkout. It never overwrites a file without its version line.

import { existsSync, mkdirSync, readdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { homedir } from 'node:os';
import { basename, dirname, isAbsolute, join, posix, resolve } from 'node:path';

const DATA = '.claude/templates/dotnet-shared/design-system.json';
const USAGE = 'usage: node scripts/design-system.mjs <feed|check|guide> [options]\n  feed [--apply]   nuget.org in nuget.config where the file clears the default sources\n  check [--project <csproj>...] [--baseline]   the adoption and the files; --baseline writes the legacy list when there is none\n  guide [--project <csproj>...] [--from <folder>]   the pinned version\'s guide and changelog in _docs/design-system/';

const say = (line) => process.stdout.write(`${line}\n`);
const complain = (line) => process.stderr.write(`${line}\n`);

class Refusal extends Error {}

function main(argv) {
  const [command, ...options] = argv;
  if (!['feed', 'check', 'guide'].includes(command)) {
    complain(USAGE);
    return 2;
  }
  if (!existsSync(DATA)) {
    complain('design: the design files are not installed: answer yes to the setup\'s Blazor UI question');
    return 2;
  }
  const data = JSON.parse(readFileSync(DATA, 'utf8'));
  if (command === 'check') return check(data, options);
  if (command === 'guide') return guide(data, options);
  const unknown = options.filter((option) => option !== '--apply');
  if (unknown.length) {
    complain(`design feed: unknown option ${unknown[0]}\n${USAGE}`);
    return 2;
  }
  try {
    return feed(data.feed, options.includes('--apply'), designIds(data));
  } catch (error) {
    if (error instanceof Refusal) {
      complain(`design feed: refused: ${error.message}`);
      return 2;
    }
    throw error;
  }
}

// ---------------------------------------------------------------------------------------------------------------------------------
// feed

/** The root's nuget.config in any of its letter cases, or null. */
function configName() {
  return readdirSync('.').find((name) => name.toLowerCase() === 'nuget.config') ?? null;
}

/** An address compared without its letter case and a trailing slash. */
const sameAddress = (a, b) => (a ?? '').toLowerCase().replace(/\/+$/, '') === (b ?? '').toLowerCase().replace(/\/+$/, '');

/** The design system's package ids, as the package source mapping is read against them. */
const designIds = (data) => [data.packages.components, data.packages.theme];

function feed(source, apply, ids) {
  const name = configName();
  if (!name) {
    say(`design feed: no nuget.config: the default sources hold ${source.key}; nothing to change`);
    return 0;
  }
  const original = readFileSync(name, 'utf8');
  const read = readFeedConfig(original, source, ids);
  for (const entry of read.retired) say(`design feed: ${name}: ${retiredNote(entry, source)}`);
  for (const entry of read.mapped) say(`design feed: ${name}:${lineOf(original, entry.at)}: ${mappingNote(entry, source)}`);
  for (const entry of read.shared) say(`design feed: ${name}:${lineOf(original, entry.at)}: ${sharedNote(entry)}`);
  if (!read.cleared || read.listed) {
    say('design feed: nothing to change');
    return 0;
  }
  const eol = original.includes('\r\n') ? '\r\n' : '\n';
  const unit = indentUnit(original, read.root);
  const line = `<add key="${source.key}" value="${source.address}" />`;
  const insertion = insertBefore(original, read.sources, [line], childIndent(original, read.sources, unit), eol);
  if (apply) writeFileSync(name, applyInsertions(original, [insertion]));
  say(`design feed: ${name}: ${apply ? 'added' : 'would add'} the source ${source.key} (${source.address}) after the clear of the default sources: ${line}`);
  return 0;
}

/** The report of a package source mapping that sends the design system to the retired source: named to the owner, never removed. */
function mappingNote(entry, source) {
  return `the package source mapping gives ${entry.pattern} to the source ${entry.key}, the retired feed: restore keeps going there for the design system; remove that mapping yourself`;
}

/** The report of a winning pattern the retired source shares with another source: restore may ask either; a notice, never a fault. */
function sharedNote(entry) {
  return `the package source mapping gives ${entry.pattern} to the source ${entry.key}, the retired feed, and to ${entry.others.join(', ')} as well: restore may ask either for the design system; remove that pattern from ${entry.key} yourself`;
}

/** The report of a retired source: named to the owner, never removed by the script. */
function retiredNote(entry, source) {
  return `the source ${entry.attrs.key} (${entry.attrs.value ?? 'no address'}) is no longer used by the design system, which comes from ${source.key}: remove it and its credential yourself when nothing else needs it`;
}

/**
 * Reads nuget.config for what D-3 is about: whether it clears the default sources, whether nuget.org is listed after the last clear,
 * and the retired sources. Shared by feed and check. Refuses a file that is not well-formed, a second section, and a duplicate of the
 * source nuget.org after the last clear: its key twice, or its key at another address.
 */
function readFeedConfig(text, source, ids) {
  const root = parse(text);
  const section = (name) => {
    const found = root.children.filter((child) => child.name === name);
    if (found.length > 1) throw new Refusal(`nuget.config is not well-formed: a second ${name} section`);
    return found[0] ?? null;
  };
  // Names are read as NuGet reads them (OD-11): a section name with its letter case (NuGetConfiguration looks it up in a dictionary
  // with the default comparer), so a <PackageSources> is no section; an item name (add, clear, packageSource, package) without it
  // (SettingFactory parses it with Enum.TryParse, ignoreCase: true), so a <Clear /> clears. Source keys and patterns without it too.
  const item = (element, name) => same(element.name, name);
  const sources = section('packageSources');
  section('packageSourceCredentials');
  const mapping = section('packageSourceMapping');
  const children = sources?.children ?? [];
  const lastClear = children.map((child) => item(child, 'clear')).lastIndexOf(true);
  const active = children.slice(lastClear + 1).filter((child) => item(child, 'add'));
  const byKey = active.filter((add) => same(add.attrs.key ?? '', source.key));
  if (byKey.length > 1) throw new Refusal(`nuget.config names the source ${source.key} more than once: keep only the one at ${source.address}`);
  if (byKey.length && !sameAddress(byKey[0].attrs.value, source.address)) {
    throw new Refusal(`nuget.config names the source ${source.key} at another address than ${source.address}: correct or remove it`);
  }
  return {
    root,
    sources,
    clear: lastClear >= 0 ? children[lastClear] : null,
    cleared: lastClear >= 0,
    listed: active.some((add) => sameAddress(add.attrs.value, source.address)),
    retired: children.filter((child) => item(child, 'add') && same(child.attrs.key ?? '', source.retired)),
    ...winningMappings(mapping, item, source, ids),
  };
}

/**
 * The package source mapping resolved per design-system id as NuGet resolves it (OD-11): an exact id wins over a prefix, the longest
 * prefix over a shorter one, * last; every source that holds the winning pattern is used. Returns the retired source's winning entries:
 * `mapped` where only the retired source holds the winning pattern (restore goes there), `shared` where another source holds it too.
 */
function winningMappings(mapping, item, source, ids) {
  const entries = (mapping?.children ?? []).filter((child) => item(child, 'packageSource'))
    .flatMap((child) => child.children.filter((p) => item(p, 'package'))
      .map((p) => ({ key: child.attrs.key ?? '', pattern: p.attrs.pattern ?? '', at: p.openStart })));
  const mapped = new Map();
  const shared = new Map();
  for (const id of ids) {
    const ranked = entries.map((entry) => ({ entry, rank: patternRank(entry.pattern, id) })).filter((r) => r.rank >= 0);
    if (!ranked.length) continue;
    const best = Math.max(...ranked.map((r) => r.rank));
    const winners = ranked.filter((r) => r.rank === best).map((r) => r.entry);
    const retired = winners.filter((entry) => same(entry.key, source.retired));
    if (!retired.length) continue;
    const others = [...new Set(winners.filter((entry) => !same(entry.key, source.retired)).map((entry) => entry.key))];
    for (const entry of retired) {
      if (others.length) shared.set(entry.at, { ...entry, others });
      else mapped.set(entry.at, entry);
    }
  }
  for (const at of mapped.keys()) shared.delete(at);
  const order = (map) => [...map.values()].sort((a, b) => a.at - b.at);
  return { mapped: order(mapped), shared: order(shared) };
}

/** How specifically a NuGet package pattern matches an id, without letter case: -1 no match; an exact id above any prefix; a longer prefix above a shorter one; * (an empty prefix) last. */
function patternRank(pattern, id) {
  const p = pattern.trim().toLowerCase();
  const target = id.toLowerCase();
  if (!p) return -1;
  if (!p.endsWith('*')) return p === target ? Number.MAX_SAFE_INTEGER : -1;
  const prefix = p.slice(0, -1);
  return target.startsWith(prefix) ? prefix.length : -1;
}

// ---------------------------------------------------------------------------------------------------------------------------------
// check

const CENTRAL = 'Directory.Packages.props';
const PLAIN_VERSION = /^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$/;
const SKIPPED_DIRS = new Set(['bin', 'obj', 'node_modules', '.git']);
const same = (a, b) => a.toLowerCase() === b.toLowerCase();
const lineOf = (text, pos) => text.slice(0, pos).split('\n').length;
const escapeRegExp = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const slash = (path) => path.replace(/\\/g, '/');
/** A project path as the walk writes paths: forward slashes, no ./ and no .. step left (App.csproj, ./App.csproj, src/../App.csproj). */
const projectPath = (path) => posix.normalize(slash(path.trim())).replace(/^\.\//, '');
/** A path inside a project's folder, as the walk writes it: a project at the root has no ./ before its files. */
const inDir = (dir, rel) => (dir === '.' ? rel : `${dir}/${rel}`);

/** Every file under dir, as paths with forward slashes, outside bin, obj and wwwroot/lib. */
function walk(dir) {
  const files = [];
  const visit = (current) => {
    for (const entry of readdirSync(current, { withFileTypes: true })) {
      const path = current === '.' ? entry.name : `${current}/${entry.name}`;
      if (entry.isDirectory()) {
        if (SKIPPED_DIRS.has(entry.name.toLowerCase()) || /(^|\/)wwwroot\/lib$/i.test(path)) continue;
        visit(path);
      } else if (entry.isFile()) files.push(path);
    }
  };
  visit(dir);
  return files.sort();
}

/** The Pack values check reads from CLAUDE.md: the UI projects (a placeholder counts as none) and Tenant theming (yes, no or null). */
function packValues() {
  const values = { uiProjects: [], tenant: null, tenantLine: null, pagesTest: null };
  if (!existsSync('CLAUDE.md')) return values;
  const lines = readFileSync('CLAUDE.md', 'utf8').split(/\r?\n/);
  lines.forEach((line, index) => {
    const ui = /^\s*-\s*\*\*UI projects\*\*:(.*)$/.exec(line);
    if (ui) values.uiProjects = [...ui[1].matchAll(/`([^`]+)`/g)].filter((m) => !m[1].includes('<') && m[1].trim()).map((m) => projectPath(m[1]));
    const tenant = /^\s*-\s*\*\*Tenant theming\*\*:\s*`?(yes|no)`?/i.exec(line);
    if (tenant) {
      values.tenant = tenant[1].toLowerCase();
      values.tenantLine = index + 1;
    }
    // Design pages test: a project in backticks; `none`, a placeholder or no value counts as none.
    const pages = /^\s*-\s*\*\*Design pages test\*\*:\s*`([^`]*)`/.exec(line);
    if (pages) values.pagesTest = /^none$/i.test(pages[1].trim()) || pages[1].includes('<') || !pages[1].trim() ? null : slash(pages[1].trim());
  });
  return values;
}

function check(data, options) {
  const named = [];
  let baseline = false;
  for (let i = 0; i < options.length; i += 1) {
    if (options[i] === '--baseline') {
      baseline = true;
      continue;
    }
    if (options[i] !== '--project') {
      complain(`design check: unknown option ${options[i]}\n${USAGE}`);
      return 2;
    }
    const before = named.length;
    while (i + 1 < options.length && !options[i + 1].startsWith('--')) named.push(projectPath(options[(i += 1)]));
    if (named.length === before) {
      complain(`design check: --project names no .csproj\n${USAGE}`);
      return 2;
    }
  }
  const settings = packValues();
  const projects = named.length ? named : settings.uiProjects;
  if (!projects.length) {
    complain('design check: no UI project: name each Blazor client\'s .csproj in the Pack value **UI projects** of CLAUDE.md § Project settings, or give --project <csproj>...');
    return 2;
  }
  if (baseline && existsSync(LEGACY)) {
    complain(`design check: refused: ${LEGACY} exists; --baseline writes it only when there is none, and the list only shrinks`);
    return 2;
  }
  const faults = new Set();
  const fault = (path, line, rule, what) => faults.add(`design check: ${path}${line ? `:${line}` : ''}: ${rule} ${what}`);
  const notices = [];
  const central = readCentral(fault);
  const versions = [];
  const pinned = [];
  for (const project of projects) pinned.push({ project, version: checkProject(project, data, central, fault, versions) });
  const first = versions.find((v) => PLAIN_VERSION.test(v.version));
  for (const v of versions) {
    if (first && PLAIN_VERSION.test(v.version) && v.version !== first.version) {
      fault(v.path, v.line, 'D-2', `${v.project} is on ${data.packages.components} ${v.version}, ${first.project} on ${first.version}: every UI project is on the same version`);
    }
  }
  checkFeed(data.feed, designIds(data), fault, notices);
  checkTenantCall(settings, fault);
  if (settings.pagesTest) checkPages(projects, fault);
  else notices.push('design check: no design pages test: pages are looked at in the human check');
  if (first) {
    checkCopies(first.version, fault);
    if (data.knownUpTo && above(first.version, data.knownUpTo)) {
      notices.push(`design check: the kit knows the design system up to ${data.knownUpTo}: update the kit`);
    }
  }

  // The per-file rules: D-5, D-6, D-7 and the Dv name of D-11, excused by the legacy list; D-5 also by a gap row.
  const gaps = readGaps(fault, notices);
  const findings = new Map();
  for (const { project, version } of pinned) {
    if (!existsSync(project) || !statSync(project).isFile()) continue;
    for (const [file, lines] of checkFiles(project, version, data, gaps)) findings.set(file, [...(findings.get(file) ?? []), ...lines]);
  }
  // With no finding there is nothing to excuse: no list is written, so a later --baseline is not blocked by an empty one.
  if (baseline && !findings.size) say(`design check: no file has a finding: ${LEGACY} is not written`);
  else if (baseline) {
    mkdirSync(dirname(LEGACY), { recursive: true });
    writeFileSync(LEGACY, [...findings.keys()].sort().map((file) => `${file}\n`).join(''), { flag: 'wx' });
    say(`design check: wrote ${LEGACY} with ${findings.size} files`);
  }
  const legacy = readLegacy();
  for (const [file, lines] of findings) {
    if (legacy?.files.has(file)) continue;
    for (const { line, rule, what } of lines) fault(file, line, rule, what);
  }
  if (legacy) {
    let left = 0;
    for (const [file, line] of legacy.files) {
      if (!existsSync(file)) fault(LEGACY, line, 'legacy', `${file} does not exist: take it off the list`);
      else if (!findings.has(file)) fault(LEGACY, line, 'legacy', `${file} has no finding left: converted: take it off the list`);
      else left += 1;
    }
    notices.unshift(`design check: ${left} legacy files left`);
  }

  for (const line of faults) say(line);
  for (const line of notices) say(line);
  if (faults.size) {
    say(`design check: ${faults.size} faults`);
    return 1;
  }
  say('design check: green');
  return 0;
}

/** The versions of Directory.Packages.props at the root, id (lower case) → { version, path, line }, or null without the file. */
function readCentral(fault) {
  if (!existsSync(CENTRAL)) return null;
  const text = readFileSync(CENTRAL, 'utf8');
  let root;
  try {
    root = parse(text, 'Project', CENTRAL);
  } catch (error) {
    if (!(error instanceof Refusal)) throw error;
    fault(CENTRAL, null, 'D-2', error.message);
    return {};
  }
  const versions = {};
  for (const element of descendants(root).filter((e) => e.name === 'PackageVersion' && e.attrs.Include)) {
    versions[element.attrs.Include.toLowerCase()] = { version: element.attrs.Version ?? '', path: CENTRAL, line: lineOf(text, element.openStart) };
  }
  return versions;
}

const descendants = (element) => element.children.flatMap((child) => [child, ...descendants(child)]);

/** D-1, D-2 and D-4 for one UI project; returns its pinned version of the Components package when that is a plain version, else null. */
function checkProject(project, data, central, fault, versions) {
  if (!existsSync(project) || !statSync(project).isFile()) {
    fault(project, null, 'D-1', 'the UI project named does not exist: correct the Pack value **UI projects** or --project');
    return null;
  }
  let pinnedVersion = null;
  const text = readFileSync(project, 'utf8');
  let root;
  try {
    root = parse(text, 'Project', project);
  } catch (error) {
    if (!(error instanceof Refusal)) throw error;
    fault(project, null, 'D-1', error.message);
    return null;
  }
  const references = descendants(root).filter((e) => e.name === 'PackageReference');
  const reference = (id) => references.find((r) => same(r.attrs.Include ?? '', id));
  // A project that sets ManagePackageVersionsCentrally to false opts out of the central versions file (OD-11): its version stands
  // in the project file, and the minimum and the one-version rule read it there.
  if (central && /<ManagePackageVersionsCentrally(?:\s[^>]*)?>\s*false\s*<\/ManagePackageVersionsCentrally\s*>/i.test(text.replace(/<!--[\s\S]*?-->/g, ''))) central = null;
  const versionOf = (ref, id) => {
    const own = ref.attrs.VersionOverride ?? ref.attrs.Version;
    const kept = central?.[id.toLowerCase()] ?? null;
    // D-2, written once: with a central versions file, a Version in the project file, or a VersionOverride equal to the central
    // version, writes the version a second time. A VersionOverride to another version is the other fault, two versions.
    if (central && (ref.attrs.Version !== undefined || (kept && ref.attrs.VersionOverride === kept.version))) {
      const attr = ref.attrs.Version !== undefined ? 'Version' : 'VersionOverride';
      fault(project, lineOf(text, ref.openStart), 'D-2', `the ${attr} of ${id} is written here a second time: the version stands once, in ${CENTRAL}; remove it here`);
    }
    if (own !== undefined) return { version: own, path: project, line: lineOf(text, ref.openStart) };
    return kept;
  };
  const { components, theme } = data.packages;

  const mud = reference('MudBlazor');
  if (mud) fault(project, lineOf(text, mud.openStart), 'D-1', `a reference to MudBlazor of its own: ${components} brings it; remove it`);
  const comp = reference(components);
  if (!comp) {
    fault(project, null, 'D-1', `no reference to ${components}`);
  } else {
    const v = versionOf(comp, components);
    if (!v) fault(project, lineOf(text, comp.openStart), 'D-2', `no version for ${components}: write one plain version, in ${CENTRAL} when the solution manages versions centrally, else here`);
    else if (!PLAIN_VERSION.test(v.version)) fault(v.path, v.line, 'D-2', `the version ${v.version} of ${components} is not a plain version: no *, no range`);
    else {
      if (data.minimum && below(v.version, data.minimum)) {
        fault(v.path, v.line, 'D-2', `${components} ${v.version} is below ${data.minimum}, the minimum the kit pins (the packages on nuget.org): pin ${data.minimum} or newer`);
      }
      pinnedVersion = v.version;
      versions.push({ ...v, project });
      const th = reference(theme);
      const tv = th && versionOf(th, theme);
      if (th && (!tv || tv.version !== v.version)) {
        fault(tv?.path ?? project, tv?.line ?? lineOf(text, th.openStart), 'D-2', `${theme} is on ${tv?.version || 'no version'}, ${components} on ${v.version}: the same one`);
      }
    }
  }
  checkWiring(project, data.wiring, fault);
  return pinnedVersion;
}

/** D-4: the call, no AddMudServices, the head lines, the usings, the provider around the shell, no theme provider of its own. */
function checkWiring(project, wiring, fault) {
  const dir = dirname(project);
  const files = walk(dir);
  const ofKind = (ext) => files.filter((file) => file.toLowerCase().endsWith(ext));
  const cs = ofKind('.cs');
  const razor = ofKind('.razor');

  const call = new RegExp(`\\b${escapeRegExp(wiring.call)}\\s*\\(`);
  if (!cs.some((file) => call.test(readFileSync(file, 'utf8')))) {
    const program = cs.find((file) => /(^|\/)Program\.cs$/i.test(file)) ?? project;
    fault(program, null, 'D-4', `no call of ${wiring.call}(): the design system's services are registered by that one call`);
  }
  for (const file of cs) {
    const text = readFileSync(file, 'utf8');
    const own = /\bAddMudServices\s*\(/.exec(text);
    if (own) fault(file, lineOf(text, own.index), 'D-4', `an AddMudServices of its own: ${wiring.call}() registers MudBlazor; remove it`);
  }

  const index = inDir(dir, 'wwwroot/index.html');
  const host = existsSync(index) ? index : razor.find((file) => /(^|\/)App\.razor$/i.test(file));
  if (!host) fault(project, null, 'D-4', 'no host page: neither wwwroot/index.html nor App.razor');
  else checkHead(host, wiring, fault);

  const imports = inDir(dir, '_Imports.razor');
  const importsText = existsSync(imports) ? readFileSync(imports, 'utf8') : '';
  for (const using of wiring.usings) {
    if (!new RegExp(`^\\s*\\x40using\\s+${escapeRegExp(using)}\\s*;?\\s*$`, 'm').test(importsText)) fault(imports, null, 'D-4', `the using ${using} is missing`);
  }

  const providerOpen = new RegExp(`<${escapeRegExp(wiring.provider)}(?=[\\s/>])`, 'g');
  const shellOpen = new RegExp(`<${escapeRegExp(wiring.shell)}(?=[\\s/>])`);
  const withProvider = razor.map((file) => {
    const text = readFileSync(file, 'utf8');
    return { file, text, opens: [...text.matchAll(providerOpen)].map((m) => m.index) };
  }).filter((entry) => entry.opens.length);
  if (!withProvider.length) {
    const shellFile = razor.find((file) => shellOpen.test(readFileSync(file, 'utf8'))) ?? project;
    fault(shellFile, null, 'D-4', `no ${wiring.provider}: the layout opens one ${wiring.provider} around ${wiring.shell}`);
  } else {
    const layout = withProvider.find((entry) => shellOpen.test(entry.text)) ?? withProvider[0];
    for (const entry of withProvider) {
      const extra = entry === layout ? entry.opens.slice(1) : entry.opens;
      for (const at of extra) fault(entry.file, lineOf(entry.text, at), 'D-4', `a second ${wiring.provider}: the layout holds the only one`);
    }
    const open = layout.opens[0];
    const tagEndAt = tagEnd(layout.text, open);
    const selfClosing = tagEndAt !== -1 && layout.text[tagEndAt - 1] === '/';
    const close = selfClosing ? tagEndAt : layout.text.indexOf(`</${wiring.provider}`, open);
    const shell = shellOpen.exec(layout.text);
    if (!shell || shell.index < open || close === -1 || shell.index > close) {
      fault(layout.file, shell ? lineOf(layout.text, shell.index) : null, 'D-4', `${wiring.shell} does not stand inside ${wiring.provider}`);
    }
  }
  for (const file of razor) {
    const text = readFileSync(file, 'utf8');
    const own = /<MudThemeProvider(?=[\s/>])/.exec(text);
    if (own) fault(file, lineOf(text, own.index), 'D-4', `a MudThemeProvider of its own: ${wiring.provider} brings the theme; remove it`);
  }
}

/** D-4 in the host page's head: the five lines present, in the guide's order, the boot script plain. */
function checkHead(host, wiring, fault) {
  const text = readFileSync(host, 'utf8');
  const head = /<head(?=[\s>])[^>]*>([\s\S]*?)<\/head\s*>/i.exec(text);
  if (!head) {
    fault(host, null, 'D-4', 'no head element');
    return;
  }
  const start = head.index + head[0].indexOf('>') + 1;
  // A line inside an HTML comment is not there: the comments are blanked, their length kept, so the positions stay.
  const content = head[1].replace(/<!--[\s\S]*?(?:-->|$)/g, (comment) => comment.replace(/[^\n]/g, ' '));
  const tags = [...content.matchAll(/<(script|link)\b((?:"[^"]*"|'[^']*'|[^'">])*)>/gi)].map((m) => ({
    name: m[1].toLowerCase(), attrs: htmlAttributes(m[2]), at: start + m.index,
  }));
  const found = wiring.head.map((line) => {
    const attr = line.element === 'script' ? 'src' : 'href';
    const value = line[attr];
    const at = tags.findIndex((tag) => tag.name === line.element && tag.attrs[attr] === value);
    if (at === -1) fault(host, lineOf(text, start), 'D-4', `the head lacks the ${line.element} ${value}`);
    return { line, value, at };
  });
  const present = found.filter((entry) => entry.at !== -1);
  for (let i = 1; i < present.length; i += 1) {
    if (present[i].at < present[i - 1].at) {
      fault(host, lineOf(text, tags[present[i].at].at), 'D-4', `${present[i].value} stands before ${present[i - 1].value}: the head lines follow the guide's order`);
    }
  }
  const boot = found[0];
  if (boot.at !== -1) {
    const tag = tags[boot.at];
    if ('defer' in tag.attrs || 'async' in tag.attrs || (tag.attrs.type ?? '').trim().toLowerCase() === 'module') {
      fault(host, lineOf(text, tag.at), 'D-4', 'the boot script is not plain: no defer, async or type="module", so the stored mode is applied before the first paint');
    }
  }
}

/** D-3 in the root's nuget.config, read as feed reads it: nuget.org reachable; a retired source a notice, never a fault. */
function checkFeed(source, ids, fault, notices) {
  const name = configName();
  if (!name) return;
  const text = readFileSync(name, 'utf8');
  let read;
  try {
    read = readFeedConfig(text, source, ids);
  } catch (error) {
    if (!(error instanceof Refusal)) throw error;
    fault(name, null, 'D-3', error.message);
    return;
  }
  for (const entry of read.retired) notices.push(`design check: ${name}: ${retiredNote(entry, source)}`);
  // A mapping to the retired source is a fault: restore keeps going to the retired feed. The script never removes it.
  for (const entry of read.mapped) fault(name, lineOf(text, entry.at), 'D-3', mappingNote(entry, source));
  for (const entry of read.shared) notices.push(`design check: ${name}:${lineOf(text, entry.at)}: ${sharedNote(entry)}`);
  if (read.cleared && !read.listed) {
    fault(name, lineOf(text, read.clear.openStart), 'D-3', `the default sources are cleared and ${source.key} is not listed: run node scripts/design-system.mjs feed --apply`);
  }
}

// ---------------------------------------------------------------------------------------------------------------------------------
// check, the files (kit 3.37.0): D-5, D-6, D-7 and the Dv name of D-11 per file of a UI project; the legacy list and the gaps.

const LEGACY = '_docs/design-system/legacy.txt';
const GAPS = '_docs/design-system/gaps.md';
const GAP_STATES = /^(?:open|proposed|kept|adopted in \S+)$/;
const EXCUSING_STATES = new Set(['open', 'proposed', 'kept']);
// D-4 already faults an own MudThemeProvider, per project and never excused; D-5 does not fault it a second time.
const OWNED_BY_D4 = new Set(['MudThemeProvider']);
const COLOUR_FUNCTIONS = 'rgba?|hsla?|hwb|lab|lch|oklab|oklch|color';
const HEX = /(?<![\w&#-])#(?:[0-9a-f]{8}|[0-9a-f]{6}|[0-9a-f]{3,4})(?![\w-])/i;
const COLOUR_FUNCTION = new RegExp(`(?<![\\w-])(?:${COLOUR_FUNCTIONS})\\s*\\(`, 'i');
const CSHARP_COLOUR = new RegExp(`^(?:#(?:[0-9a-f]{6}|[0-9a-f]{8})|(?:${COLOUR_FUNCTIONS})\\s*\\(.*\\))$`, 'i');
const PRESENTATION = new Set(['fill', 'stroke', 'color', 'bgcolor', 'stop-color']);
const SIZED = new Set(['margin', 'padding', 'gap', 'border-radius', 'font-size', 'box-shadow', 'transition', 'animation', 'font']);
// The longhands of the listed shorthands (kit 3.44.0): margin-* and padding-* (top, right, bottom, left, block, inline and their start
// and end), row-gap and column-gap with their grid- forms, every border-*-radius (physical and logical corners), the durations and
// delays of transition and animation; font-size and font-family are themselves longhands of font, which is read for its lengths.
const SIZED_LONGHAND = /^(?:margin|padding)-[a-z-]+$|^(?:grid-)?(?:row|column)-gap$|^grid-gap$|^border-[a-z-]+-radius$|^(?:transition|animation)-(?:duration|delay)$/;
// A sign belongs to the literal (margin: -4px); a minus inside a name (a-4px) does not start one. The units: absolute, font-relative,
// viewport (with the small, large and dynamic ones), container query, and time.
const LENGTH_OR_TIME = /(?<![\w.-])-?(\d*\.?\d+)(px|r?em|r?ex|r?ch|r?cap|r?ic|r?lh|pt|pc|cm|mm|in|q|[sld]?v(?:h|w|i|b|min|max)|cq(?:w|h|i|b|min|max)|ms|s)(?![\w%])/gi;
// The named colours of CSS Color Module Level 4; the system colours are not read.
const NAMED_COLOURS = new Set(('aliceblue antiquewhite aqua aquamarine azure beige bisque black blanchedalmond blue blueviolet brown burlywood cadetblue '
  + 'chartreuse chocolate coral cornflowerblue cornsilk crimson cyan darkblue darkcyan darkgoldenrod darkgray darkgreen darkgrey darkkhaki '
  + 'darkmagenta darkolivegreen darkorange darkorchid darkred darksalmon darkseagreen darkslateblue darkslategray darkslategrey darkturquoise '
  + 'darkviolet deeppink deepskyblue dimgray dimgrey dodgerblue firebrick floralwhite forestgreen fuchsia gainsboro ghostwhite gold goldenrod '
  + 'gray green greenyellow grey honeydew hotpink indianred indigo ivory khaki lavender lavenderblush lawngreen lemonchiffon lightblue lightcoral '
  + 'lightcyan lightgoldenrodyellow lightgray lightgreen lightgrey lightpink lightsalmon lightseagreen lightskyblue lightslategray lightslategrey '
  + 'lightsteelblue lightyellow lime limegreen linen magenta maroon mediumaquamarine mediumblue mediumorchid mediumpurple mediumseagreen '
  + 'mediumslateblue mediumspringgreen mediumturquoise mediumvioletred midnightblue mintcream mistyrose moccasin navajowhite navy oldlace olive '
  + 'olivedrab orange orangered orchid palegoldenrod palegreen paleturquoise palevioletred papayawhip peachpuff peru pink plum powderblue purple '
  + 'rebeccapurple red rosybrown royalblue saddlebrown salmon sandybrown seagreen seashell sienna silver skyblue slateblue slategray slategrey snow '
  + 'springgreen steelblue tan teal thistle tomato turquoise violet wheat white whitesmoke yellow yellowgreen').split(' '));

const versionParts = (version) => version.split(/[.-]/).slice(0, 3).map((n) => Number.parseInt(n, 10) || 0);
/** True when version a is above version b (major, minor, patch). */
function above(a, b) {
  const [x, y] = [versionParts(a), versionParts(b)];
  for (let i = 0; i < 3; i += 1) if (x[i] !== y[i]) return x[i] > y[i];
  return false;
}
/** True when version a is below version b; a pre-release of b (1.0.1-beta) is below b, as SemVer orders it. */
function below(a, b) {
  if (above(b, a)) return true;
  return !above(a, b) && a.includes('-') && !b.includes('-');
}

/** A colour literal in a style value: a hex colour, a colour function or a named colour; the description, or null. */
function colourIn(value) {
  const bare = value.replace(/url\([^)]*\)/gi, '').replace(/"[^"]*"|'[^']*'/g, '');
  const hex = HEX.exec(bare);
  if (hex) return `the hex colour ${hex[0]}`;
  const fn = COLOUR_FUNCTION.exec(bare);
  if (fn) return `the colour function ${fn[0].replace(/\s*\($/, '')}()`;
  const named = [...bare.matchAll(/(?<![\w-])([a-z]+)(?![\w-])/gi)].find((m) => NAMED_COLOURS.has(m[1].toLowerCase()));
  return named ? `the named colour ${named[1]}` : null;
}

const OWN_FREE = /^--(?:dv|mud)-/i;

/**
 * The value with every var() replaced as the browser would see it, for D-6: a var() of an own custom property (not --dv- or --mud-)
 * that the project defines becomes that definition, read again the same way; any other var() becomes its fallback, read the same way,
 * or nothing. So a literal behind an own property (--own: 4px used as var(--own)) and a literal fallback (var(--dv-space, 4px)) are
 * read; a --dv- or --mud- property is not.
 */
function resolveVars(value, owns, seen = new Set()) {
  let out = '';
  let i = 0;
  const lower = value.toLowerCase();
  while (i < value.length) {
    const at = lower.indexOf('var(', i);
    if (at === -1 || (at > 0 && /[\w-]/.test(value[at - 1]))) {
      if (at === -1) return out + value.slice(i);
      out += value.slice(i, at + 4);
      i = at + 4;
      continue;
    }
    let depth = 1;
    let end = at + 4;
    for (; end < value.length && depth; end += 1) {
      if (value[end] === '(') depth += 1;
      else if (value[end] === ')') depth -= 1;
    }
    const inner = value.slice(at + 4, depth ? end : end - 1);
    const comma = inner.indexOf(',');
    const name = (comma === -1 ? inner : inner.slice(0, comma)).trim().toLowerCase();
    const fallback = comma === -1 ? '' : inner.slice(comma + 1);
    let replaced = ' ';
    if (!OWN_FREE.test(name) && owns.has(name) && !seen.has(name)) replaced = ` ${resolveVars(owns.get(name), owns, new Set([...seen, name]))} `;
    else if (fallback) replaced = ` ${resolveVars(fallback, owns, seen)} `;
    out += value.slice(i, at) + replaced;
    i = end;
  }
  return out;
}

/** A literal length, time or font of D-6 in one declaration; the description, or null. owns: the project's own custom properties. */
function sizeIn(property, value, owns = new Map()) {
  const prop = property.toLowerCase();
  if (prop.startsWith('--')) return null;
  const bare = resolveVars(value, owns).replace(/--[\w-]+/g, ' ');
  if (prop === 'font-family') {
    return /[a-z0-9"']/i.test(bare.replace(/\b(?:inherit|initial|unset|revert)\b/gi, '')) ? 'a literal font-family' : null;
  }
  if (!SIZED.has(prop) && !SIZED_LONGHAND.test(prop)) return null;
  const literal = [...bare.matchAll(LENGTH_OR_TIME)].find((m) => Number.parseFloat(m[1]) !== 0);
  if (!literal) return null;
  const hidden = !value.includes(literal[0].replace(/^-/, ''));
  return `the literal ${literal[0]} in ${prop}${hidden ? `, through ${value.trim()}` : ''}`;
}

/** The own custom properties (not --dv- or --mud-) the project's style sheets and style elements define, name (lower case) → value. */
function ownProperties(files) {
  const owns = new Map();
  const collect = (decls) => {
    for (const { property, value } of decls) if (property.startsWith('--') && !OWN_FREE.test(property)) owns.set(property.toLowerCase(), value);
  };
  for (const file of files) {
    const lower = file.toLowerCase();
    if (lower.endsWith('.css')) collect(declarations(readFileSync(file, 'utf8')));
    else if (lower.endsWith('.razor') || lower.endsWith('.html')) {
      const text = readFileSync(file, 'utf8');
      for (const m of text.matchAll(/(<style\b[^>]*>)([\s\S]*?)<\/style\s*>/gi)) collect(declarations(m[2]));
      for (const m of text.matchAll(/\bstyle\s*=\s*(?:"([^"]*)"|'([^']*)')/gi)) collect(declarations(m[1] ?? m[2], true));
    }
  }
  return owns;
}

/** The declarations of a style sheet (or, with inBlock, of a style attribute), as { property, value, at }, comments left out. */
function declarations(text, inBlock = false) {
  const clean = text.replace(/\/\*[\s\S]*?\*\//g, (comment) => comment.replace(/[^\n]/g, ' '));
  const found = [];
  let depth = inBlock ? 1 : 0;
  let start = 0;
  const take = (end) => {
    const segment = clean.slice(start, end);
    const m = /^(\s*)(--[\w-]+|[a-zA-Z-]+)\s*:([\s\S]*)$/.exec(segment);
    if (depth > 0 && m) found.push({ property: m[2], value: m[3].trim(), at: start + m[1].length });
  };
  for (let i = 0; i <= clean.length; i += 1) {
    const c = clean[i];
    if (c === '{') {
      depth += 1;
      start = i + 1;
    } else if (c === ';' || c === '}' || i === clean.length) {
      take(i);
      if (c === '}') depth -= 1;
      start = i + 1;
    }
  }
  return found;
}

/** D-6 over declarations found at offset in the file's text. */
function styleFindings(text, offset, decls, add, owns) {
  for (const { property, value, at } of decls) {
    const line = lineOf(text, offset + at);
    const colour = colourIn(value);
    if (colour) add(line, 'D-6', `${colour} in ${property}: use a theme colour or a --dv- property`);
    const size = sizeIn(property, value, owns);
    if (size) add(line, 'D-6', `${size}: use a --dv- property`);
  }
}

/** D-6 in markup (a .razor file or the host page): style elements, style attributes and Style parameters, presentation attributes. */
function markupFindings(text, add, owns) {
  for (const m of text.matchAll(/(<style\b[^>]*>)([\s\S]*?)<\/style\s*>/gi)) styleFindings(text, m.index + m[1].length, declarations(m[2]), add, owns);
  for (const tag of text.matchAll(/<([A-Za-z][\w.:-]*)((?:"[^"]*"|'[^']*'|[^'">])*)>/g)) {
    if (tag[1].toLowerCase() === 'style') continue;
    const attrsAt = tag.index + 1 + tag[1].length;
    for (const a of tag[2].matchAll(/([^\s=/]+)\s*=\s*(?:"([^"]*)"|'([^']*)')/g)) {
      const value = a[2] ?? a[3];
      const valueAt = attrsAt + a.index + a[0].indexOf(value);
      if (a[1].toLowerCase() === 'style') styleFindings(text, valueAt, declarations(value, true), add, owns);
      else if (PRESENTATION.has(a[1])) {
        const colour = colourIn(value);
        if (colour) add(lineOf(text, valueAt), 'D-6', `${colour} in ${a[1]}: use a theme colour or a --dv- property`);
      }
    }
  }
}

/** D-6 in C#: only a string literal that is, as a whole, a 6 or 8 digit hex colour or a colour function. */
function csharpFindings(text, add) {
  for (const m of text.matchAll(/"((?:[^"\\\n]|\\.)*)"/g)) {
    if (CSHARP_COLOUR.test(m[1].trim())) add(lineOf(text, m.index), 'D-6', `the colour "${m[1]}" in a string: use a theme colour (Color.*) or a --dv- property`);
  }
}

/** D-5, D-7 and the Dv name of D-11 in a .razor file. */
function razorFindings(file, text, pinned, data, excusedFromD5, add) {
  if (/^Dv[A-Z0-9_]/.test(basename(file))) {
    add(null, 'D-11', `a component of the application's own named ${basename(file, '.razor')}: the Dv names are the design system's; a local component for a gap lives under Shared/Design/ with another name`);
  }
  for (const m of text.matchAll(/@(code|functions)\s*\{/g)) {
    add(lineOf(text, m.index), 'D-7', `an @${m[1]} block: parameters, state, handlers and decisions go in ${basename(file)}.cs`);
  }
  if (excusedFromD5) return;
  for (const row of data.parts ?? []) {
    if (pinned && above(row.since, pinned)) continue;
    for (const construct of row.replaces) {
      if (OWNED_BY_D4.has(construct)) continue;
      // A construct named Mud… is an element; any other (IsDarkMode) is an attribute set by the application.
      const pattern = construct.startsWith('Mud')
        ? new RegExp(`<${escapeRegExp(construct)}(?=[\\s/>])`, 'g')
        : new RegExp(`(?<![\\w-])(?:\\x40bind-)?${escapeRegExp(construct)}\\s*=`, 'g');
      for (const m of text.matchAll(pattern)) {
        add(lineOf(text, m.index), 'D-5', `${construct} is replaced by the part ${row.part}: use ${row.part} (the guide: ${row.guide})`);
      }
    }
  }
}

/** The per-file findings of one UI project, file → [{ line, rule, what }]. */
function checkFiles(project, pinned, data, gaps) {
  const dir = dirname(project);
  const host = inDir(dir, 'wwwroot/index.html');
  const result = new Map();
  const files = walk(dir);
  const owns = ownProperties(files);
  for (const file of files) {
    const lower = file.toLowerCase();
    const lines = [];
    const add = (line, rule, what) => lines.push({ line, rule, what });
    if (lower.endsWith('.css')) {
      const text = readFileSync(file, 'utf8');
      styleFindings(text, 0, declarations(text), add, owns);
    } else if (lower.endsWith('.razor')) {
      const text = readFileSync(file, 'utf8');
      markupFindings(text, add, owns);
      razorFindings(file, text, pinned, data, gaps.excused.has(file), add);
    } else if (lower.endsWith('.cs')) {
      csharpFindings(readFileSync(file, 'utf8'), add);
    } else if (file === host) {
      markupFindings(readFileSync(file, 'utf8'), add, owns);
    }
    if (lines.length) result.set(file, lines);
  }
  return result;
}

/** The legacy list, path → line, or null without the file. */
function readLegacy() {
  if (!existsSync(LEGACY)) return null;
  const files = new Map();
  readFileSync(LEGACY, 'utf8').split(/\r?\n/).forEach((raw, index) => {
    const path = slash(raw.trim());
    if (path && !files.has(path)) files.set(path, index + 1);
  });
  return { files };
}

/** The gaps table: faults its rows' form (D-11), adds the notice for open rows, and returns the files excused from D-5. */
function readGaps(fault, notices) {
  const excused = new Set();
  if (!existsSync(GAPS)) return { excused };
  const lines = readFileSync(GAPS, 'utf8').split(/\r?\n/);
  const header = lines.findIndex((line) => /^\s*\|\s*Id\s*\|/i.test(line));
  if (header === -1) return { excused };
  const seen = new Set();
  const open = [];
  for (let i = header + 1; i < lines.length; i += 1) {
    const line = lines[i].trim();
    if (!line.startsWith('|')) break;
    if (/^\|\s*:?-+/.test(line)) continue;
    const cells = line.replace(/^\|/, '').replace(/\|$/, '').split('|').map((cell) => cell.trim());
    const [id, , where, , , state] = cells;
    const problem = !/^GAP-\d+$/.test(id ?? '') ? `a row without an id GAP-<n>${id ? `: ${id}` : ''}`
      : seen.has(id) ? `the id ${id} is used twice`
        : cells.length !== 6 || cells.some((cell) => !cell) ? `${id} has an empty column: Id, Need, Where, Built, Proposal and State are each filled in`
          : !GAP_STATES.test(state) ? `${id} has the state ${state}: open, proposed, kept, or adopted in <version>`
            : null;
    if (problem) fault(GAPS, i + 1, 'D-11', problem);
    if (/^GAP-\d+$/.test(id ?? '')) seen.add(id);
    if (EXCUSING_STATES.has(state)) {
      const files = [...(where ?? '').matchAll(/`([^`]+)`/g)].map((m) => slash(m[1].trim()));
      for (const file of files.length ? files : (where ?? '').split(',').map((f) => slash(f.trim())).filter(Boolean)) excused.add(file);
    }
    if (state === 'open' && !problem) open.push(id);
  }
  if (open.length) notices.push(`design check: waiting for the owner: ${open.join(', ')}`);
  return { excused };
}

/** The call of D-9, once per run, in every .cs file under the root outside bin and obj. */
function checkTenantCall(settings, fault) {
  if (!settings.tenant) return;
  const calls = [];
  for (const file of walk('.').filter((f) => f.toLowerCase().endsWith('.cs'))) {
    const text = readFileSync(file, 'utf8');
    for (const m of text.matchAll(/\bSetTenantTheme\s*\(/g)) calls.push({ file, line: lineOf(text, m.index) });
  }
  if (settings.tenant === 'yes' && !calls.length) {
    fault('CLAUDE.md', settings.tenantLine, 'D-9', 'Tenant theming is yes and no .cs file calls SetTenantTheme: call it when the tenant is known and with no tenant on sign-out');
  }
  if (settings.tenant === 'no') {
    for (const { file, line } of calls) fault(file, line, 'D-9', 'Tenant theming is no and SetTenantTheme is called: set the Pack value to yes, or remove the call');
  }
}

// ---------------------------------------------------------------------------------------------------------------------------------
// D-10 (kit 3.39.0): where the Pack value **Design pages test** names a project, every route of the UI projects has exactly one row in
// _docs/design-system/pages.json, a row { route, address, signIn } or { route, skip }. A route is a Razor page directive line of a .razor file of a
// UI project; a page in a library is read only when that library is itself named as a UI project.

const PAGES = '_docs/design-system/pages.json';

/** Every route of the UI projects, as { route, file, line }. */
function routesOf(projects) {
  const routes = [];
  for (const project of projects) {
    if (!existsSync(project) || !statSync(project).isFile()) continue;
    for (const file of walk(dirname(project)).filter((f) => f.toLowerCase().endsWith('.razor'))) {
      readFileSync(file, 'utf8').split(/\r?\n/).forEach((text, index) => {
        const m = /^\s*\x40page\s+"([^"]*)"/.exec(text);
        if (m) routes.push({ route: m[1], file, line: index + 1 });
      });
    }
  }
  return routes;
}

function checkPages(projects, fault) {
  if (!existsSync(PAGES)) {
    fault(PAGES, null, 'D-10', 'no pages list: the Pack value Design pages test names a project, so every route has one row here');
    return;
  }
  const text = readFileSync(PAGES, 'utf8');
  let rows;
  try {
    rows = JSON.parse(text);
  } catch (error) {
    fault(PAGES, null, 'D-10', `not valid JSON: ${error.message}`);
    return;
  }
  if (!Array.isArray(rows)) {
    fault(PAGES, null, 'D-10', 'not a list of rows { "route", "address", "signIn" } or { "route", "skip" }');
    return;
  }
  const routes = routesOf(projects);
  const known = new Set(routes.map((r) => r.route));
  // Where each row opens: a { outside a string, so the line of a fault points at its row.
  const starts = [...text.matchAll(/\{/g)].map((m) => m.index)
    .filter((at) => (text.slice(0, at).replace(/\\./g, '').match(/"/g)?.length ?? 0) % 2 === 0);
  const lineOfRow = (i) => (starts[i] === undefined ? null : lineOf(text, starts[i]));
  const seen = new Set();
  rows.forEach((row, i) => {
    const at = lineOfRow(i);
    if (!row || typeof row !== 'object' || typeof row.route !== 'string' || !row.route) {
      fault(PAGES, at, 'D-10', `row ${i + 1} has no route`);
      return;
    }
    if (seen.has(row.route)) fault(PAGES, at, 'D-10', `a second row for the route ${row.route}: one row per route`);
    seen.add(row.route);
    if (!known.has(row.route)) fault(PAGES, at, 'D-10', `the route ${row.route} is the route of no page of a UI project: take the row off the list`);
    if ('skip' in row) {
      if (typeof row.skip !== 'string' || !row.skip.trim()) fault(PAGES, at, 'D-10', `the skip of ${row.route} has no reason`);
    } else if (typeof row.address !== 'string' || !row.address.trim()) {
      // A row with neither an address nor a skip would be passed over by the design pages test without a word.
      fault(PAGES, at, 'D-10', row.route.includes('{')
        ? `the route ${row.route} has a parameter: give an address to open`
        : `the row of ${row.route} has neither an address nor a skip: give the address to open, or a skip with its reason`);
    }
  });
  for (const { route, file, line } of routes) {
    if (!seen.has(route)) fault(file, line, 'D-10', `the route ${route} has no row in ${PAGES}: add { "route", "address" } or { "route", "skip" }`);
  }
}

// ---------------------------------------------------------------------------------------------------------------------------------
// guide (kit 3.38.0) and D-12: the pinned version's adoption guide and changelog in _docs/design-system/, each with a version line.

const COPIES = [
  { name: 'adoption-guide.md', what: 'the adoption guide' },
  { name: 'CHANGELOG.md', what: 'the changelog' },
];
const COPY_DIR = '_docs/design-system';
const copyLine = (version) => `<!-- design-system guide: copied at version ${version} by node scripts/design-system.mjs guide; do not edit -->`;
const COPY_LINE = /^<!-- design-system guide: copied at version (\S+) by node scripts\/design-system\.mjs guide; do not edit -->$/;
/** The version a copy names on its first line, or null when its first line is not the version line. */
const copiedVersion = (text) => COPY_LINE.exec(text.replace(/^﻿/, '').split(/\r?\n/, 1)[0])?.[1] ?? null;
const RUN_GUIDE = 'run node scripts/design-system.mjs guide (or guide --from <folder>)';

/** D-12: each copy present, carrying the version line of the pinned version. */
function checkCopies(version, fault) {
  for (const { name, what } of COPIES) {
    const path = `${COPY_DIR}/${name}`;
    if (!existsSync(path)) {
      fault(path, null, 'D-12', `no copy of ${what} of ${version}, the pinned version: ${RUN_GUIDE}`);
      continue;
    }
    const copied = copiedVersion(readFileSync(path, 'utf8'));
    if (copied === null) fault(path, 1, 'D-12', `${what} has no version line: it was edited or not copied by guide; ${RUN_GUIDE}`);
    else if (copied !== version) fault(path, 1, 'D-12', `${what} is the copy of ${copied}, the pinned version is ${version}: ${RUN_GUIDE}`);
  }
}

function guide(data, options) {
  const named = [];
  let from = null;
  for (let i = 0; i < options.length; i += 1) {
    if (options[i] === '--from' && i + 1 < options.length && !options[i + 1].startsWith('--')) {
      from = options[(i += 1)];
      continue;
    }
    if (options[i] !== '--project') {
      complain(`design guide: unknown option ${options[i]}\n${USAGE}`);
      return 2;
    }
    const before = named.length;
    while (i + 1 < options.length && !options[i + 1].startsWith('--')) named.push(projectPath(options[(i += 1)]));
    if (named.length === before) {
      complain(`design guide: --project names no .csproj\n${USAGE}`);
      return 2;
    }
  }
  const projects = named.length ? named : packValues().uiProjects;
  if (!projects.length) {
    complain('design guide: no UI project: name each Blazor client\'s .csproj in the Pack value **UI projects** of CLAUDE.md § Project settings, or give --project <csproj>...');
    return 2;
  }
  const versions = [];
  const central = readCentral(() => {});
  for (const project of projects) checkProject(project, data, central, () => {}, versions);
  const pinned = [...new Set(versions.map((v) => v.version))];
  if (pinned.length !== 1) {
    complain(pinned.length
      ? `design guide: refused: the UI projects are on ${pinned.join(' and ')}: one version first (run check)`
      : `design guide: refused: no plain version of ${data.packages.components} is pinned: run check`);
    return 2;
  }
  const [version] = pinned;

  // Never overwrite a file it did not write.
  for (const { name } of COPIES) {
    const path = `${COPY_DIR}/${name}`;
    if (existsSync(path) && copiedVersion(readFileSync(path, 'utf8')) === null) {
      complain(`design guide: refused: ${path} stands there without the version line: it was not written by guide; move it away, nothing was written`);
      return 2;
    }
  }

  let folder;
  if (from !== null) {
    folder = resolve(from);
  } else {
    const root = packagesFolder();
    folder = join(root, data.packages.components.toLowerCase(), version.toLowerCase());
    if (!existsSync(folder)) {
      complain(`design guide: ${data.packages.components} ${version} is not in the restored package folder ${slash(root)}: restore the solution first`);
      return 3;
    }
  }
  const sources = COPIES.map(({ name }) => [join(folder, name), join(folder, 'docs', name)].find((p) => existsSync(p) && statSync(p).isFile()) ?? null);
  const missing = COPIES.filter((_, i) => !sources[i]).map(({ name }) => name);
  if (missing.length) {
    complain(from !== null
      ? `design guide: ${slash(folder)} holds no ${missing.join(' and no ')} at its root or under docs/`
      : `design guide: the package ${data.packages.components} ${version} holds no ${missing.join(' and no ')}: take them from a release or a checkout with guide --from <folder>`);
    return 3;
  }
  const texts = sources.map((path) => readFileSync(path, 'utf8').replace(/^﻿/, ''));
  if (from !== null && !hasEntry(texts[1], version)) {
    complain(`design guide: refused: the changelog in ${slash(folder)} has no entry for ${version}, the pinned version: that folder is another version's`);
    return 2;
  }
  mkdirSync(COPY_DIR, { recursive: true });
  COPIES.forEach(({ name }, i) => writeFileSync(`${COPY_DIR}/${name}`, `${copyLine(version)}\n${texts[i]}`));
  say(`design guide: copied ${COPIES.map(({ name }) => `${COPY_DIR}/${name}`).join(' and ')} at version ${version}`);
  return 0;
}

/** True when a heading of the changelog names the version, not a longer one (0.1.0 is not 0.1.0-beta or 0.1.0.1). */
function hasEntry(changelog, version) {
  const exact = new RegExp(`(?<![\\w.-])v?${escapeRegExp(version)}(?![\\w.]|-[0-9A-Za-z])`);
  return changelog.split(/\r?\n/).some((line) => /^#{1,6}\s/.test(line) && exact.test(line));
}

/** NuGet's global packages folder: NUGET_PACKAGES, else the globalPackagesFolder of the root's nuget.config, else the user's default. */
function packagesFolder() {
  if (process.env.NUGET_PACKAGES) return process.env.NUGET_PACKAGES;
  const name = configName();
  if (name) {
    try {
      const root = parse(readFileSync(name, 'utf8'), 'configuration', name);
      const add = descendants(root).find((e) => e.name === 'add' && same(e.attrs.key ?? '', 'globalPackagesFolder') && e.attrs.value);
      if (add) return isAbsolute(add.attrs.value) ? add.attrs.value : resolve(add.attrs.value);
    } catch (error) {
      if (!(error instanceof Refusal)) throw error;
    }
  }
  return join(homedir(), '.nuget', 'packages');
}

// ---------------------------------------------------------------------------------------------------------------------------------
// The small XML reader: only what feed needs to find its elements and their positions. It refuses what is not well-formed.

/** The root element (configuration by default), with every element as { name, attrs, openStart, closeStart, selfClosing, children }. */
function parse(text, rootName = 'configuration', file = 'nuget.config') {
  const notWellFormed = (what) => new Refusal(`${file} is not well-formed: ${what}`);
  const top = [];
  const stack = [];
  let i = text.charCodeAt(0) === 0xfeff ? 1 : 0;
  while (true) {
    const lt = text.indexOf('<', i);
    if (lt === -1) break;
    if (text.startsWith('<!--', lt)) {
      const end = text.indexOf('-->', lt + 4);
      if (end === -1) throw notWellFormed('a comment is not closed');
      i = end + 3;
    } else if (text.startsWith('<?', lt)) {
      const end = text.indexOf('?>', lt + 2);
      if (end === -1) throw notWellFormed('a processing instruction is not closed');
      i = end + 2;
    } else if (text.startsWith('<![CDATA[', lt)) {
      const end = text.indexOf(']]>', lt);
      if (end === -1) throw notWellFormed('a CDATA section is not closed');
      i = end + 3;
    } else if (text.startsWith('<!', lt)) {
      const end = text.indexOf('>', lt);
      if (end === -1) throw notWellFormed('a declaration is not closed');
      i = end + 1;
    } else if (text.startsWith('</', lt)) {
      const match = /^<\/([^\s>]+)\s*>/.exec(text.slice(lt));
      const open = stack.pop();
      if (!match || !open || open.name !== match[1]) throw notWellFormed(`an element is not closed${open ? `: ${open.name}` : ''}`);
      open.closeStart = lt;
      i = lt + match[0].length;
    } else {
      const end = tagEnd(text, lt);
      if (end === -1) throw notWellFormed('a tag is not closed');
      const tag = text.slice(lt + 1, end);
      const selfClosing = tag.endsWith('/');
      const name = /^[^\s/>]+/.exec(tag)?.[0];
      if (!name) throw notWellFormed('a tag without a name');
      const element = { name, attrs: attributes(tag.slice(name.length)), openStart: lt, closeStart: selfClosing ? null : -1, selfClosing, children: [] };
      (stack.length ? stack[stack.length - 1].children : top).push(element);
      if (!selfClosing) stack.push(element);
      i = end + 1;
    }
  }
  if (stack.length) throw notWellFormed(`an element is not closed: ${stack[stack.length - 1].name}`);
  if (top.length !== 1 || top[0].name !== rootName) throw notWellFormed(`it has no single ${rootName} root`);
  if (top[0].selfClosing) throw notWellFormed(`the ${rootName} root is empty: write it open`);
  return top[0];
}

/** The position of the > that ends the tag opened at lt, outside quoted values; -1 when there is none. */
function tagEnd(text, lt) {
  let quote = null;
  for (let i = lt + 1; i < text.length; i += 1) {
    const c = text[i];
    if (quote) {
      if (c === quote) quote = null;
    } else if (c === '"' || c === '\'') quote = c;
    else if (c === '>') return i;
    else if (c === '<') return -1;
  }
  return -1;
}

/**
 * The attributes of an HTML tag as HTML reads them: names in lower case (TYPE is type), values quoted, unquoted (type=module) or
 * absent (defer), character references of quotes and ampersands decoded. The first of a name twice wins, as in HTML.
 */
function htmlAttributes(source) {
  const decode = (value) => value.replace(/&quot;/gi, '"').replace(/&apos;|&#39;/gi, '\'').replace(/&lt;/gi, '<').replace(/&gt;/gi, '>').replace(/&amp;/gi, '&');
  const attrs = {};
  for (const m of source.matchAll(/([^\s"'>/=]+)(?:\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'=<>`]+)))?/g)) {
    const name = m[1].toLowerCase();
    if (!(name in attrs)) attrs[name] = decode(m[2] ?? m[3] ?? m[4] ?? '');
  }
  return attrs;
}

function attributes(source) {
  const decode = (value) => value.replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&apos;/g, '\'').replace(/&amp;/g, '&');
  const attrs = {};
  for (const match of source.matchAll(/([^\s=/]+)\s*=\s*(?:"([^"]*)"|'([^']*)')/g)) attrs[match[1]] = decode(match[2] ?? match[3]);
  return attrs;
}

// ---------------------------------------------------------------------------------------------------------------------------------
// The textual edit

const lineStart = (text, pos) => text.lastIndexOf('\n', pos - 1) + 1;
/** The white space before pos on its line, or null when other text stands there. */
function indentAt(text, pos) {
  const before = text.slice(lineStart(text, pos), pos);
  return /^[ \t]*$/.test(before) ? before : null;
}

/** One level of the file's indentation: the root's first child against the root, else a tab or two spaces as the file uses. */
function indentUnit(text, root) {
  const rootIndent = indentAt(text, root.openStart) ?? '';
  const child = root.children[0];
  const childIndent = child ? indentAt(text, child.openStart) : null;
  if (childIndent && childIndent.startsWith(rootIndent) && childIndent.length > rootIndent.length) return childIndent.slice(rootIndent.length);
  return /\n\t/.test(text) ? '\t' : '  ';
}

/** The indentation of an element's entries: that of its first entry, else its own and one level. */
function childIndent(text, element, unit) {
  const first = element.children[0];
  const own = first ? indentAt(text, first.openStart) : null;
  return own ?? `${indentAt(text, element.openStart) ?? ''}${unit}`;
}

/** The lines inserted before the element's closing tag, as whole lines with the file's line ending. */
function insertBefore(text, element, lines, indent, eol) {
  if (element.selfClosing) throw new Refusal(`nuget.config has an empty ${element.name} written as one tag: write it open (<${element.name}></${element.name}>)`);
  const block = lines.map((line) => `${indent}${line}${eol}`).join('');
  const at = element.closeStart;
  if (indentAt(text, at) !== null) return { at: lineStart(text, at), text: block };
  return { at, text: `${eol}${block}` };
}

function applyInsertions(text, insertions) {
  let result = text;
  for (const { at, text: block } of [...insertions].sort((a, b) => b.at - a.at)) result = result.slice(0, at) + block + result.slice(at);
  return result;
}

process.exitCode = main(process.argv.slice(2));
