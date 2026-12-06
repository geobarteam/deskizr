#!/usr/bin/env node
// The port's checker (spec-driven kit, pack porting). Installed as <project>/scripts/port.mjs; run from anywhere, it
// works on the project it is installed in.
//
//   node scripts/port.mjs check
//
// check (BR-18): red, one line "port check: <file>: <fault>" per fault, when
//   - the reference is wrong: CLAUDE.md § Project settings, Pack value **Reference source** (`<folder> @ <full commit>`)
//     is missing or malformed; its folder does not exist, lies inside the project, is not a git repository, is not at
//     the recorded commit, or has a modified, deleted or untracked file (a file git ignores does not count); or the
//     folder is not listed in readOnlyDirs of .claude/spec-driven.json;
//   - an artefact of the port folder (Pack value **Port folder**, default _port/) that exists breaks its format: the
//     inventory's sections, ids, source paths, placeholders of its installed template and questions; the roadmap's
//     sections and Items table (ids, the harness first, the inventory covered, dependencies on earlier items, the
//     class and its justification, the deviations, the state and what it needs, the cost figures); the deviation
//     list's table (ids, item, kind, decision and its date, no empty cell before the decision); every port note
//     (<port folder>items/<id>/note.md: its sections, source paths in the original, target paths in the project, each
//     behaviour with its source and parity test, its flows (a table # | Flow | Outcome, each id W-<n> used once with
//     its steps and its outcome, or the line "- **None**: <why>" in its place, never both), its deviations known and
//     approved, and from `ported` on the four Proof lines; from `reviewed` on (`reviewed`, `accepted`) its Review: the
//     Verdict line "- **Verdict**: <verdict>, <date>, <report path>" says PARITY, or NOT WALKED with the owner's Walk-through
//     line (BR-29), and for a note with flows the Walk-through line "- **Walk-through**: <n> flows EQUIVALENT, <date>" for
//     all of them, ", by the owner" at its end when the owner wrote it after a manual validation);
//     the reference run (<port folder>reference-run.md: its
//     sections, each need's id, kind, source path, supplier, place and state, the five commands, the Proof line, its
//     questions; what the owner supplies stands outside the project and outside the original). An artefact that does
//     not exist yet is no fault;
//   - a roadmap item is beyond `todo` (`dropped` excepted) and the reference run is not green (BR-26): the artefact is
//     missing, a need is `waiting`, a command is not established, or the smoke check's result is not recorded. The
//     check reads what is recorded; it never starts the original.
// Green prints "port check: green". The original is only read: git log, rev-parse and status, and file existence.
// Exit codes: 0 green; 1 red; 2 a usage error.
//
//   node scripts/port.mjs check --close
//
// check --close (BR-20, BR-22): every fault of check, and red, one line "port check: <roadmap>: <fault>" per fault, while
// an item is not `accepted` or `dropped`, a deviation is `open`, a question for the owner has no answer, or a cost figure
// of the roadmap (an item's or a phase's agent cost, elapsed or owner time) is `pending` or empty; and while an item that
// is not `dropped` is ⚠️ and the roadmap's Status has no line "- **Security review**: <date>, <outcome or report path>"
// ("security review of <ids> not recorded"). A roadmap without such an item needs no such line. A question of the
// reference run that has no answer is red too, on the reference run's line ("port check: <reference run>: <id> is not
// answered"); the inventory's questions are not read.
//
//   node scripts/port.mjs next
//
// next (BR-19): names the first item in roadmap order that is `todo`, whose dependencies are all `reviewed`, `accepted`
// or `dropped`, and whose deviations are all approved ("next: <id> <item>"); an item that waits is skipped. An item
// whose deviation is an approved Drop is reported as to be set `dropped`, not ported. An item is named only when the
// reference run is green (BR-27): when it is not, and an item is `todo`, it exits 3 with what the reference run waits
// for (its needs that are `waiting`, its undecided questions, `reference run` when the artefact is missing or its
// commands or smoke check are not recorded), and after it the roadmap's own waits when no item is free. While an item's
// note holds the verdict NOT WALKED without the owner's Walk-through line, it names no item (BR-29): it exits 3 and lists
// that item first ("<id> manual validation of its flows"), whatever else is free, also when no item is `todo`. It reads the roadmap, the deviation
// list, the reference run and the port notes; it never writes.
// Exit codes: 0 an item is named; 1 no roadmap; 2 a usage error; 3 items are `todo` and none is free ("waiting: <ids>",
// then one line per open deviation, dependency not yet ended and undecided question; or an item waits for the owner's
// manual validation); 4 no item is `todo` and none waits for the owner's manual validation ("nothing left to port").
//
//   node scripts/port.mjs cost
//
// cost (BR-20): prints every cost row of the roadmap (the phases, then the items) with its agent cost, elapsed time and
// owner time; the totals (agent cost per unit, elapsed, owner time); and every figure that is `pending` or empty.
// Exit codes: 0 printed; 1 no roadmap; 2 a usage error.

import { spawnSync } from 'node:child_process';
import { existsSync, readdirSync, readFileSync, realpathSync, statSync } from 'node:fs';
import { basename, dirname, isAbsolute, join, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const CLAUDE_MD = 'CLAUDE.md';
const CONFIG = '.claude/spec-driven.json';
const INVENTORY_TEMPLATE = '.claude/templates/port-inventory-template.md';
const ROADMAP_TEMPLATE = '.claude/templates/port-roadmap-template.md';
const DEVIATIONS_TEMPLATE = '.claude/templates/port-deviations-template.md';
const NOTE_TEMPLATE = '.claude/templates/port-note-template.md';
const REFERENCE_RUN_TEMPLATE = '.claude/templates/port-reference-run-template.md';
const WINDOWS = process.platform === 'win32';
const CASELESS = WINDOWS;
const slashes = (path) => String(path).split('\\').join('/');

/** A path with either slash as forward slashes; on Windows a drive path in its MSYS form (/d/..., /cygdrive/d/..., /mnt/d/...) as D:/... (BR-14). */
function nativePath(path) {
  const text = slashes(path);
  if (!WINDOWS) return text;
  const drive = /^\/(?:cygdrive\/|mnt\/)?([a-zA-Z])(\/.*)?$/.exec(text);
  return drive ? `${drive[1].toUpperCase()}:${drive[2] ?? '/'}` : text;
}

/** The real form of a path: absolute (a relative one from base, the MSYS form of a Windows path read as that path), links followed through its nearest existing parent, lower case on Windows. */
function realForm(path, base) {
  const resolved = resolve(nativePath(base), nativePath(path));
  let current = resolved;
  const rest = [];
  while (!existsSync(current)) {
    const parent = dirname(current);
    if (parent === current) break;
    rest.unshift(basename(current));
    current = parent;
  }
  let real = resolved;
  try {
    if (existsSync(current)) real = join(realpathSync.native(current), ...rest);
  } catch {
    real = resolved;
  }
  return CASELESS ? real.toLowerCase() : real;
}

const under = (path, dir) => path === dir || path.startsWith(dir.endsWith(sep) ? dir : dir + sep);

/** The value of the line for a label under the heading `### Pack values`: the first text in backticks on the line that starts with the label in bold and a colon. */
function packValue(claude, label) {
  const lines = claude.split(/\r?\n/);
  const start = lines.findIndex((line) => /^### Pack values\s*$/.test(line));
  if (start === -1) return null;
  for (const line of lines.slice(start + 1)) {
    if (/^#{1,3} /.test(line)) break;
    if (line.startsWith(`- **${label}**:`)) return /`([^`]+)`/.exec(line)?.[1] ?? null;
  }
  return null;
}

function git(dir, ...args) {
  const run = spawnSync('git', ['-C', dir, ...args], { encoding: 'utf8' });
  return run.status === 0 ? run.stdout : null;
}

/** BR-18, the reference: the faults as { file, fault }, and the original's folder when it can be read. */
function checkReference(claude, config) {
  const faults = [];
  const fault = (file, text) => faults.push({ file, fault: text });
  const value = claude === null ? null : packValue(claude, 'Reference source');
  if (value === null) {
    fault(CLAUDE_MD, 'no Pack value Reference source');
    return { faults, original: null };
  }
  const parsed = /^(.+?) @ ([0-9a-f]{40})$/.exec(value.trim());
  if (!parsed) {
    fault(CLAUDE_MD, 'Reference source is not `<folder> @ <full commit>`');
    return { faults, original: null };
  }
  const [, folder, commit] = parsed;
  const absolute = isAbsolute(folder) ? folder : resolve(ROOT, folder);
  if (!existsSync(absolute) || !statSync(absolute).isDirectory()) {
    fault(CLAUDE_MD, `Reference source ${folder} does not exist`);
    return { faults, original: null };
  }
  const real = realForm(absolute, ROOT);
  if (under(real, realForm(ROOT, ROOT))) fault(CLAUDE_MD, `Reference source ${folder} lies inside the project`);
  const top = git(absolute, 'rev-parse', '--show-toplevel');
  if (top === null || realForm(top.trim(), ROOT) !== real) {
    fault(CLAUDE_MD, `Reference source ${folder} is not a git repository`);
  } else {
    const head = (git(absolute, 'rev-parse', 'HEAD') ?? '').trim();
    if (head !== commit) fault(CLAUDE_MD, `Reference source ${folder} is at ${head || 'no commit'}, not at the recorded commit ${commit}`);
    const entries = (git(absolute, 'status', '--porcelain=v1', '-z', '--untracked-files=all') ?? '').split('\0').filter(Boolean);
    for (let i = 0; i < entries.length; i += 1) {
      const code = entries[i].slice(0, 2);
      const path = entries[i].slice(3);
      if (code[0] === 'R' || code[0] === 'C') i += 1;
      if (code === '??') fault(CLAUDE_MD, `Reference source ${folder} has an untracked file \`${path}\``);
      else if (code.includes('D')) fault(CLAUDE_MD, `Reference source ${folder} has a deleted file \`${path}\``);
      else fault(CLAUDE_MD, `Reference source ${folder} has a modified file \`${path}\``);
    }
  }
  const listed = (config?.readOnlyDirs ?? []).some((dir) => under(real, realForm(dir, ROOT)));
  if (!listed) fault(CONFIG, `Reference source ${folder} is not listed in readOnlyDirs`);
  return { faults, original: absolute };
}

/** The cells of a pipe table row: trimmed, split on unescaped pipes, `\|` read as a pipe. */
function cells(line) {
  const inner = line.trim().replace(/^\|/, '').replace(/(?<!\\)\|$/, '');
  return inner.split(/(?<!\\)\|/).map((cell) => cell.trim().split('\\|').join('|'));
}

/** The sections of a Markdown text: [{ name, lines }], one per `## ` heading. */
function sections(text) {
  const found = [];
  for (const line of text.split(/\r?\n/)) {
    const heading = /^## (.+?)\s*$/.exec(line);
    if (heading) found.push({ name: heading[1], lines: [] });
    else if (found.length) found[found.length - 1].lines.push(line);
  }
  return found;
}

/** The first pipe table of a section: { header, rows } or null. */
function table(lines) {
  const start = lines.findIndex((line) => line.trimStart().startsWith('|'));
  if (start === -1) return null;
  const rows = [];
  for (const line of lines.slice(start + 2)) {
    if (!line.trimStart().startsWith('|')) break;
    rows.push(cells(line));
  }
  return { header: cells(lines[start]), rows };
}

/** The inventory's sections in order, each with its table's columns and, for the sections with ids, the id prefix. */
const INVENTORY = [
  { name: 'Reference' },
  { name: 'Projects', prefix: 'PRJ', columns: ['Id', 'Project', 'Kind', 'Source'] },
  { name: 'Dependencies', columns: ['Dependency', 'Version', 'Used for', 'Target state'] },
  { name: 'Entry points', prefix: 'EP', columns: ['Id', 'Entry point', 'Kind', 'Source'] },
  { name: 'Data model', prefix: 'D', columns: ['Id', 'Entity or table', 'What it holds', 'Source'] },
  { name: 'Features', prefix: 'F', columns: ['Id', 'Feature', 'What the user or the system can do', 'Source'] },
  { name: 'Cross-cutting', prefix: 'X', columns: ['Id', 'Concern', 'How the original does it', 'Source'] },
  { name: 'Questions', prefix: 'Q', columns: ['Id', 'Question', 'Recommended answer'] },
];

/** The placeholders of an installed template: every `<...>` text in it. */
function placeholders(rel) {
  const path = join(ROOT, rel);
  if (!existsSync(path)) return new Set();
  return new Set(readFileSync(path, 'utf8').match(/<[^<>\n]+>/g) ?? []);
}

/** The faults of a source path cell: each path in backticks must exist in the original. */
function sourceFaults(id, cell, original) {
  const paths = [...cell.matchAll(/`([^`]+)`/g)].map((m) => m[1].trim());
  if (!paths.length) return [`${id}: no source path`];
  const faults = [];
  for (const written of paths) {
    const path = written.replace(/:\d+(?:-\d+)?$/, '');
    if (/[*?]/.test(path)) faults.push(`${id}: source path \`${path}\` has a wildcard`);
    else if (original !== null) {
      const full = join(original, path);
      const isFolder = path.endsWith('/');
      if (!existsSync(full) || (isFolder && !statSync(full).isDirectory())) faults.push(`${id}: source path \`${path}\` does not exist in the original`);
    }
  }
  return faults;
}

/** The first table of the lines when its header is exactly the columns, else null. */
function headed(lines, columns) {
  const parsed = table(lines);
  return parsed && parsed.header.join('|') === columns.join('|') ? parsed : null;
}

/** A text's sections against their expected order and headers: { faults, tables }, tables by section name, each only when its header is the expected one. */
function sectionTables(text, expectedSections) {
  const faults = [];
  const tables = new Map();
  const found = sections(text);
  const names = expectedSections.map((s) => s.name);
  let highest = -1;
  for (const section of found) {
    const index = names.indexOf(section.name);
    if (index === -1) continue;
    if (index < highest) faults.push(`section ## ${section.name} stands out of order`);
    highest = Math.max(highest, index);
  }
  for (const expected of expectedSections) {
    const section = found.find((s) => s.name === expected.name);
    if (!section) {
      faults.push(`section ## ${expected.name} is missing`);
      continue;
    }
    if (!expected.columns) continue;
    const parsed = headed(section.lines, expected.columns);
    if (parsed === null) faults.push(`${expected.name}: the table's header is not | ${expected.columns.join(' | ')} |`);
    else tables.set(expected.name, parsed);
  }
  return { faults, tables };
}

/** A fault for every placeholder of the installed template that still stands in the artefact's text. */
function placeholderFaults(text, template) {
  return [...placeholders(template)].filter((placeholder) => text.includes(placeholder)).map((placeholder) => `placeholder ${placeholder} still stands`);
}

/** The ids of a cell: its comma-separated entries, trimmed, empty ones left out. */
const idList = (cell) => (cell ?? '').split(',').map((id) => id.trim()).filter(Boolean);

/** The inventory's format faults (Data): sections, tables, ids, source paths, placeholders, questions. */
function checkInventory(text, original) {
  const { faults, tables } = sectionTables(text, INVENTORY);
  const seen = new Map();
  for (const expected of INVENTORY) {
    const parsed = tables.get(expected.name);
    if (!parsed || !expected.prefix) continue;
    const idPattern = new RegExp(`^${expected.prefix}-\\d+$`);
    parsed.rows.forEach((row, i) => {
      const id = row[0] ?? '';
      if (!idPattern.test(id)) {
        faults.push(`${expected.name}: row ${i + 1} has no id`);
        return;
      }
      seen.set(id, (seen.get(id) ?? 0) + 1);
      if (expected.name === 'Questions') {
        if (!(row[2] ?? '').trim()) faults.push(`${id} has no recommended answer`);
      } else {
        faults.push(...sourceFaults(id, row[expected.columns.indexOf('Source')] ?? '', original));
      }
    });
  }
  for (const [id, count] of seen) if (count > 1) faults.push(`id ${id} is used twice`);
  faults.push(...placeholderFaults(text, INVENTORY_TEMPLATE));
  return faults;
}

/** The inventory ids a roadmap must cover: every EP-, D-, F- and X- id of the inventory's tables. */
function inventoryIds(text) {
  const { tables } = sectionTables(text, INVENTORY);
  const ids = [];
  for (const { name, prefix } of INVENTORY) {
    if (!['EP', 'D', 'F', 'X'].includes(prefix)) continue;
    const pattern = new RegExp(`^${prefix}-\\d+$`);
    for (const row of tables.get(name)?.rows ?? []) if (pattern.test(row[0] ?? '')) ids.push(row[0]);
  }
  return ids;
}

const ITEM_COLUMNS = ['#', 'Item', 'Covers', 'Depends on', 'Class', 'Why', 'Deviations', 'Risk', 'State', 'Agent cost', 'Elapsed', 'Owner time'];
/** The roadmap's sections in order, each with its table's columns. */
const ROADMAP = [
  { name: 'Items', columns: ITEM_COLUMNS },
  { name: 'Costs', columns: ['Phase', 'Start', 'End', 'Agent cost', 'Elapsed', 'Owner time'] },
  { name: 'Questions for the owner', columns: ['Id', 'Question', 'Recommended answer', 'Answer', 'Date'] },
  { name: 'Status' },
];
const ITEM_ID = /^P-\d{3}$/;
const CLASSES = ['Port', 'Redesign', 'Replace', 'Drop'];
const STATES = ['todo', 'in progress', 'ported', 'reviewed', 'accepted', 'dropped'];
const ENDED = ['reviewed', 'accepted', 'dropped'];
/** An item's cost cells and the grammar of each (Data, Formats the checker reads). */
const COST_CELLS = [
  { column: 'Agent cost', pattern: /^(pending|\d+(\.\d+)? \S+)$/, what: 'a figure with its unit or pending' },
  { column: 'Elapsed', pattern: /^(pending|\d+h \d{1,2}m)$/, what: 'hours and minutes or pending' },
  { column: 'Owner time', pattern: /^(pending|\d+h \d{1,2}m)$/, what: 'hours and minutes or pending' },
];

/** The roadmap's format faults (Data): its sections, the Items table's constraints against the inventory and the deviation list, placeholders. */
function checkRoadmap(text, inventory, deviations) {
  const { faults, tables } = sectionTables(text, ROADMAP);
  const at = (row, column) => row[ITEM_COLUMNS.indexOf(column)] ?? '';
  const index = new Map();
  const items = [];
  (tables.get('Items')?.rows ?? []).forEach((row, i) => {
    const id = row[0] ?? '';
    if (!ITEM_ID.test(id)) {
      faults.push(`Items: row ${i + 1} has no item id`);
      return;
    }
    if (index.has(id)) faults.push(`item id ${id} is used twice`);
    else index.set(id, { i, state: at(row, 'State') });
    items.push({ id, row, i });
  });
  const covered = new Set();
  for (const { id, row, i } of items) {
    const covers = idList(at(row, 'Covers'));
    for (const covering of covers) covered.add(covering);
    if (i === 0 && !covers.includes('harness')) faults.push(`the first item ${id} does not cover harness`);
    if (!at(row, 'Item')) faults.push(`${id}: no item`);
    const depends = idList(at(row, 'Depends on'));
    for (const dependency of depends) {
      if (!index.has(dependency)) faults.push(`${id}: depends on ${dependency}, which is no item`);
      else if (index.get(dependency).i >= i) faults.push(`${id}: depends on ${dependency}, which stands later`);
    }
    const cls = at(row, 'Class');
    if (!CLASSES.includes(cls)) faults.push(`${id}: class ${cls} is not Port, Redesign, Replace or Drop`);
    if (!at(row, 'Why')) faults.push(`${id}: no justification`);
    const devs = idList(at(row, 'Deviations'));
    if (CLASSES.includes(cls) && cls !== 'Port' && !devs.length) faults.push(`${id}: class ${cls} without a deviation`);
    for (const dev of devs) if (!deviations.has(dev)) faults.push(`${id}: deviation ${dev} is not in the deviation list`);
    const state = at(row, 'State');
    if (!STATES.includes(state)) {
      faults.push(`${id}: state ${state} is not todo, in progress, ported, reviewed, accepted or dropped`);
      continue;
    }
    for (const { column, pattern, what } of COST_CELLS) {
      const figure = at(row, column);
      if (!figure) {
        if (state !== 'todo') faults.push(`${id}: ${column} is empty while the state is ${state}`);
      } else if (!pattern.test(figure)) faults.push(`${id}: ${column} \`${figure}\` is not ${what}`);
    }
    if (state === 'todo') continue;
    for (const dependency of depends) {
      if (index.has(dependency) && !ENDED.includes(index.get(dependency).state)) faults.push(`${id}: state ${state} with dependency ${dependency} not reviewed, accepted or dropped`);
    }
    for (const dev of devs) {
      if (deviations.has(dev) && deviations.get(dev).decision !== 'approved') faults.push(`${id}: state ${state} with deviation ${dev} not approved`);
    }
    const approvedDrop = devs.some((dev) => deviations.get(dev)?.kind === 'Drop' && deviations.get(dev).decision === 'approved');
    if (state === 'dropped' && !approvedDrop) faults.push(`${id}: state dropped without an approved Drop`);
  }
  if (inventory !== null) {
    for (const id of inventoryIds(inventory)) if (!covered.has(id)) faults.push(`inventory id ${id} is covered by no item`);
  }
  faults.push(...placeholderFaults(text, ROADMAP_TEMPLATE));
  return faults;
}

/** The item ids of a roadmap's Items table. */
function roadmapItems(text) {
  const rows = sectionTables(text, ROADMAP).tables.get('Items')?.rows ?? [];
  return new Set(rows.map((row) => row[0] ?? '').filter((id) => ITEM_ID.test(id)));
}

const DEVIATION_COLUMNS = ['Id', 'Item', 'Kind', 'What the original does', 'What the port does instead', 'Why', 'Recommendation', 'Decision', 'Date'];
const DEVIATION_ID = /^DEV-\d+$/;
const KINDS = ['Drop', 'Replace', 'Redesign', 'Change'];
const DECISIONS = ['open', 'approved', 'rejected'];
const column = (row, name) => row[DEVIATION_COLUMNS.indexOf(name)] ?? '';

/** The deviation list's rows by id: { kind, decision }. */
function deviationRows(text) {
  const rows = new Map();
  for (const row of headed(text.split(/\r?\n/), DEVIATION_COLUMNS)?.rows ?? []) {
    const id = row[0] ?? '';
    if (DEVIATION_ID.test(id) && !rows.has(id)) rows.set(id, { kind: column(row, 'Kind'), decision: column(row, 'Decision') });
  }
  return rows;
}

/** The deviation list's format faults (Data): its table, ids, item, kind, decision and its date, empty cells before the decision, placeholders. */
function checkDeviations(text, items) {
  const parsed = headed(text.split(/\r?\n/), DEVIATION_COLUMNS);
  if (parsed === null) return [`the table's header is not | ${DEVIATION_COLUMNS.join(' | ')} |`];
  const faults = [];
  const seen = new Set();
  parsed.rows.forEach((row, i) => {
    const id = row[0] ?? '';
    if (!DEVIATION_ID.test(id)) {
      faults.push(`row ${i + 1} has no deviation id`);
      return;
    }
    if (seen.has(id)) faults.push(`id ${id} is used twice`);
    seen.add(id);
    for (const name of DEVIATION_COLUMNS.slice(1, DEVIATION_COLUMNS.indexOf('Decision'))) {
      if (!column(row, name)) faults.push(`${id}: ${name} is empty`);
    }
    const item = column(row, 'Item');
    const kind = column(row, 'Kind');
    const decision = column(row, 'Decision');
    if (item && !items.has(item)) faults.push(`${id}: item ${item} is no roadmap item`);
    if (kind && !KINDS.includes(kind)) faults.push(`${id}: kind ${kind} is not Drop, Replace, Redesign or Change`);
    if (!DECISIONS.includes(decision)) faults.push(`${id}: decision ${decision} is not open, approved or rejected`);
    else if (decision !== 'open' && !column(row, 'Date')) faults.push(`${id}: decision ${decision} without a date`);
  });
  faults.push(...placeholderFaults(text, DEVIATIONS_TEMPLATE));
  return faults;
}

/** The port note's sections in order; Behaviour has a table, Flows a table or the None line (flowFaults). */
const NOTE = [
  { name: 'Item' },
  { name: 'Source paths' },
  { name: 'Target paths' },
  { name: 'Behaviour', columns: ['Behaviour', 'Source', 'Parity test'] },
  { name: 'Flows' },
  { name: 'Deviations' },
  { name: 'Proof' },
  { name: 'Review' },
  { name: 'Questions' },
  { name: 'Cost' },
  { name: 'Lessons for the pack' },
];
/** The Proof lines an item needs from `ported` on, and the grammar of each (Data, Formats the checker reads). */
const PROOF = [
  { label: 'Reference gate', pattern: /^Verification green:/ },
  { label: 'Seen red on the port', pattern: /\S/ },
  { label: 'Item gate', pattern: /^Verification green:/ },
  { label: 'Mutation', pattern: /^(mutation: score|no mutation check for this stack$)/ },
];
const PROVEN = ['ported', 'reviewed', 'accepted'];
const FLOW_COLUMNS = ['#', 'Flow', 'Outcome'];

/**
 * The faults of the note's Flows section (Data, BR-28): its flows in a table # | Flow | Outcome, each with an id W-<n>
 * used once, its steps and its outcome; or, in the place of the table, the line `- **None**: <why>` with its reason.
 */
function flowFaults(lines) {
  const parsed = table(lines);
  if (parsed && parsed.header.join('|') !== FLOW_COLUMNS.join('|')) return [`Flows: the table's header is not | ${FLOW_COLUMNS.join(' | ')} |`];
  const rows = parsed?.rows ?? [];
  const none = lines.map((line) => /^- \*\*None\*\*:[ \t]*(.*?)\s*$/.exec(line)).find(Boolean);
  if (!rows.length && !none) return ['Flows: neither a flow nor the None line'];
  if (rows.length && none) return ['Flows: both flows and the None line'];
  if (none) {
    const reason = none[1];
    const templateText = [...placeholders(NOTE_TEMPLATE)];
    return !reason || templateText.some((placeholder) => reason.includes(placeholder)) ? ['Flows: the None line has no reason'] : [];
  }
  const faults = [];
  const seen = new Set();
  rows.forEach((row, i) => {
    const id = row[0] ?? '';
    if (!/^W-\d+$/.test(id)) faults.push(`Flows: row ${i + 1} has no id W-<n>`);
    else if (seen.has(id)) faults.push(`Flows: ${id} is used twice`);
    seen.add(id);
    if (!row[1]) faults.push(`Flows: row ${i + 1} has no steps`);
    if (!row[2]) faults.push(`Flows: row ${i + 1} has no outcome`);
  });
  return faults;
}

/** The paths in backticks of a text, a `:<line>` or `:<from>-<to>` suffix left out, that do not exist under base (a folder ends in /). */
function missingPaths(text, base) {
  return [...text.matchAll(/`([^`]+)`/g)].map((m) => m[1].trim().replace(/:\d+(?:-\d+)?$/, '')).filter((path) => {
    const full = join(base, path);
    return !existsSync(full) || (path.endsWith('/') && !statSync(full).isDirectory());
  });
}

/** The states that need the reviewer's verdict (AC-32): `reviewed` and what follows it. */
const REVIEWED = ['reviewed', 'accepted'];
const VERDICT = /^(PARITY|DIFFERENCES \(\d+\)|NOT WALKED), \d{4}-\d{2}-\d{2}, \S.*$/;
const WALK_THROUGH = /^(\d+) flows? EQUIVALENT, \d{4}-\d{2}-\d{2}(, by the owner)?$/;

/** The note's Review lines by label (Verdict, Walk-through). */
function reviewLines(lines) {
  return new Map(lines.map((line) => /^- \*\*(.+?)\*\*:[ \t]*(.*?)\s*$/.exec(line)).filter(Boolean).map((m) => [m[1], m[2]]));
}

/** The verdict of a Review section: PARITY, DIFFERENCES, NOT WALKED, or null without a well-formed Verdict line. */
function verdictOf(review) {
  const line = review.get('Verdict');
  const parsed = line === undefined ? null : VERDICT.exec(line);
  return parsed ? parsed[1].replace(/ \(\d+\)$/, '') : null;
}

/** A well-formed Walk-through line as { count, owner }, or null. */
function walkThroughOf(review) {
  const parsed = WALK_THROUGH.exec(review.get('Walk-through') ?? '');
  return parsed ? { count: Number(parsed[1]), owner: Boolean(parsed[2]) } : null;
}

/** True when the note holds the verdict NOT WALKED without the owner's Walk-through line (BR-29). */
function waitsForOwner(text) {
  const review = reviewLines(sections(text).find((s) => s.name === 'Review')?.lines ?? []);
  return verdictOf(review) === 'NOT WALKED' && !walkThroughOf(review)?.owner;
}

/**
 * The Review faults of an item `reviewed` or later (AC-32, BR-29): the Verdict line says PARITY, or NOT WALKED with the
 * owner's Walk-through line; for a note with flows the Walk-through line says EQUIVALENT for the number of its flows.
 */
function reviewFaults(lines, state, flowCount) {
  const review = reviewLines(lines);
  const verdict = verdictOf(review);
  const walk = walkThroughOf(review);
  if (verdict === 'NOT WALKED' && !walk?.owner) return [`state ${state} on NOT WALKED without the owner's Walk-through line`];
  if (verdict !== 'PARITY' && verdict !== 'NOT WALKED') return [`state ${state} without a Verdict line that says PARITY`];
  if (!walk && flowCount > 0) return [`state ${state} without a Walk-through line that says EQUIVALENT`];
  if (walk && walk.count !== flowCount) return [`Walk-through: ${walk.count} flows EQUIVALENT, the note has ${flowCount} flows`];
  return [];
}

/**
 * The port note's format faults (Data): its sections, its source and target paths, its behaviours with their tests,
 * its flows or why it has none, its deviations, from `ported` on its Proof lines, and from `reviewed` on its Review.
 */
function checkNote(text, state, original, deviations) {
  const { faults, tables } = sectionTables(text, NOTE);
  const found = sections(text);
  const body = (name) => (found.find((s) => s.name === name)?.lines ?? []).join('\n');
  if (original !== null) {
    for (const path of missingPaths(body('Source paths'), original)) faults.push(`Source paths: \`${path}\` does not exist in the original`);
  }
  for (const path of missingPaths(body('Target paths'), ROOT)) faults.push(`Target paths: \`${path}\` does not exist in the project`);
  (tables.get('Behaviour')?.rows ?? []).forEach((row, i) => {
    ['behaviour', 'source', 'parity test'].forEach((word, at) => {
      if (!row[at]) faults.push(`Behaviour: row ${i + 1} has no ${word}`);
    });
    if (original !== null) {
      for (const path of missingPaths(row[1] ?? '', original)) faults.push(`Behaviour: row ${i + 1}: \`${path}\` does not exist in the original`);
    }
  });
  const flows = found.find((s) => s.name === 'Flows');
  if (flows) faults.push(...flowFaults(flows.lines));
  if (REVIEWED.includes(state)) {
    const flowCount = flows ? (table(flows.lines)?.rows ?? []).filter((row) => /^W-\d+$/.test(row[0] ?? '')).length : 0;
    faults.push(...reviewFaults(found.find((s) => s.name === 'Review')?.lines ?? [], state, flowCount));
  }
  for (const dev of new Set(body('Deviations').match(/DEV-\d+/g) ?? [])) {
    if (!deviations.has(dev)) faults.push(`deviation ${dev} is not in the deviation list`);
    else if (deviations.get(dev).decision !== 'approved') faults.push(`deviation ${dev} is not approved`);
  }
  if (PROVEN.includes(state)) {
    const lines = new Map([...body('Proof').matchAll(/^- \*\*(.+?)\*\*:[ \t]*(.*?)\s*$/gm)].map((m) => [m[1], m[2]]));
    const templateText = [...placeholders(NOTE_TEMPLATE)];
    for (const { label, pattern } of PROOF) {
      const value = lines.get(label);
      if (value === undefined || !pattern.test(value) || templateText.some((placeholder) => value.includes(placeholder))) {
        faults.push(`state ${state} without the Proof line ${label}`);
      }
    }
  }
  return faults;
}

/** The items' states by id, from the roadmap's Items table. */
function itemStates(text) {
  const rows = sectionTables(text, ROADMAP).tables.get('Items')?.rows ?? [];
  return new Map(rows.filter((row) => ITEM_ID.test(row[0] ?? '')).map((row) => [row[0], row[ITEM_COLUMNS.indexOf('State')] ?? '']));
}

const NEED_COLUMNS = ['#', 'Need', 'Kind', 'Source', 'Supplied by', 'Where', 'State'];
const QUESTION_COLUMNS = ['Id', 'Question', 'Recommended answer', 'Answer', 'Date'];
/** The reference run's sections in order, each with its table's columns. */
const REFERENCE_RUN = [
  { name: 'Reference' },
  { name: 'Needs', columns: NEED_COLUMNS },
  { name: 'Commands' },
  { name: 'Proof' },
  { name: 'Questions', columns: QUESTION_COLUMNS },
  { name: 'Cost' },
];
const NEED_ID = /^N-\d+$/;
const NEED_KINDS = ['Build', 'Data', 'Configuration', 'Licence', 'Machine', 'External service', 'Install step'];
const SUPPLIERS = ['Claude', 'owner'];
const NEED_STATES = ['provided', 'stubbed', 'waiting', 'left out'];
const RUN_COMMANDS = ['Build', 'Reset', 'Start', 'Smoke check', 'Stop'];
const NOT_ESTABLISHED = 'not established yet';
const list = (words) => `${words.slice(0, -1).join(', ')} or ${words[words.length - 1]}`;

/**
 * The reference run as it is recorded (BR-23 to BR-25): { faults, waits }. faults are its format faults (Data). waits
 * is what keeps it from being green, as { id, what }: a need that is `waiting` under its own id, a command that is not
 * established and a missing smoke check result under `reference run`; and, only when one of these stands, each
 * undecided question under its own id. Green is no waits: an undecided question alone does not keep it from green.
 */
function readReferenceRun(text, original) {
  const { faults, tables } = sectionTables(text, REFERENCE_RUN);
  const found = sections(text);
  const lines = (name) => new Map([...(found.find((s) => s.name === name)?.lines ?? []).join('\n')
    .matchAll(/^- \*\*(.+?)\*\*:[ \t]*(.*?)\s*$/gm)].map((m) => [m[1], m[2]]));
  const waits = [];
  const undecided = [];

  const answered = new Set();
  (tables.get('Questions')?.rows ?? []).forEach((row, i) => {
    const id = row[0] ?? '';
    if (!/^Q-\d+$/.test(id)) {
      faults.push(`Questions: row ${i + 1} has no id`);
      return;
    }
    if (!(row[2] ?? '').trim()) faults.push(`${id} has no recommended answer`);
    if ((row[3] ?? '').trim()) answered.add(id);
    else undecided.push({ id, what: `${id} is undecided` });
  });

  const project = realForm(ROOT, ROOT);
  const source = original === null ? null : realForm(original, ROOT);
  const seen = new Map();
  const waiting = [];
  (tables.get('Needs')?.rows ?? []).forEach((row, i) => {
    const at = (name) => row[NEED_COLUMNS.indexOf(name)] ?? '';
    const id = at('#');
    if (!NEED_ID.test(id)) {
      faults.push(`Needs: row ${i + 1} has no id`);
      return;
    }
    seen.set(id, (seen.get(id) ?? 0) + 1);
    if (!at('Need')) faults.push(`${id}: no need`);
    if (!NEED_KINDS.includes(at('Kind'))) faults.push(`${id}: kind ${at('Kind')} is not ${list(NEED_KINDS)}`);
    faults.push(...sourceFaults(id, at('Source'), original));
    const supplier = at('Supplied by');
    if (!SUPPLIERS.includes(supplier)) faults.push(`${id}: supplier ${supplier} is not ${list(SUPPLIERS)}`);
    const state = at('State');
    if (!NEED_STATES.includes(state)) {
      faults.push(`${id}: state ${state} is not ${list(NEED_STATES)}`);
      return;
    }
    const where = at('Where');
    if (state === 'waiting') waiting.push(id);
    if (state === 'left out') {
      if (!(where.match(/\bQ-\d+\b/g) ?? []).some((question) => answered.has(question))) faults.push(`${id}: left out without an answered question`);
    } else if (supplier === 'owner') {
      // BR-24: what the owner supplies stands outside the project and outside the original, links followed.
      const place = /`([^`]+)`/.exec(where)?.[1].trim() ?? null;
      if (place === null) faults.push(`${id}: no place for what the owner supplies`);
      else if (!isAbsolute(place)) faults.push(`${id}: the owner's place \`${place}\` is not an absolute path`);
      else {
        const real = realForm(place, ROOT);
        if (under(real, project)) faults.push(`${id}: the owner's place \`${place}\` lies inside the project`);
        else if (source !== null && under(real, source)) faults.push(`${id}: the owner's place \`${place}\` lies inside the original`);
        else if (state !== 'waiting' && !existsSync(nativePath(place))) faults.push(`${id}: the owner's place \`${place}\` does not exist while the state is ${state}`);
      }
    } else if (supplier === 'Claude' && state !== 'waiting' && !where) {
      faults.push(`${id}: nothing says what makes it available`);
    }
  });
  for (const [id, count] of seen) if (count > 1) faults.push(`id ${id} is used twice`);
  for (const id of waiting) waits.push({ id, what: `${id} is waiting` });

  const commands = lines('Commands');
  const unestablished = [];
  for (const label of RUN_COMMANDS) {
    const value = commands.get(label);
    if (value === undefined) faults.push(`Commands: no line for ${label}`);
    else if (value === NOT_ESTABLISHED) unestablished.push(label);
    else if (!/^`[^`]+`$/.test(value)) faults.push(`Commands: ${label} is neither a command in backticks nor ${NOT_ESTABLISHED}`);
    if (value === undefined || value === NOT_ESTABLISHED) waits.push({ id: 'reference run', what: `the command ${label} is not established` });
  }
  const proof = lines('Proof').get('Smoke check');
  const result = proof !== undefined && /\S.*, \d{4}-\d{2}-\d{2}$/.test(proof);
  if (result) {
    // A state is never ahead of its proof: no result while something it needs is not there.
    for (const id of waiting) faults.push(`Proof: a smoke check result while ${id} is waiting`);
    for (const label of unestablished) faults.push(`Proof: a smoke check result while the command ${label} is not established`);
  } else {
    if (proof !== NOT_ESTABLISHED) faults.push(`Proof: the Smoke check line is neither a result with its date nor ${NOT_ESTABLISHED}`);
    waits.push({ id: 'reference run', what: "the smoke check's result is not recorded" });
  }
  faults.push(...placeholderFaults(text, REFERENCE_RUN_TEMPLATE));
  // Green is no need waiting, the five commands, a result (BR-25); its questions are listed only when it is not green.
  return { faults, waits: waits.length ? [...undecided, ...waits] : [], undecided: undecided.map((question) => question.id) };
}

/** What keeps the reference run from being green (BR-26, BR-27), as { id, what }; none when it is green. */
function referenceRunWaits(rel, original) {
  const text = readOrNull(rel);
  return text === null ? [{ id: 'reference run', what: `no ${rel}` }] : readReferenceRun(text, original).waits;
}

/** The port folder: the Pack value **Port folder**, default _port/, with one trailing slash. */
const portFolder = (claude) => `${slashes(claude === null ? '_port' : packValue(claude, 'Port folder') ?? '_port').replace(/\/+$/, '')}/`;

function readOrNull(rel) {
  const path = join(ROOT, rel);
  return existsSync(path) ? readFileSync(path, 'utf8') : null;
}

const SECURITY_REVIEW = /^- \*\*Security review\*\*:[ \t]*\d{4}-\d{2}-\d{2}, *\S.*$/;

/**
 * What the close needs of the roadmap (BR-20, BR-22): every item `accepted` or `dropped`, no deviation `open`, every
 * question answered, no cost figure `pending` or empty, and when an item that is not `dropped` is ⚠️ the Security review
 * line in the Status. The reference run's questions are checked in check itself.
 */
function closeFaults(roadmap, deviations) {
  const faults = [];
  const { tables } = sectionTables(roadmap, ROADMAP);
  const at = (row, name) => row[ITEM_COLUMNS.indexOf(name)] ?? '';
  const items = (tables.get('Items')?.rows ?? []).filter((row) => ITEM_ID.test(row[0] ?? ''));
  for (const row of items) {
    const state = at(row, 'State');
    if (state !== 'accepted' && state !== 'dropped') faults.push(`${row[0]} is ${state || 'without a state'}, not accepted or dropped`);
  }
  for (const [id, { decision }] of deviations) if (decision === 'open') faults.push(`${id} is open, not decided`);
  for (const row of tables.get('Questions for the owner')?.rows ?? []) {
    if (/^Q-\d+$/.test(row[0] ?? '') && !(row[3] ?? '')) faults.push(`${row[0]} is not answered`);
  }
  const costColumns = ROADMAP.find((s) => s.name === 'Costs').columns;
  const rows = [
    ...items.map((row) => ({ key: row[0], row, columns: ITEM_COLUMNS })),
    ...(tables.get('Costs')?.rows ?? []).map((row) => ({ key: row[0], row, columns: costColumns })),
  ];
  for (const { key, row, columns } of rows) {
    for (const name of FIGURES) {
      const figure = row[columns.indexOf(name)] ?? '';
      if (figure === '' || figure === 'pending') faults.push(`${key} ${name} is ${figure || 'empty'}`);
    }
  }
  // BR-22: a dropped item has no target paths to review.
  const flagged = items.filter((row) => at(row, 'Risk').includes('⚠️') && at(row, 'State') !== 'dropped').map((row) => row[0]);
  const status = sections(roadmap).find((s) => s.name === 'Status')?.lines ?? [];
  if (flagged.length && !status.some((line) => SECURITY_REVIEW.test(line.trim()))) faults.push(`security review of ${flagged.join(', ')} not recorded`);
  return faults;
}

function check(...options) {
  const unknown = options.filter((option) => option !== '--close');
  if (unknown.length) return usage();
  const close = options.includes('--close');
  const claude = readOrNull(CLAUDE_MD);
  let config = null;
  try {
    config = JSON.parse(readOrNull(CONFIG) ?? 'null');
  } catch {
    config = null;
  }
  const { faults, original } = checkReference(claude, config);
  const folder = portFolder(claude);
  const runRel = `${folder}reference-run.md`;
  const run = readOrNull(runRel);
  if (run !== null) {
    const recorded = readReferenceRun(run, original);
    faults.push(...recorded.faults.map((text) => ({ file: runRel, fault: text })));
    // BR-20: at the close, a question of the reference run is decided too.
    if (close) faults.push(...recorded.undecided.map((id) => ({ file: runRel, fault: `${id} is not answered` })));
  }
  const inventoryRel = `${folder}inventory.md`;
  const inventory = readOrNull(inventoryRel);
  if (inventory !== null) faults.push(...checkInventory(inventory, original).map((text) => ({ file: inventoryRel, fault: text })));
  const roadmapRel = `${folder}roadmap.md`;
  const deviationsRel = `${folder}deviations.md`;
  const roadmap = readOrNull(roadmapRel);
  const deviations = readOrNull(deviationsRel);
  if (roadmap !== null) {
    const rows = deviations === null ? new Map() : deviationRows(deviations);
    faults.push(...checkRoadmap(roadmap, inventory, rows).map((text) => ({ file: roadmapRel, fault: text })));
    // BR-26: no item is beyond todo before the original runs; a dropped item never needed it.
    const started = [...itemStates(roadmap)].filter(([, state]) => STATES.includes(state) && state !== 'todo' && state !== 'dropped');
    const waits = started.length ? referenceRunWaits(runRel, original) : [];
    if (waits.length) {
      const missing = waits.map((wait) => wait.what).join('; ');
      for (const [id, state] of started) faults.push({ file: roadmapRel, fault: `${id} is ${state} and the reference run is not green: ${missing}` });
    }
    if (close) faults.push(...closeFaults(roadmap, rows).map((text) => ({ file: roadmapRel, fault: text })));
  } else if (close) {
    faults.push({ file: roadmapRel, fault: 'no roadmap: the close needs one' });
  }
  if (deviations !== null) {
    const items = roadmap === null ? new Set() : roadmapItems(roadmap);
    faults.push(...checkDeviations(deviations, items).map((text) => ({ file: deviationsRel, fault: text })));
  }
  const itemsDir = join(ROOT, `${folder}items`);
  if (existsSync(itemsDir)) {
    const states = roadmap === null ? new Map() : itemStates(roadmap);
    const rows = deviations === null ? new Map() : deviationRows(deviations);
    for (const id of readdirSync(itemsDir).sort()) {
      const noteRel = `${folder}items/${id}/note.md`;
      const note = readOrNull(noteRel);
      if (note !== null) faults.push(...checkNote(note, states.get(id), original, rows).map((text) => ({ file: noteRel, fault: text })));
    }
  }
  if (!faults.length) {
    console.log('port check: green');
    return 0;
  }
  for (const { file, fault } of faults) console.log(`port check: ${file}: ${fault}`);
  return 1;
}

/**
 * next (BR-19): the first item in roadmap order that is todo, whose dependencies are all reviewed, accepted or dropped,
 * and whose deviations are all approved; an approved Drop is reported as to be set dropped, not ported. When items are
 * todo and none is free, exit 3 with what they wait for and every undecided question; when none is todo, exit 4, unless an
 * item waits for the owner's manual validation (BR-29): then exit 3 naming it.
 */
function next() {
  const folder = portFolder(readOrNull(CLAUDE_MD));
  const roadmap = readOrNull(`${folder}roadmap.md`);
  if (roadmap === null) {
    console.log(`port next: no roadmap at ${folder}roadmap.md: plan-roadmap writes it`);
    return 1;
  }
  const deviationsText = readOrNull(`${folder}deviations.md`);
  const deviations = deviationsText === null ? new Map() : deviationRows(deviationsText);
  const { tables } = sectionTables(roadmap, ROADMAP);
  const at = (row, name) => row[ITEM_COLUMNS.indexOf(name)] ?? '';
  const items = (tables.get('Items')?.rows ?? []).filter((row) => ITEM_ID.test(row[0] ?? ''));
  const states = new Map(items.map((row) => [row[0], at(row, 'State')]));
  const todo = items.filter((row) => at(row, 'State') === 'todo');
  // BR-29: no item is named while an item waits for the owner's manual validation of its flows, also when none is todo.
  const itemsDir = join(ROOT, `${folder}items`);
  const validations = (existsSync(itemsDir) ? readdirSync(itemsDir).sort() : [])
    .filter((id) => { const note = readOrNull(`${folder}items/${id}/note.md`); return note !== null && waitsForOwner(note); });
  const ownerLines = () => validations.map((id) => `- ${id}: NOT WALKED: the owner walks its flows in both applications and writes the Walk-through line, by the owner`);
  if (!todo.length) {
    if (validations.length) {
      console.log(`waiting: ${validations.map((id) => `${id} manual validation of its flows`).join(', ')}`);
      for (const line of ownerLines()) console.log(line);
      return 3;
    }
    console.log('nothing left to port');
    return 4;
  }
  // BR-27: an item is named only when the reference run is green.
  const runWaits = referenceRunWaits(`${folder}reference-run.md`, null);
  const waits = [];
  let free = false;
  for (const row of todo) {
    const id = row[0];
    const reasons = [];
    for (const dependency of idList(at(row, 'Depends on'))) {
      const state = states.get(dependency);
      if (!ENDED.includes(state)) reasons.push({ id: dependency, line: `- ${id}: dependency ${dependency} is ${state ?? 'no item'}` });
    }
    const devs = idList(at(row, 'Deviations'));
    for (const dev of devs) {
      const decision = deviations.get(dev)?.decision;
      if (decision !== 'approved') reasons.push({ id: dev, line: `- ${id}: deviation ${dev} is ${decision || 'not in the deviation list'}` });
    }
    if (!reasons.length && runWaits.length) {
      free = true;
      break;
    }
    if (!reasons.length && validations.length) {
      free = true;
      break;
    }
    if (!reasons.length) {
      const drop = devs.find((dev) => deviations.get(dev).kind === 'Drop');
      console.log(drop
        ? `next: ${id} ${at(row, 'Item')}: Drop ${drop} is approved: set it \`dropped\`, do not port it`
        : `next: ${id} ${at(row, 'Item')}`);
      return 0;
    }
    waits.push(...reasons);
  }
  // The roadmap's own waits count only when no item is free: a free item waits for the reference run alone.
  if (free) waits.length = 0;
  else {
    const questions = (tables.get('Questions for the owner')?.rows ?? []).filter((row) => /^Q-\d+$/.test(row[0] ?? '') && !(row[3] ?? ''));
    for (const row of questions) waits.push({ id: row[0], line: `- ${row[0]}: undecided` });
  }
  const kind = (id) => [/^DEV-/, /^P-/, /^Q-/].findIndex((prefix) => prefix.test(id));
  const number = (id) => Number(id.replace(/^\D+-/, ''));
  const runKind = (id) => [/^reference run$/, /^N-/, /^Q-/].findIndex((prefix) => prefix.test(id));
  const runIds = [...new Set(runWaits.map((wait) => wait.id))].sort((a, b) => runKind(a) - runKind(b) || number(a) - number(b));
  const ids = [...new Set(waits.map((wait) => wait.id))].sort((a, b) => kind(a) - kind(b) || number(a) - number(b));
  const owner = validations.map((id) => `${id} manual validation of its flows`);
  console.log(`waiting: ${[...new Set([...owner, ...runIds, ...ids])].join(', ')}`);
  for (const line of ownerLines()) console.log(line);
  for (const wait of runWaits) console.log(`- reference run: ${wait.what}`);
  for (const line of new Set(waits.map((wait) => wait.line))) console.log(line);
  return 3;
}

const FIGURES = ['Agent cost', 'Elapsed', 'Owner time'];
const minutes = (figure) => {
  const parsed = /^(\d+)h (\d{1,2})m$/.exec(figure);
  return parsed ? Number(parsed[1]) * 60 + Number(parsed[2]) : null;
};
const hours = (total) => `${Math.floor(total / 60)}h ${String(total % 60).padStart(2, '0')}m`;

/** The agent cost figures added per unit, in the order the units first appear: "5.50 USD, 0.15 EUR", or none. */
function agentTotal(figures) {
  const units = new Map();
  for (const figure of figures) {
    const parsed = /^(\d+)(?:\.(\d+))? (\S+)$/.exec(figure);
    if (!parsed) continue;
    const [, whole, fraction = '', unit] = parsed;
    if (!units.has(unit)) units.set(unit, []);
    units.get(unit).push({ whole, fraction });
  }
  if (!units.size) return 'none';
  return [...units].map(([unit, amounts]) => {
    const decimals = Math.max(...amounts.map((a) => a.fraction.length));
    const sum = amounts.reduce((total, a) => total + BigInt(a.whole + a.fraction.padEnd(decimals, '0')), 0n);
    const digits = sum.toString().padStart(decimals + 1, '0');
    const figure = decimals ? `${digits.slice(0, -decimals)}.${digits.slice(-decimals)}` : digits;
    return `${figure} ${unit}`;
  }).join(', ');
}

/** cost (BR-20): every cost row of the roadmap (the phases, then the items), the three totals, and every pending or empty figure. */
function cost() {
  const rel = `${portFolder(readOrNull(CLAUDE_MD))}roadmap.md`;
  const roadmap = readOrNull(rel);
  if (roadmap === null) {
    console.log(`port cost: no roadmap at ${rel}: plan-roadmap writes it`);
    return 1;
  }
  const { tables } = sectionTables(roadmap, ROADMAP);
  const costColumns = ROADMAP.find((s) => s.name === 'Costs').columns;
  const figuresOf = (row, columns) => FIGURES.map((name) => row[columns.indexOf(name)] ?? '');
  const rows = [
    ...(tables.get('Costs')?.rows ?? []).map((row) => ({ key: row[0], name: row[0], figures: figuresOf(row, costColumns) })),
    ...(tables.get('Items')?.rows ?? []).filter((row) => ITEM_ID.test(row[0] ?? ''))
      .map((row) => ({ key: row[0], name: `${row[0]} ${row[ITEM_COLUMNS.indexOf('Item')] ?? ''}`, figures: figuresOf(row, ITEM_COLUMNS) })),
  ];
  console.log(`port cost: ${rel}`);
  const pending = [];
  for (const { key, name, figures } of rows) {
    const [agent, elapsed, owner] = figures.map((figure) => figure || 'empty');
    console.log(`${name}: agent cost ${agent}, elapsed ${elapsed}, owner time ${owner}`);
    figures.forEach((figure, i) => {
      if (figure === '' || figure === 'pending') pending.push(`- ${key} ${FIGURES[i]}: ${figure || 'empty'}`);
    });
  }
  const sum = (i) => rows.reduce((total, row) => total + (minutes(row.figures[i]) ?? 0), 0);
  console.log(`total agent cost: ${agentTotal(rows.map((row) => row.figures[0]))}`);
  console.log(`total elapsed: ${hours(sum(1))}`);
  console.log(`total owner time: ${hours(sum(2))}`);
  console.log(`pending figures: ${pending.length || 'none'}`);
  for (const line of pending) console.log(line);
  return 0;
}

function usage() {
  console.error('usage: node scripts/port.mjs check [--close]|next|cost');
  return 2;
}

const COMMANDS = { check, next, cost };
const command = COMMANDS[process.argv[2]];
process.exit(command ? command(...process.argv.slice(3)) : usage());
