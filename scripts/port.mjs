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
//     approved, and from `ported` on the four Proof lines (Seen red on the port: a failure's message, or "not seen red:
//     DEV-<n> keeps behaviour the port already has (`<test>`)" for a test never seen failing, its DEV in the note's
//     Deviations, kit 3.24.0; or, last, "not seen red: `<test>` had no run on the port before its code; its in-process
//     twin `<test>` failed with <message>", kit 3.25.0; kit 3.28.0: in a note with a Tests section, a table Parity test |
//     In-process twin | Behaviour, the Seen red line names every test it lists, joined by "; ", each exactly once as
//     "`<test>` assertion failed: <message>" (the only form for a twin), "`<test>` red because the page is missing:
//     <message>", "... the route is missing: <message>", or in the deviation form; anything else is a fault; a note
//     without a Tests section is read in the older forms and named on one line); from `reviewed` on (`reviewed`, `accepted`) its Review: the
//     Verdict line "- **Verdict**: <verdict>, <date>, <report path>" says PARITY, or NOT WALKED with the owner's Walk-through
//     line (BR-29), and for a note with flows the Walk-through line "- **Walk-through**: <n> flows EQUIVALENT, <date>" for
//     all of them, ", by the owner" at its end when the owner wrote it after a manual validation; a walk record under
//     Review, the table "Flow | Original | Port | Equivalent", holds a row for every flow, and a note with flows and no
//     walk record is named on one line, not faulted: LessonsLearnedDeskizr BR-14);
//     the reference run (<port folder>reference-run.md: its
//     sections, each need's id, kind, source path, supplier, place and state, the five commands, the Proof line, its
//     questions; what the owner supplies stands outside the project and outside the original; a need `scripted` names
//     its script under <port folder>reference/, and the script exists; a need "off in the original" is `provided` by
//     Claude; the optional section Scripts not run yet holds, per command label, a script whose command is not under
//     Commands yet (kit 3.4.0)). Kit 3.5.0: a source reference's lines (`path:<line>`, `path:<from>-<to>`) exist in its
//     file, in the inventory, the reference run, the port notes and the deviation list's What the original does; a
//     placeholder in code (a code span or a fenced code block) is code, unless it is the template's own code span left
//     as it is; every id an artefact names (PRJ-, EP-, D-, F-, X-, N-, P-, DEV-, Q-) exists in the artefact that defines
//     it; the inventory's projects and features carry Size (S, M or L) and Risk (⚠️ or empty), and its Cost section the
//     analysis's cost; the roadmap's Size (S, M, L, - for a Drop), every id an item covers is the inventory's, an item
//     covering a ⚠️ row is ⚠️; a deviation names one item, several, or `all`, each named item lists it, and an item waits
//     for each deviation that names it; the reference run's Parity data line, and when it names a data set the Seeded
//     data line of Proof. Kit 3.5.1: a header that is not the expected one is named with its missing and unexpected
//     columns, and the faults that only follow from an unreadable Items table are left out; a missing ## Cost of the
//     inventory is told its five lines; a PRJ- id is covered only by a Drop, of a project no other row of the inventory
//     refers to (no source path of theirs in the project's folder, or holding it; kit 3.7.0: in it, not holding it, and
//     a file that lists projects is a file); a Drop is never port-wide (`all`).
//     Kit 3.6.0: a question of another artefact, `inventory Q-12`, `reference run Q-5`, `roadmap Q-3`, is resolved in
//     the artefact it names, and an unresolved bare question is told that form; a folder is written with its trailing
//     /, and a project's folder is matched however it is written (with or without /, or by its project file); every
//     cost figure has one grammar, with `not recorded`, the roadmap's Costs rows included; fault lines name their
//     repair; a fault that only follows from a defining table that cannot be read is left out.
//     Kit 3.6.1: a need `left out` names an answered question of the reference run itself in Where, bare or
//     `reference run Q-<n>`; another artefact's question (`inventory Q-1`) does not count.
//     An artefact that does not exist yet is no fault;
//   - a roadmap item is beyond `todo` (`dropped` excepted) and the reference run is not green (BR-26): the artefact is
//     missing, a need is `waiting` or `scripted`, a command is not established, or the smoke check's result is not
//     recorded. The check reads what is recorded; it never starts the original.
// Green prints "port check: green". A green check is about form: when the reference run is not green, green prints one
// more line, "port check: the reference run is not green, waiting: <ids>", and still exits 0 (kit 3.4.0). The original is
// only read: git log, rev-parse and status, and file existence.
// PortLessons BR-23 (kit 3.22.0): an item `in progress` with an open deviation (one found mid-way, proposed with Decision
// `open`) is no fault: check prints "port check: <id> is in progress, waiting for the owner on <DEV ids>" and still exits
// 0; from `ported` on it is a fault as before. An empty Decision is a fault that says to write `open`. An empty cost cell
// of an item beyond `todo` names its repair, `pending`.
// PortLessons BR-30 (kit 3.26.0), the porting rule's BR-30: when the stack pack installs a version check,
// scripts/port-versions.mjs, check runs it (it prints one JSON object: { checked, solution, faults: [{ where, kind, name,
// current, latest, framework }], newer, unchecked } or { checked: false, reason }) and reports each library that is not at
// the latest stable version its target supports, and each prerelease, as a fault of the solution, "port check: <solution>:
// <where>: <what> (BR-30): <repair>", unless a line of the roadmap or of the Pack values reads "<name> <version> held back
// by DEV-<n>" at the version found and the deviation is approved. The target itself is fixed by the Project settings and
// never judged (kit 3.27.1): a library whose newer version needs a newer target is no fault, one line says so. When the
// version check cannot run (no network to the feed, no tool chain), check prints "port check: versions not checked: <why>",
// and for a library it cannot judge "port check: versions not checked: <where>: <name> <version>: <why>", and does not fail
// on that alone.
// LessonsLearnedDeskizr BR-22 (slice 8, Q-8, the owner, 2026-12-17): an outdated stable package is never a fault, so no
// merge fails on one. Not yet tried, it is a notice, "port check: outdated (notice): <package> <version> -> <latest>: not
// tried; `node scripts/port.mjs upgrade` upgrades it when the gates stay green"; costly (its row in the roadmap's
// `## Package upgrades`, From and To the versions found) with no ruling, a warning, "port check: costly upgrade (warning, a
// question for the owner): <package> <version> -> <latest>: <n> build errors in <m> files, <k> failing tests; rule it in
// the roadmap's Package upgrades"; held back by an approved deviation (its Ruling, or a line outside that section), ruled
// later with a date not reached, or ruled upgrade now, one line, no fault. A prerelease stays a fault.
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
// answered"); the inventory's questions are not read. LessonsLearnedDeskizr BR-22: red, on the roadmap's line, for an
// outdated package not yet tried ("<package> <version> -> <latest> is not tried: run node scripts/port.mjs upgrade") and
// for a costly one without a ruling ("... is a costly upgrade without a ruling: rule it in the roadmap's Package upgrades
// (upgrade now, held back by DEV-<n>, or later <date>)"): both are undecided questions of the close.
//
//   node scripts/port.mjs next
//
// next (BR-19): names the first item in roadmap order that is `todo`, whose dependencies are all `reviewed`, `accepted`
// or `dropped`, and whose deviations are all approved ("next: <id> <item>"); an item that waits is skipped. An item
// whose own class is Drop, with its approved Drop, is reported as to be set `dropped`, not ported; an approved Drop an
// item of another class lists drops that part of it, and the item is named to port without it. An item is named only when the
// reference run is green (BR-27): when it is not, and an item is `todo`, it exits 3 with what the reference run waits
// for (its needs that are `waiting`, its undecided questions, `reference run` when the artefact is missing or its
// commands or smoke check are not recorded), and after it the roadmap's own waits when no item is free. While an item's
// note holds the verdict NOT WALKED without the owner's Walk-through line, it names no item (BR-29): it exits 3 and lists
// that item first ("<id> manual validation of its flows"), whatever else is free, also when no item is `todo`. It reads the roadmap, the deviation
// list, the reference run and the port notes; it never writes.
// Without a roadmap it exits 1 and, when the reference run is not green, also names what it waits for, as above.
// Kit 3.5.1: a table it reads that cannot be read (the roadmap's Items or Questions for the owner, the deviation table,
// the reference run's Needs or Questions) is never taken as empty: it exits 1, one line per table, "port next: <file>:
// the <table> table cannot be read: run node scripts/port.mjs check". check names what is wrong with the header.
// Exit codes: 0 an item is named; 1 no roadmap; 2 a usage error; 3 items are `todo` and none is free ("waiting: <ids>",
// then, kit 3.5.0, "to decide by the owner:" with each open deviation and undecided question once and the items it holds
// back, then "first in line: <id> <item>" with what that item waits for; or an item waits for the owner's manual
// validation); 4 no item is `todo` and none waits for the owner's manual validation ("nothing left to port"). An item
// waits for each deviation it lists or that names it, for a port-wide one, and for an undecided question its row names.
// PortLessons BR-23 (kit 3.22.0): an open deviation also holds back each item `in progress` that it concerns, named as
// "<id> (in progress)"; with no item `todo` and such an item, it exits 3 with those deviations, not 4.
//
//   node scripts/port.mjs cost
//
// cost (BR-20): prints every cost row of the roadmap (the phases, then the items) with its agent cost, elapsed time and
// owner time; the totals (agent cost per unit, elapsed, owner time); and every figure that is `pending` or empty. Kit
// 3.5.0: the row `analyse` takes each figure the inventory's Cost holds; check --close reads it the same way. Kit 3.5.1:
// when the roadmap's Items or Costs table cannot be read it exits 1, one line per table, "port cost: <file>: the <table>
// table cannot be read: run node scripts/port.mjs check", and leaves no row out silently. Kit 3.6.0: a total over
// pending or empty figures says so ("pending, <n> of <m> figures pending or empty", or "<sum> so far, ..."), and a
// figure `not recorded` is left out of it and counted.
// Exit codes: 0 printed; 1 no roadmap, or a table that cannot be read; 2 a usage error.
//
//   node scripts/port.mjs step <id> [build|evidence|walk|verify]
//
// step (LessonsLearnedDeskizr BR-6): an item runs as four steps, each its own run (and job), in this order: build (up to
// the item gate green), evidence (the mutation check and the feature gate), walk (the parity review), verify (an
// independent check of the proof lines). Without a step it prints the item's next one, read from its note's lines:
// build needs Proof's Reference gate, Seen red on the port and Item gate; evidence Proof's Mutation and Feature gate
// ("- **Feature gate**: Verification green: ..."); walk the Review that `reviewed` needs (Verdict PARITY, or NOT WALKED with
// the owner's Walk-through line, and the Walk-through line for a note with flows); verify the Review line "- **Verified**:
// green, <date>, <what ran>". It prints the first step whose lines do not stand, or `done`; an item without a note, or a
// note from before the step lines, starts at the first missing line. With a step it prints that step when every earlier
// one is proven, and otherwise refuses it: "step `<step>` of `<id>` needs `<earlier step>` first: `<missing proof line>`".
// It only reads. Exit codes: 0 printed; 1 refused, no roadmap, or an id the roadmap does not hold; 2 a usage error.
//
//   node scripts/port.mjs upgrade
//
// upgrade (LessonsLearnedDeskizr BR-20, BR-21, slice 8): the stack's version check names the outdated stable packages;
// upgrade tries them all at once at their latest stable version for the target, through the stack's trial
// (scripts/port-versions.mjs --trial <package>=<version> ...: it sets the versions, runs the build and the feature gate,
// and undoes them on red), then the port check. All green: each is cheap and stays in the working tree, "upgrade: cheap:
// <package> <from> -> <to> (build, feature gate and port check green)". Red: one at a time, in the version check's order,
// each on top of the ones kept; a package red on its own is costly, "upgrade: costly: <package> <from> -> <to>: <n> build
// errors in <m> files, <k> failing tests; undone, written to the roadmap for the owner", its row in `## Package upgrades`
// (Package | From | To | Tried | Estimated rework | Ruling; Tried the date and the commit; the rework the trial's build
// errors with their files and its failing tests). A package whose row there has the same From and To is not tried again;
// a newer release is, and its row is replaced (an earlier Ruling kept only when it holds the package back at its version
// by an approved deviation). A package held back by an approved deviation on a line outside that section is skipped.
// Apart from the cheap upgrades the tree is left as found. A trial that cannot run (no version check installed, no SDK,
// no feed) changes nothing: "upgrade: not tried: <reason>". It starts only on a green port check.
// Exit codes: 0 done; 1 no roadmap, or the port check red before any upgrade; 2 a usage error.

import { spawnSync } from 'node:child_process';
import { existsSync, readdirSync, readFileSync, realpathSync, rmSync, statSync, writeFileSync } from 'node:fs';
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
  // Kit 3.5.0: a project and a feature carry their size (S, M or L) and the security flag (⚠️ or empty).
  { name: 'Projects', prefix: 'PRJ', columns: ['Id', 'Project', 'Kind', 'Size', 'Risk', 'Source'], values: { template: INVENTORY_TEMPLATE, section: 'Projects' } },
  { name: 'Dependencies', columns: ['Dependency', 'Version', 'Used for', 'Target state'] },
  { name: 'Entry points', prefix: 'EP', columns: ['Id', 'Entry point', 'Kind', 'Source'] },
  { name: 'Data model', prefix: 'D', columns: ['Id', 'Entity or table', 'What it holds', 'Source'] },
  { name: 'Features', prefix: 'F', columns: ['Id', 'Feature', 'What the user or the system can do', 'Size', 'Risk', 'Source'], values: { template: INVENTORY_TEMPLATE, section: 'Projects' } },
  { name: 'Cross-cutting', prefix: 'X', columns: ['Id', 'Concern', 'How the original does it', 'Source'] },
  { name: 'Questions', prefix: 'Q', columns: ['Id', 'Question', 'Recommended answer'] },
  // Kit 3.5.0: the analysis's cost row stands in the inventory itself (BR-9).
  { name: 'Cost' },
];
const INVENTORY_SIZES = ['S', 'M', 'L'];
const RISK = '⚠️';
/**
 * Kit 3.6.0 (Data, Cost figure): one grammar for every cost figure, the inventory's Cost lines and the roadmap's Items
 * and Costs alike. `not recorded` says a figure was not recorded and never will be: it is decided, so the close accepts
 * it, and `cost` leaves it out of its total and counts it.
 */
const NOT_RECORDED = 'not recorded';
const COST_GRAMMAR = {
  Start: { pattern: /^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}|not recorded)$/, what: 'a date and a time or not recorded' },
  End: { pattern: /^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}|not recorded)$/, what: 'a date and a time or not recorded' },
  Elapsed: { pattern: /^(pending|not recorded|\d+h \d{1,2}m)$/, what: 'hours and minutes, pending or not recorded' },
  'Agent cost': { pattern: /^(pending|not recorded|\d+(\.\d+)? \S+)$/, what: 'a figure with its unit, pending or not recorded' },
  'Owner time': { pattern: /^(pending|not recorded|\d+h \d{1,2}m)$/, what: 'hours and minutes, pending or not recorded' },
};
/** The five lines of a Cost section and the grammar of each; an empty value is allowed until the close. */
const COST_LINES = ['Start', 'End', 'Elapsed', 'Agent cost', 'Owner time'].map((label) => ({ label, ...COST_GRAMMAR[label] }));

/** The labelled lines `- **<Label>**: <value>` of a section, by label. */
function labelledLines(text, name) {
  const body = (sections(text).find((s) => s.name === name)?.lines ?? []).join('\n');
  return new Map([...body.matchAll(/^- \*\*(.+?)\*\*:[ \t]*(.*?)\s*$/gm)].map((m) => [m[1], m[2]]));
}

/** The faults of a Cost section's five lines: each stands, and holds its grammar, a placeholder or nothing yet. */
function costLineFaults(text) {
  const values = labelledLines(text, 'Cost');
  const faults = [];
  for (const { label, pattern, what } of COST_LINES) {
    const value = values.get(label);
    if (value === undefined) faults.push(`Cost: no line for ${label}`);
    else if (value && !/<[^<>]+>/.test(value) && !pattern.test(value)) faults.push(`Cost: ${label} \`${value}\` is not ${what}`);
  }
  return faults;
}

/** The placeholders of an installed template: every `<...>` text in it. */
function placeholders(rel) {
  const path = join(ROOT, rel);
  if (!existsSync(path)) return new Set();
  return new Set(readFileSync(path, 'utf8').match(/<[^<>\n]+>/g) ?? []);
}

const CODE_BLOCK = /^[ \t]*```[^\n]*\n[\s\S]*?^[ \t]*```[^\n]*$/gm;
const CODE_SPAN = /`[^`\n]+`/g;

/**
 * Kit 3.5.0: a text without its code. Code is written in backticks, so a fenced code block and a code span are left out;
 * a code span whose text is one of the kept ones stays (the template's own code span left as it is, such as
 * `<the full commit>`, is still a placeholder).
 */
function withoutCode(text, kept = new Set()) {
  return text.replace(CODE_BLOCK, '').replace(CODE_SPAN, (span) => (kept.has(span) ? span : ''));
}

/** A path as it is written in backticks, its `:<line>` or `:<from>-<to>` read apart: { path, from, to } (from null without lines). */
function splitReference(written) {
  const parsed = /^(.*?):(\d+)(?:-(\d+))?$/.exec(written);
  if (!parsed) return { path: written, from: null, to: null };
  return { path: parsed[1], from: Number(parsed[2]), to: Number(parsed[3] ?? parsed[2]) };
}

/** The number of lines of a file: a last line break ends the last line, it does not start one. */
function lineCount(file) {
  const text = readFileSync(file, 'utf8');
  if (!text) return 0;
  return text.split(/\r?\n/).length - (/\r?\n$/.test(text) ? 1 : 0);
}

/**
 * The fault of one path in backticks under base, or null (kit 3.5.0, BR-18): the path exists (a folder ends in /), and
 * its lines, when it names some, are a range (it starts at line 1 or later and does not end before it starts) that the
 * file has. where is "in the original" or "in the project".
 */
function referenceFault(written, base, where) {
  const { path, from, to } = splitReference(written);
  const full = join(base, path);
  if (!existsSync(full) || (path.endsWith('/') && !statSync(full).isDirectory())) return `\`${path}\` does not exist ${where}`;
  // Kit 3.6.0: a folder is written with its trailing slash, the form analyse-source prescribes.
  if (from === null) return statSync(full).isDirectory() && !path.endsWith('/') && path !== '' ? `\`${path}\` is a folder: write it with a trailing /, \`${path}/\`` : null;
  if (statSync(full).isDirectory()) return `\`${written}\` names lines of a folder`;
  if (from < 1 || to < from) return `\`${written}\` is no line range: it starts at line 1 or later and does not end before it starts`;
  const count = lineCount(full);
  return to > count ? `\`${written}\` names line ${to}, and the file has ${count} line${count === 1 ? '' : 's'}` : null;
}

/** The faults of a source path cell: each path in backticks must exist in the original, and so must the lines it names. */
function sourceFaults(id, cell, original) {
  const paths = [...cell.matchAll(/`([^`]+)`/g)].map((m) => m[1].trim());
  if (!paths.length) return [`${id}: no source path`];
  const faults = [];
  for (const written of paths) {
    const path = splitReference(written).path;
    if (/[*?]/.test(path)) faults.push(`${id}: source path \`${path}\` has a wildcard`);
    else if (original !== null) {
      const fault = referenceFault(written, original, 'in the original');
      if (fault) faults.push(`${id}: source path ${fault}`);
    }
  }
  return faults;
}

/** The first table of the lines when its header is exactly the columns, else null. */
function headed(lines, columns) {
  const parsed = table(lines);
  return parsed && parsed.header.join('|') === columns.join('|') ? parsed : null;
}

const plural = (word, names) => `${word}${names.length === 1 ? '' : 's'} ${names.join(', ')}`;

/**
 * Kit 3.5.1: why a table's header is not the expected one, as one text, or null when there is no table: the columns
 * missing, the columns not expected, or, with the same columns, their order.
 */
function headerDifference(lines, columns, values = null) {
  const parsed = table(lines);
  if (parsed === null) return null;
  const missing = columns.filter((name) => !parsed.header.includes(name));
  const unexpected = parsed.header.filter((name) => !columns.includes(name));
  const parts = [];
  if (missing.length) parts.push(plural('missing column', missing));
  if (unexpected.length) parts.push(plural('unexpected column', unexpected));
  // Kit 3.6.0: a missing column whose values the template defines (Size, Risk) says where.
  const defined = values === null ? [] : missing.filter((name) => VALUED_COLUMNS.includes(name));
  if (defined.length) parts.push(`the values of ${defined.join(' and ')} are defined in ${values.template}, under ## ${values.section}`);
  return parts.length ? parts.join('; ') : 'the columns stand in another order';
}
const VALUED_COLUMNS = ['Size', 'Risk'];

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
      if (!expected.optional) faults.push(`section ## ${expected.name} is missing`);
      continue;
    }
    if (!expected.columns) continue;
    const parsed = headed(section.lines, expected.columns);
    if (parsed === null) {
      faults.push(`${expected.name}: the table's header is not | ${expected.columns.join(' | ')} |`);
      const difference = headerDifference(section.lines, expected.columns, expected.values ?? null);
      if (difference) faults.push(`${expected.name}: ${difference}`);
    } else tables.set(expected.name, parsed);
  }
  return { faults, tables };
}

/**
 * A fault for every placeholder of the installed template that still stands in the artefact's text. Kit 3.5.0: angle
 * brackets in code (a code span or a fenced code block) are code, not a placeholder; only a code span the template
 * itself holds with a placeholder in it, left as it is, still counts.
 */
function placeholderFaults(text, template) {
  const path = join(ROOT, template);
  const templateText = existsSync(path) ? readFileSync(path, 'utf8') : '';
  const kept = new Set((templateText.match(CODE_SPAN) ?? []).filter((span) => /<[^<>\n]+>/.test(span)));
  const prose = withoutCode(text, kept);
  return [...placeholders(template)].filter((placeholder) => prose.includes(placeholder)).map((placeholder) => `placeholder ${placeholder} still stands`);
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
      if (expected.columns.includes('Size')) {
        const size = row[expected.columns.indexOf('Size')] ?? '';
        const risk = row[expected.columns.indexOf('Risk')] ?? '';
        if (!INVENTORY_SIZES.includes(size) && !/^<.*>$/.test(size)) faults.push(`${id}: size ${size} is not S, M or L`);
        if (risk !== '' && risk !== RISK && !/^<.*>$/.test(risk)) faults.push(`${id}: risk ${risk} is not ⚠️ or empty`);
      }
    });
  }
  for (const [id, count] of seen) if (count > 1) faults.push(`id ${id} is used twice`);
  if (sections(text).some((s) => s.name === 'Cost')) faults.push(...costLineFaults(text));
  else {
    // Kit 3.5.1: a missing Cost section is told what it holds; kit 3.6.0: on the line after the one that says it is missing.
    const at = faults.indexOf('section ## Cost is missing');
    faults.splice(at === -1 ? faults.length : at + 1, 0, `section ## Cost holds five lines: ${COST_LINES.map(({ label }) => `\`- **${label}**:\``).join(', ')}`);
  }
  faults.push(...placeholderFaults(text, INVENTORY_TEMPLATE));
  return faults;
}

/**
 * The inventory's ids by kind (PRJ, EP, D, F, X, Q), and the ids it flags ⚠️ (kit 3.5.0); kit 3.5.1: the source paths
 * of each row that has them, without their lines, in the inventory's order.
 */
function inventoryIndex(text, original = null) {
  const { tables } = sectionTables(text, INVENTORY);
  const ids = new Set();
  const risky = new Set();
  const written = new Map();
  for (const { name, prefix, columns } of INVENTORY) {
    if (!prefix) continue;
    const pattern = new RegExp(`^${prefix}-\\d+$`);
    for (const row of tables.get(name)?.rows ?? []) {
      if (!pattern.test(row[0] ?? '')) continue;
      ids.add(row[0]);
      if (columns.includes('Risk') && (row[columns.indexOf('Risk')] ?? '') === RISK) risky.add(row[0]);
      if (columns.includes('Source')) {
        written.set(row[0], { prefix, paths: [...(row[columns.indexOf('Source')] ?? '').matchAll(/`([^`]+)`/g)].map((m) => slashes(splitReference(m[1].trim()).path)) });
      }
    }
  }
  // Kit 3.7.0: a project's file is read against the other projects' paths, to tell a file that lists projects.
  const projects = [...written].filter(([, row]) => row.prefix === 'PRJ');
  const sources = new Map([...written].map(([id, { prefix, paths }]) => {
    const others = prefix === 'PRJ' ? projects.filter(([other]) => other !== id).flatMap(([, row]) => row.paths) : [];
    return [id, paths.map((path) => sourceExtent(path, original, prefix === 'PRJ', others))];
  }));
  return { ids, risky, sources };
}

/**
 * Kit 3.6.0: what a source path covers, for the referrer rule: a folder as a folder ending in /, written with its slash
 * or without it; for a project, a project file stands for its folder. With the original at hand its files decide;
 * without it, a path ending in / is a folder, a project's path whose last part has an extension is its project file,
 * and any other project path is a folder. Kit 3.7.0 (Data, Covers): a project's file whose folder holds another
 * project's source path (`others`) is a file that lists projects, such as a solution file: it stands for itself.
 */
function sourceExtent(path, original, project, others = []) {
  if (path.endsWith('/')) return path;
  const folderOf = (file) => (file.includes('/') ? `${file.slice(0, file.lastIndexOf('/'))}/` : '');
  const projectFile = (file) => {
    const folder = folderOf(file);
    return others.some((other) => other !== file && other.startsWith(folder)) ? file : folder;
  };
  if (original !== null && existsSync(join(original, path))) {
    if (statSync(join(original, path)).isDirectory()) return `${path}/`;
    return project ? projectFile(path) : path;
  }
  if (!project) return path;
  return /\.[^./]+$/.test(path) ? projectFile(path) : `${path}/`;
}

/**
 * Kit 3.7.0 (Data, Covers): a source path lies in a project's extent when it is the same path, or the extent is a folder
 * (ending in /) that holds it; the empty folder is the original's root, which holds every path. A path that holds the
 * project's folder from above does not lie in it (kit 3.6.0 read that direction too, so on the first port a solution's
 * folder "referred to" every project in it).
 */
const liesIn = (path, extent) => path === extent || extent === '' || (extent.endsWith('/') && path.startsWith(extent));

/** Kit 3.5.1: the other rows of the inventory that refer to a project; kit 3.7.0: a source path of theirs lies in the project's extent. */
function referrers(project, sources) {
  const own = sources.get(project) ?? [];
  return [...sources].filter(([id, paths]) => id !== project && paths.some((path) => own.some((mine) => liesIn(path, mine)))).map(([id]) => id);
}

/** The analysis's cost figures in the inventory's Cost (kit 3.5.0), by name: Agent cost, Elapsed, Owner time. */
function inventoryFigures(text) {
  if (text === null) return new Map();
  const values = labelledLines(text, 'Cost');
  return new Map(['Agent cost', 'Elapsed', 'Owner time'].map((name) => [name, values.get(name) ?? '']));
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

// Kit 3.5.0: Size after Class: S, M or L, or - for a Drop.
const ITEM_COLUMNS = ['#', 'Item', 'Covers', 'Depends on', 'Class', 'Size', 'Why', 'Deviations', 'Risk', 'State', 'Agent cost', 'Elapsed', 'Owner time'];
const ITEM_SIZES = ['S', 'M', 'L', '-'];
/** The roadmap's sections in order, each with its table's columns. */
/**
 * LessonsLearnedDeskizr BR-9, BR-10: the roadmap's `## Edge behaviour`, one row per case of an item: what the original does
 * on a crash of its entry points, the state an aborted or failed action leaves behind, what survives a restart, and the
 * input it accepts unchecked. A Ruling is the owner's, or `follows the original`; an empty one, or `recommended: <ruling>`,
 * is not yet a ruling, and `next` holds the item.
 */
const EDGE_COLUMNS = ['Item', 'Kind', 'The original does', 'Ruling'];
const EDGE_KINDS = ['crash', 'leftover state', 'restart', 'validation gap'];
const RECOMMENDED = /^recommended:\s*/i;
const unruled = (ruling) => !ruling || RECOMMENDED.test(ruling);

/** The Edge behaviour rows of a roadmap as [{ id, kind, ruling }]; none when the section is absent or unreadable. */
function edgeRows(tables) {
  const at = (row, name) => row[EDGE_COLUMNS.indexOf(name)] ?? '';
  return (tables.get('Edge behaviour')?.rows ?? []).filter((row) => ITEM_ID.test(row[0] ?? ''))
    .map((row) => ({ id: row[0], kind: at(row, 'Kind'), ruling: at(row, 'Ruling') }));
}

const ROADMAP = [
  { name: 'Items', columns: ITEM_COLUMNS, values: { template: ROADMAP_TEMPLATE, section: 'Items' } },
  { name: 'Costs', columns: ['Phase', 'Start', 'End', 'Agent cost', 'Elapsed', 'Owner time'] },
  { name: 'Questions for the owner', columns: ['Id', 'Question', 'Recommended answer', 'Answer', 'Date'] },
  // LessonsLearnedDeskizr BR-9: the original's edge behaviour per item, ruled before the code; optional.
  { name: 'Edge behaviour', columns: EDGE_COLUMNS, optional: true },
  // PortLessons BR-33 (kit 3.30.0): the owner's rulings by class for this port, optional.
  { name: 'Class rulings', columns: ['Class', 'Ruling', 'Date'], optional: true },
  // LessonsLearnedDeskizr BR-20: the costly upgrades `upgrade` writes for the owner to rule; optional.
  { name: 'Package upgrades', columns: ['Package', 'From', 'To', 'Tried', 'Estimated rework', 'Ruling'], optional: true },
  { name: 'Status' },
];
const ITEM_ID = /^P-\d{3}$/;
const CLASSES = ['Port', 'Redesign', 'Replace', 'Drop'];
const STATES = ['todo', 'in progress', 'ported', 'reviewed', 'accepted', 'dropped'];
const ENDED = ['reviewed', 'accepted', 'dropped'];
/** An item's cost cells and the grammar of each (Data, Formats the checker reads; kit 3.6.0: the one grammar). */
const COST_CELLS = ['Agent cost', 'Elapsed', 'Owner time'].map((column) => ({ column, ...COST_GRAMMAR[column] }));
/** Kit 3.6.0: the cells of a row of the roadmap's Costs, checked by the same grammar; empty until the phase is reached. */
const PHASE_CELLS = ['Start', 'End', 'Agent cost', 'Elapsed', 'Owner time'];

/**
 * Kit 3.5.0: the deviations that concern an item, as { listed, named, wide }: the ids in its Deviations cell; the rows,
 * not rejected, whose Item names it; the port-wide rows (Item `all`), not rejected. An item waits for each of them that
 * is not approved; a port-wide row is decided once, for every item.
 */
function itemDeviations(id, cell, deviations) {
  const listed = idList(cell);
  const named = [];
  const wide = [];
  for (const [dev, row] of deviations) {
    if (row.decision === 'rejected') continue;
    if (row.items === 'all') wide.push(dev);
    else if (row.items.includes(id)) named.push(dev);
  }
  return { listed, named, wide, all: [...new Set([...listed, ...named, ...wide])] };
}

/**
 * The roadmap's format faults (Data): its sections, the Items table's constraints against the inventory and the
 * deviation list, the Costs, placeholders. Kit 3.6.0: deviations is null when the deviation table cannot be read: the
 * faults that only follow from it are then left out (its own fault says what is wrong); original, when known, tells a
 * project's folder from its project file.
 */
function checkRoadmap(text, inventory, deviationTable, original = null) {
  const { faults, tables } = sectionTables(text, ROADMAP);
  const devKnown = deviationTable !== null;
  const deviations = deviationTable ?? new Map();
  // Kit 3.6.0: a row of Costs holds each figure in the one grammar, or nothing yet.
  const costColumns = ROADMAP.find((s) => s.name === 'Costs').columns;
  for (const row of tables.get('Costs')?.rows ?? []) {
    const key = row[0] ?? '';
    if (!key) continue;
    for (const name of PHASE_CELLS) {
      const value = row[costColumns.indexOf(name)] ?? '';
      if (value && !/<[^<>]+>/.test(value) && !COST_GRAMMAR[name].pattern.test(value)) faults.push(`Costs: ${key} ${name} \`${value}\` is not ${COST_GRAMMAR[name].what}`);
    }
  }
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
  // An inventory whose tables cannot be read (a fault of its own) is not checked against.
  const inventoryTables = inventory === null ? null : sectionTables(inventory, INVENTORY).tables;
  const known = inventoryTables !== null && INVENTORY.every((s) => !s.prefix || inventoryTables.has(s.name)) ? inventoryIndex(inventory, original) : null;
  for (const { id, row, i } of items) {
    const covers = idList(at(row, 'Covers'));
    for (const covering of covers) covered.add(covering);
    if (i === 0 && !covers.includes('harness')) faults.push(`the first item ${id} does not cover harness`);
    // Kit 3.5.0: every id an item covers is the inventory's (a Drop of a whole project covers its PRJ- id), and an item
    // that covers a row the inventory flags ⚠️ is ⚠️ itself.
    for (const covering of covers) {
      if (covering === 'harness') {
        if (i !== 0) faults.push(`${id}: covers harness, which only the first item covers`);
      } else if (known !== null && !known.ids.has(covering)) faults.push(`${id}: covers ${covering}, which is not in the inventory`);
      else if (known !== null && known.risky.has(covering) && !at(row, 'Risk').includes(RISK)) faults.push(`${id}: covers ${covering}, which is ⚠️ in the inventory, and is not ⚠️`);
      // Kit 3.5.1 (Data, Covers): only a Drop of a whole project covers its PRJ- id, and only when no other row of the
      // inventory refers to the project; otherwise the item covers those rows.
      if (known !== null && known.ids.has(covering) && /^PRJ-\d+$/.test(covering)) {
        const others = referrers(covering, known.sources);
        if (at(row, 'Class') !== 'Drop') faults.push(`${id}: covers ${covering}, a project, and is no Drop: only a Drop of a whole project covers its PRJ- id`);
        else if (others.length) faults.push(`${id}: covers ${covering}, which ${others.join(', ')} ${others.length === 1 ? 'refers' : 'refer'} to: a Drop covers a project's PRJ- id only when no other row of the inventory refers to it; cover ${others.join(', ')} instead of ${covering}`);
      }
    }
    if (!at(row, 'Item')) faults.push(`${id}: no item`);
    const depends = idList(at(row, 'Depends on'));
    for (const dependency of depends) {
      if (!index.has(dependency)) faults.push(`${id}: depends on ${dependency}, which is no item`);
      else if (index.get(dependency).i >= i) faults.push(`${id}: depends on ${dependency}, which stands later`);
    }
    const cls = at(row, 'Class');
    if (!CLASSES.includes(cls)) faults.push(`${id}: class ${cls} is not Port, Redesign, Replace or Drop`);
    const size = at(row, 'Size');
    if (!ITEM_SIZES.includes(size)) faults.push(`${id}: size ${size} is not S, M, L or -`);
    else if (cls === 'Drop' && size !== '-') faults.push(`${id}: a Drop has size -, not ${size}`);
    else if (CLASSES.includes(cls) && cls !== 'Drop' && size === '-') faults.push(`${id}: size - is for a Drop, the class is ${cls}`);
    if (!at(row, 'Why')) faults.push(`${id}: no justification`);
    const concern = itemDeviations(id, at(row, 'Deviations'), deviations);
    const devs = concern.listed;
    if (CLASSES.includes(cls) && cls !== 'Port' && !devs.length) faults.push(`${id}: class ${cls} without a deviation`);
    for (const dev of devKnown ? devs : []) {
      if (!deviations.has(dev)) faults.push(`${id}: deviation ${dev} is not in the deviation list`);
      // Kit 3.6.0: the fault names both repairs.
      else if (deviations.get(dev).items !== 'all' && !deviations.get(dev).items.includes(id)) faults.push(`${id}: deviation ${dev} does not name it: add ${id} to the Item cell of ${dev}, or take ${dev} out of the Deviations cell of ${id}`);
    }
    for (const dev of concern.named) if (!devs.includes(dev)) faults.push(`${id}: deviation ${dev} names it and is not in its Deviations`);
    // LessonsLearnedDeskizr BR-11: the owner's ruling updates the row in the same step; a rejected deviation still listed
    // is a fault in every state, `todo` included.
    const rejected = devKnown ? devs.filter((dev) => deviations.get(dev)?.decision === 'rejected') : [];
    for (const dev of rejected) faults.push(`${id} lists ${dev}, which the owner rejected on ${deviations.get(dev).date || 'an unrecorded date'}: update the row`);
    const state = at(row, 'State');
    if (!STATES.includes(state)) {
      faults.push(`${id}: state ${state} is not todo, in progress, ported, reviewed, accepted or dropped`);
      continue;
    }
    for (const { column, pattern, what } of COST_CELLS) {
      const figure = at(row, column);
      if (!figure) {
        // PortLessons BR-24 (kit 3.22.0): the fault names its repair; port-item writes pending when the item leaves todo.
        if (state !== 'todo') faults.push(`${id}: ${column} is empty while the state is ${state}: write pending until the figure is known`);
      } else if (!pattern.test(figure)) faults.push(`${id}: ${column} \`${figure}\` is not ${what}`);
    }
    if (state === 'todo') continue;
    for (const dependency of depends) {
      if (index.has(dependency) && !ENDED.includes(index.get(dependency).state)) faults.push(`${id}: state ${state} with dependency ${dependency} not reviewed, accepted or dropped`);
    }
    // A port-wide deviation concerns every item that ports something: a dropped item ports nothing.
    const concerned = state === 'dropped' ? [...new Set([...concern.listed, ...concern.named])] : concern.all;
    for (const dev of concerned) {
      // PortLessons BR-23 (kit 3.22.0): an item in progress that found a deviation mid-way waits for the owner on it while
      // it is open (waitingOnOwner reports it); from ported on, and for a rejected one, it is a fault.
      if (state === 'in progress' && deviations.get(dev)?.decision === 'open') continue;
      if (rejected.includes(dev)) continue;
      if (deviations.has(dev) && deviations.get(dev).decision !== 'approved') faults.push(`${id}: state ${state} with deviation ${dev} not approved`);
    }
    const approvedDrop = devs.some((dev) => deviations.get(dev)?.kind === 'Drop' && deviations.get(dev).decision === 'approved');
    if (state === 'dropped' && !approvedDrop && devKnown) faults.push(`${id}: state dropped without an approved Drop`);
    // Kit 3.28.1: only an item whose own class is Drop is dropped.
    if (state === 'dropped' && CLASSES.includes(cls) && cls !== 'Drop') faults.push(`${id}: state dropped while its class is ${cls}: only an item whose own class is Drop is dropped; its Drop deviation drops that part, and the item is ported without it`);
  }
  // Kit 3.5.1: an Items table that cannot be read covers nothing it can be judged on: its own fault says so.
  if (inventory !== null && tables.has('Items')) {
    for (const id of inventoryIds(inventory)) if (!covered.has(id)) faults.push(`inventory id ${id} is covered by no item`);
  }
  faults.push(...placeholderFaults(text, ROADMAP_TEMPLATE));
  return faults;
}

/**
 * PortLessons BR-23 (kit 3.22.0): the items `in progress` that wait for the owner on a deviation found mid-way, as
 * [{ id, devs }]: each open deviation the item lists, that names it, or that is port-wide. Such an item finishes what does
 * not depend on the deviation and stops before `ported`; check reports the wait, next names the item it holds back.
 */
function waitingOnOwner(roadmap, deviations) {
  const rows = sectionTables(roadmap, ROADMAP).tables.get('Items')?.rows ?? [];
  const at = (row, name) => row[ITEM_COLUMNS.indexOf(name)] ?? '';
  return rows.filter((row) => ITEM_ID.test(row[0] ?? '') && at(row, 'State') === 'in progress')
    .map((row) => ({ id: row[0], devs: itemDeviations(row[0], at(row, 'Deviations'), deviations).all.filter((dev) => deviations.get(dev)?.decision === 'open') }))
    .filter(({ devs }) => devs.length);
}

/** The item ids of a roadmap's Items table; kit 3.5.1: null when the table cannot be read. */
function roadmapItems(text) {
  const parsed = sectionTables(text, ROADMAP).tables.get('Items');
  return parsed ? new Set(parsed.rows.map((row) => row[0] ?? '').filter((id) => ITEM_ID.test(id))) : null;
}

const DEVIATION_COLUMNS = ['Id', 'Item', 'Kind', 'What the original does', 'What the port does instead', 'Why', 'Recommendation', 'Decision', 'Date'];
const DEVIATION_ID = /^DEV-\d+$/;
const KINDS = ['Drop', 'Replace', 'Redesign', 'Change'];
const DECISIONS = ['open', 'approved', 'rejected'];
const column = (row, name) => row[DEVIATION_COLUMNS.indexOf(name)] ?? '';

/** Kit 3.5.0: a deviation's Item cell names one item, several separated by commas, or `all`, the whole port. */
const PORT_WIDE = 'all';
const itemsOf = (cell) => (cell.trim() === PORT_WIDE ? PORT_WIDE : idList(cell));

/** The deviation list's rows by id: { kind, decision, items } (items: the item ids it names, or `all`). */
function deviationRows(text) {
  const rows = new Map();
  for (const row of headed(text.split(/\r?\n/), DEVIATION_COLUMNS)?.rows ?? []) {
    const id = row[0] ?? '';
    if (DEVIATION_ID.test(id) && !rows.has(id)) rows.set(id, { kind: column(row, 'Kind'), decision: column(row, 'Decision'), date: column(row, 'Date'), items: itemsOf(column(row, 'Item')) });
  }
  return rows;
}

/**
 * The deviation list's format faults (Data): its table, ids, items, kind, decision and its date, empty cells before the
 * decision, source references, placeholders. items is null when the roadmap's Items table cannot be read (kit 3.5.1):
 * the items a row names are then not judged.
 */
function checkDeviations(text, items, original) {
  const parsed = headed(text.split(/\r?\n/), DEVIATION_COLUMNS);
  if (parsed === null) {
    const difference = headerDifference(text.split(/\r?\n/), DEVIATION_COLUMNS);
    return [`the table's header is not | ${DEVIATION_COLUMNS.join(' | ')} |`, ...(difference ? [difference] : [])];
  }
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
    const named = itemsOf(item);
    if (item && named !== PORT_WIDE && items !== null) for (const one of named) if (!items.has(one)) faults.push(`${id}: item ${one} is no roadmap item`);
    // Kit 3.5.1: a drop names its items; it is never port-wide.
    if (named === PORT_WIDE && kind === 'Drop') faults.push(`${id}: a Drop names its items, not ${PORT_WIDE}`);
    // Kit 3.5.0: a source reference with lines (`path:<line>`) in What the original does is checked as in the inventory;
    // other text in backticks may be code and is not read as a path.
    if (original !== null) {
      for (const [, written] of column(row, 'What the original does').matchAll(/`([^`]+)`/g)) {
        if (splitReference(written.trim()).from === null) continue;
        const fault = referenceFault(written.trim(), original, 'in the original');
        if (fault) faults.push(`${id}: source path ${fault}`);
      }
    }
    if (kind && !KINDS.includes(kind)) faults.push(`${id}: kind ${kind} is not Drop, Replace, Redesign or Change`);
    // PortLessons BR-23 (kit 3.22.0): `open` is the one way to write an undecided decision; an empty cell says so.
    if (!decision) faults.push(`${id}: the decision is empty: write open while the owner has not decided`);
    else if (!DECISIONS.includes(decision)) faults.push(`${id}: decision ${decision} is not open, approved or rejected`);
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
  // Kit 3.28.0 (PortLessons BR-48): the item's tests; optional, a note from before 3.28.0 has none.
  { name: 'Tests', columns: ['Parity test', 'In-process twin', 'Behaviour'], optional: true },
  { name: 'Flows' },
  // Kit 3.31.0 (PortLessons BR-57): each fault only the walk found, with the test that now covers it or why none can.
  { name: 'Walk findings', columns: ['Finding', 'Flow', 'Covered by'], optional: true },
  { name: 'Deviations' },
  { name: 'Proof' },
  { name: 'Review' },
  { name: 'Questions' },
  { name: 'Cost' },
  { name: 'Lessons for the pack' },
];
/**
 * Kit 3.24.0 (PortLessons BR-34): a test that pins an approved deviation keeping behaviour the port already has is never
 * seen failing; the Seen red line records it in exactly this form, alone or after a failure's message and "; ".
 */
const DEV_FORM = /^not seen red: (DEV-\d+) keeps behaviour the port already has \(`[^`]+`(?:, `[^`]+`)*\)/;
/**
 * Kit 3.25.0 (PortLessons BR-38): a parity test that had no run on the port before its code (the port could not start, its
 * build output was shared) is recorded with its in-process twin, written and seen red in the same step, and the twin's
 * failure; the failure runs to the end of the line, so this form comes last.
 */
const TWIN_FORM = /^not seen red: `[^`]+`(?:, `[^`]+`)* had no run on the port before (?:its|their) code; (?:its|their) in-process twins? `[^`]+`(?:, `[^`]+`)* failed with (.*)$/;
/**
 * The recorded forms at the end of a Seen red line: zero or more deviation forms, each followed by "; " or the end, then at
 * most one twin form. Returns { devs } when the whole rest is such forms, else null.
 */
function recordedForms(rest) {
  const devs = [];
  let text = rest;
  for (;;) {
    const dev = DEV_FORM.exec(text);
    if (dev) {
      devs.push(dev[1]);
      text = text.slice(dev[0].length);
      if (text === '') return { devs };
      if (!text.startsWith('; ')) return null;
      text = text.slice(2);
      continue;
    }
    const twin = TWIN_FORM.exec(text);
    return twin && /\S/.test(twin[1]) && !claimsNoRed(twin[1]) ? { devs } : null;
  }
}
/**
 * A Seen red text that claims no failure without the recorded form: it starts with "none", "n/a", "never", "not red",
 * "no failure" or a dash, or says anywhere that a test was never or not (seen) red or failing.
 */
const claimsNoRed = (text) => /^(?:none|n\/a|never|not red|no failure|-+)(?![\w/])/i.test(text.trim())
  || /\b(?:never|not)\s+(?:been\s+)?(?:seen\s+)?(?:red|fail\w*)\b/i.test(text);
/** The Seen red line: a failure's message, or the recorded form of BR-34 (after a message or alone), never a bare claim. */
const SEEN_RED = {
  test(value) {
    return seenRedForms(value) !== null;
  },
};
/** The deviations a Seen red line's recorded forms name ({ devs }), or null when the line is no failure and no recorded form. */
function seenRedForms(value) {
  const at = value.search(/not seen red/i);
  if (at === -1) return /\S/.test(value) && !claimsNoRed(value) ? { devs: [] } : null;
  const message = value.slice(0, at);
  if (message !== '' && !(message.endsWith('; ') && /\S/.test(message.slice(0, -2)) && !claimsNoRed(message.slice(0, -2)))) return null;
  return recordedForms(value.slice(at));
}
/**
 * Kit 3.28.0 (PortLessons BR-48): in a note with a Tests section the Seen red line is a list, joined by "; ", of exactly
 * these forms: "`<test>` assertion failed: <message>" (any test, the only form for an in-process twin), "`<test>` red
 * because the page is missing: <message>" or "... the route is missing: <message>" (an out-of-process parity test), and
 * the deviation form of BR-34. A new entry starts only where "; " is followed by a test in backticks or "not seen red:",
 * so a message may hold "; ".
 */
const ENTRY_START = /; (?=`[^`]+` |not seen red:)/;
const ASSERTION_FORM = /^`([^`]+)` assertion failed:(.*)$/;
const MISSING_FORM = /^`([^`]+)` red because the (?:page|route) is missing:(.*)$/;
const DEV_ENTRY = /^not seen red: (DEV-\d+) keeps behaviour the port already has \(((?:`[^`]+`)(?:, `[^`]+`)*)\)$/;
const ONE_CODE_SPAN = /^`([^`]+)`$/;

/** The Tests table's rows as { parity, twin, behaviour }, and its faults (BR-48). */
function testsOf(parsed, listed) {
  const faults = [];
  const rows = (parsed?.rows ?? []).map((row, i) => {
    const parity = ONE_CODE_SPAN.exec(row[0] ?? '')?.[1] ?? null;
    const twin = ONE_CODE_SPAN.exec(row[1] ?? '')?.[1] ?? null;
    if (!parity) faults.push(`Tests: row ${i + 1} has no parity test`);
    if (!twin) faults.push(`Tests: row ${i + 1} has no in-process twin`);
    if (!row[2]) faults.push(`Tests: row ${i + 1} has no behaviour`);
    for (const dev of new Set((row[2] ?? '').match(/DEV-\d+/g) ?? [])) {
      if (!listed.includes(dev)) faults.push(`Tests: row ${i + 1} names ${dev}, which is not in the note's Deviations`);
    }
    return { parity, twin };
  });
  return { rows, faults };
}

/** The faults of a Seen red line in a note with a Tests section, and the deviations its forms name (BR-48). */
function seenRedFaults(value, rows) {
  const faults = [];
  const devs = [];
  const roles = new Map();
  for (const { parity, twin } of rows) {
    if (parity) roles.set(parity, 'parity');
    if (twin) roles.set(twin, 'twin');
  }
  const seen = new Map();
  const mark = (test, how) => {
    if (seen.has(test)) faults.push(`\`${test}\` stands twice`);
    else seen.set(test, how);
    if (!roles.has(test)) faults.push(`\`${test}\` is not in the note's Tests`);
  };
  for (const entry of value.split(ENTRY_START)) {
    const dev = DEV_ENTRY.exec(entry);
    if (dev) {
      devs.push(dev[1]);
      for (const test of dev[2].match(/`[^`]+`/g).map((span) => span.slice(1, -1))) mark(test, 'dev');
      continue;
    }
    const form = ASSERTION_FORM.exec(entry) ?? MISSING_FORM.exec(entry);
    if (!form) {
      faults.push(`"${entry}" is none of its forms (BR-48)`);
      continue;
    }
    mark(form[1], ASSERTION_FORM.test(entry) ? 'assertion' : 'missing');
    if (!/\S/.test(form[2]) || claimsNoRed(form[2])) faults.push(`\`${form[1]}\`: the message is empty or claims no failure`);
  }
  for (const [test, role] of roles) {
    const how = seen.get(test);
    if (!how) faults.push(`the ${role === 'twin' ? 'in-process twin' : 'parity test'} \`${test}\` was not seen red`);
    else if (role === 'twin' && how === 'missing') faults.push(`the in-process twin \`${test}\` must fail on an assertion, not on a missing page or route`);
  }
  return { faults: faults.map((fault) => `Proof line Seen red on the port: ${fault}`), devs };
}

/** The Proof lines an item needs from `ported` on, and the grammar of each (Data, Formats the checker reads). */
const PROOF = [
  { label: 'Reference gate', pattern: /^Verification green:/ },
  { label: 'Seen red on the port', pattern: SEEN_RED },
  { label: 'Item gate', pattern: /^Verification green:/ },
  // The mutation check's score line; its own line when the item changed no mutable line (scripts/mutation-check.mjs,
  // exit 0), exactly; or a stack without a mutation check (BR-7 of PortLessons, kit 3.17.0).
  { label: 'Mutation', pattern: /^(mutation: score|mutation: no production file or line changed since the base; nothing to mutate$|no mutation check for this stack$)/ },
];
const PROVEN = ['ported', 'reviewed', 'accepted'];
const FLOW_COLUMNS = ['#', 'Flow', 'Outcome'];

/**
 * The faults of the note's Flows section (Data, BR-28): its flows in a table # | Flow | Outcome, each with an id W-<n>
 * used once, its steps and its outcome; or, in the place of the table, the line `- **None**: <why>` with its reason.
 */
function flowFaults(lines) {
  const parsed = table(lines);
  if (parsed && parsed.header.join('|') !== FLOW_COLUMNS.join('|')) return [`Flows: the table's header is not | ${FLOW_COLUMNS.join(' | ')} |`, `Flows: ${headerDifference(lines, FLOW_COLUMNS)}`];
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

/** The faults of the paths in backticks of a text under base: each exists (a folder ends in /), and so do the lines it names (kit 3.5.0). */
function pathFaults(text, base, where, read = () => true) {
  return [...text.matchAll(/`([^`]+)`/g)].map((m) => m[1].trim()).filter(read).map((written) => referenceFault(written, base, where)).filter(Boolean);
}

/**
 * PortLessons BR-26 (kit 3.22.0): a code span of a note's Source paths or Target paths that looks like a path, the only
 * ones read there as paths: no space, not starting with a slash (a path is relative to the original's or the project's
 * root; a route such as `/about` is none), and either holding a slash or a file name with a lower-case extension
 * (`Web.config`, `Global.asax.cs:12`), its lines allowed. A keyword (`finally`), a setting (`ticketdesk:HomeEnabled`), a
 * namespace or a member (`Deskizr.Contracts`, `HomeController.Index`) and a file kind (`.resx`) are not read.
 */
const looksLikePath = (written) => !/\s/.test(written) && !written.startsWith('/')
  && /^(?:[^/]+\/.*|[^./][^/]*\.[a-z][a-z0-9]*)(?::\d+(?:-\d+)?)?$/.test(written);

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

/** LessonsLearnedDeskizr BR-14: the walk record's columns, a table under `## Review`. */
const WALK_RECORD_COLUMNS = ['Flow', 'Original', 'Port', 'Equivalent'];

/** The walk record under a Review section: the set of flow ids its rows name, or null when the section holds no such table. */
function walkRecordOf(reviewSection) {
  const parsed = table(reviewSection);
  if (!parsed || parsed.header.join('|') !== WALK_RECORD_COLUMNS.join('|')) return null;
  return new Set(parsed.rows.map((row) => (row[0] ?? '').trim()));
}

/** The flow ids of a note's Flows table. */
const flowIdsOf = (flows) => (flows ? (table(flows.lines)?.rows ?? []).map((row) => row[0] ?? '').filter((id) => /^W-\d+$/.test(id)) : []);

/**
 * True when a note `reviewed` or later has flows and no walk record under `## Review`: a note from before BR-14, named on
 * one line by check, not faulted.
 */
function lacksWalkRecord(text, state) {
  if (!REVIEWED.includes(state)) return false;
  const found = sections(text);
  return flowIdsOf(found.find((s) => s.name === 'Flows')).length > 0 && walkRecordOf(found.find((s) => s.name === 'Review')?.lines ?? []) === null;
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
    for (const fault of pathFaults(body('Source paths'), original, 'in the original', looksLikePath)) faults.push(`Source paths: ${fault}`);
  }
  for (const fault of pathFaults(body('Target paths'), ROOT, 'in the project', looksLikePath)) faults.push(`Target paths: ${fault}`);
  (tables.get('Behaviour')?.rows ?? []).forEach((row, i) => {
    ['behaviour', 'source', 'parity test'].forEach((word, at) => {
      if (!row[at]) faults.push(`Behaviour: row ${i + 1} has no ${word}`);
    });
    if (original !== null) {
      for (const fault of pathFaults(row[1] ?? '', original, 'in the original')) faults.push(`Behaviour: row ${i + 1}: ${fault}`);
    }
  });
  const flows = found.find((s) => s.name === 'Flows');
  if (flows) faults.push(...flowFaults(flows.lines));
  if (REVIEWED.includes(state)) {
    const flowCount = flows ? (table(flows.lines)?.rows ?? []).filter((row) => /^W-\d+$/.test(row[0] ?? '')).length : 0;
    faults.push(...reviewFaults(found.find((s) => s.name === 'Review')?.lines ?? [], state, flowCount));
    // LessonsLearnedDeskizr BR-14: a walk record under Review holds a row for every flow of the note.
    const record = walkRecordOf(found.find((s) => s.name === 'Review')?.lines ?? []);
    if (record !== null) {
      const id = /^- \*\*Id\*\*:[ \t]*(P-\d+)/m.exec(text)?.[1] ?? 'the item';
      for (const flow of flowIdsOf(flows)) {
        if (!record.has(flow)) faults.push(`${id} is ${state}, its walk record lacks ${flow}`);
      }
    }
    // Kit 3.31.0 (PortLessons BR-57): no `reviewed` while a walk finding has neither a test nor why none can.
    (tables.get('Walk findings')?.rows ?? []).forEach((row, i) => {
      const covered = (row[2] ?? '').trim();
      if (!/^`[^`]+`/.test(covered) && !/^none: *\S/.test(covered)) faults.push(`Walk findings: row ${i + 1} has neither a test that covers it nor why none can`);
    });
  }
  // Kit 3.6.0: deviations is null when the deviation table cannot be read: nothing to judge the note's ids on.
  for (const dev of deviations === null ? [] : new Set(body('Deviations').match(/DEV-\d+/g) ?? [])) {
    if (!deviations.has(dev)) faults.push(`deviation ${dev} is not in the deviation list`);
    // PortLessons BR-23 (kit 3.22.0): an item in progress waits for the owner on an open deviation; it is no fault yet.
    else if (state === 'in progress' && deviations.get(dev).decision === 'open') continue;
    else if (deviations.get(dev).decision !== 'approved') faults.push(`deviation ${dev} is not approved`);
  }
  const listed = body('Deviations').match(/DEV-\d+/g) ?? [];
  // Kit 3.28.0 (PortLessons BR-48): a note with a Tests section lists its tests, and its Seen red line names each of them.
  const hasTests = found.some((s) => s.name === 'Tests');
  const tests = testsOf(tables.get('Tests'), listed);
  if (hasTests) faults.push(...tests.faults);
  if (PROVEN.includes(state)) {
    const lines = new Map([...body('Proof').matchAll(/^- \*\*(.+?)\*\*:[ \t]*(.*?)\s*$/gm)].map((m) => [m[1], m[2]]));
    // Kit 3.28.0: the Seen red placeholder of the templates before 3.28.0 still counts as one in an older note.
    const templateText = [...placeholders(NOTE_TEMPLATE), '<the failure\'s message>'];
    for (const { label, pattern } of PROOF) {
      const value = lines.get(label);
      const strict = hasTests && label === 'Seen red on the port';
      if (value === undefined || (strict ? !/\S/.test(value) : !pattern.test(value)) || templateText.some((placeholder) => value.includes(placeholder))) {
        faults.push(`state ${state} without the Proof line ${label}`);
      }
    }
    // Kit 3.31.0 (PortLessons BR-60): a gate that failed and passed on an immediate re-run names its tests.
    const flaky = lines.get('Flaky');
    if (flaky !== undefined && !/^none$/i.test(flaky) && !templateText.some((placeholder) => flaky.includes(placeholder)) && !/`[^`]+`/.test(flaky)) {
      faults.push('Proof line Flaky names no test: write each test in backticks');
    }
    const seenRed = lines.get('Seen red on the port') ?? '';
    let devs;
    if (hasTests) {
      const strict = /\S/.test(seenRed) ? seenRedFaults(seenRed, tests.rows) : { faults: [], devs: [] };
      faults.push(...strict.faults);
      devs = strict.devs;
    } else devs = seenRedForms(seenRed)?.devs ?? [];
    // BR-34: the deviation a test never seen failing carries is one the note lists (its approval is checked above).
    for (const dev of new Set(devs)) {
      if (!listed.includes(dev)) faults.push(`Proof line Seen red on the port: ${dev} is not in the note's Deviations`);
    }
  }
  return faults;
}

/**
 * LessonsLearnedDeskizr BR-19: the note's open flaky tests, in order. The Proof lines are read top to bottom: a Flaky line
 * opens each test it names in backticks; a later Proof line that names a test `` `test` fixed in <commit> `` closes it.
 */
function openFlakyTests(text) {
  const open = new Set();
  const proof = sections(text).find((s) => s.name === 'Proof')?.lines ?? [];
  for (const line of proof) {
    if (/^- \*\*Flaky\*\*:/.test(line)) {
      for (const m of line.matchAll(/`([^`]+)`/g)) open.add(m[1]);
    } else {
      for (const m of line.matchAll(/`([^`]+)` fixed in [0-9a-f]{7,40}\b/g)) open.delete(m[1]);
    }
  }
  return [...open];
}

/** Kit 3.28.0 (PortLessons BR-48): true for a note from `ported` on without a Tests section, read in the older forms. */
const olderNote = (text, state) => PROVEN.includes(state) && !sections(text).some((s) => s.name === 'Tests');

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
const NEED_STATES = ['provided', 'stubbed', 'scripted', 'waiting', 'left out'];
/** A need the original itself leaves switched off (kit 3.4.0): nothing is made for it; it is `provided` by Claude. */
const OFF_IN_ORIGINAL = /^off in the original\b/i;
const SCRIPTS_NOT_RUN = 'Scripts not run yet';
const RUN_COMMANDS = ['Build', 'Reset', 'Start', 'Smoke check', 'Stop'];
const NOT_ESTABLISHED = 'not established yet';
const list = (words) => `${words.slice(0, -1).join(', ')} or ${words[words.length - 1]}`;

/**
 * The reference run as it is recorded (BR-23 to BR-25): { faults, waits }. faults are its format faults (Data). waits
 * is what keeps it from being green, as { id, what }: a need that is `waiting` or `scripted` under its own id, a command that is not
 * established and a missing smoke check result under `reference run`; and, only when one of these stands, each
 * undecided question under its own id. Green is no waits: an undecided question alone does not keep it from green.
 */
function readReferenceRun(text, original, folder) {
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
  const scripted = [];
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
    if (state === 'scripted') {
      // Kit 3.4.0: the script that makes it available exists under the port folder, and has not run yet.
      scripted.push(id);
      const script = [...where.matchAll(/`([^`]+)`/g)].map((m) => slashes(m[1].trim())).find((path) => path.startsWith(`${folder}reference/`));
      if (script === undefined) faults.push(`${id}: scripted without its script under ${folder}reference/ in Where`);
      else if (!existsSync(join(ROOT, script))) faults.push(`${id}: the script \`${script}\` does not exist`);
    }
    if (OFF_IN_ORIGINAL.test(where)) {
      if (state !== 'provided') faults.push(`${id}: off in the original is provided, not ${state}`);
      if (supplier !== 'Claude') faults.push(`${id}: off in the original is supplied by Claude, not ${supplier}`);
      return;
    }
    if (state === 'left out') {
      // Kit 3.6.0: an unreadable Questions table answers nothing it can be judged on: its own fault says so.
      // Kit 3.6.1: only the reference run's own question justifies it, bare or `reference run Q-<n>`; `inventory Q-1` or
      // `roadmap Q-1` in Where is another artefact's question, never the run's Q-1.
      // Kit 3.7.0 (Data, Id): a question in backticks is code, not an id, here as everywhere; the fault says so.
      if (tables.has('Questions') && !ownQuestionIds(withoutCode(where), 'reference run').some((question) => answered.has(question))) {
        const coded = [...where.matchAll(CODE_SPAN)].map(([span]) => span).find((span) => ownQuestionIds(span.slice(1, -1), 'reference run').some((question) => answered.has(question)));
        faults.push(`${id}: left out without an answered question: the need names no answered question of the reference run; name it in Where, Q-<n> or reference run Q-<n>${coded ? `; ${coded} stands in backticks, which is code, not an id: write it without them` : ''}`);
      }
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
  for (const id of scripted) waits.push({ id, what: `${id} is scripted and has not run` });

  const commands = lines('Commands');
  const unestablished = [];
  for (const label of RUN_COMMANDS) {
    const value = commands.get(label);
    if (value === undefined) faults.push(`Commands: no line for ${label}`);
    else if (value === NOT_ESTABLISHED) unestablished.push(label);
    else if (!/^`[^`]+`$/.test(value)) faults.push(`Commands: ${label} is neither a command in backticks nor ${NOT_ESTABLISHED}`);
    if (value === undefined || value === NOT_ESTABLISHED) waits.push({ id: 'reference run', what: `the command ${label} is not established` });
  }
  // Kit 3.4.0: a script that exists and has not run stands under its label here, never under Commands.
  const notRun = found.find((s) => s.name === SCRIPTS_NOT_RUN);
  for (const [, label, value] of (notRun?.lines ?? []).join('\n').matchAll(/^- \*\*(.+?)\*\*:[ \t]*(.*?)\s*$/gm)) {
    if (/^<.*>$/.test(label)) continue; // the template's placeholder, a fault of its own
    if (!RUN_COMMANDS.includes(label)) {
      faults.push(`${SCRIPTS_NOT_RUN}: ${label} is not ${list(RUN_COMMANDS)}`);
      continue;
    }
    if (!/^`[^`]+`$/.test(value)) faults.push(`${SCRIPTS_NOT_RUN}: ${label} is not a command in backticks`);
    const recorded = commands.get(label);
    if (recorded !== undefined && recorded !== NOT_ESTABLISHED) faults.push(`${SCRIPTS_NOT_RUN}: ${label} stands under Commands too; a command stands there only once it ran`);
  }
  const proof = lines('Proof').get('Smoke check');
  const result = proof !== undefined && /\S.*, \d{4}-\d{2}-\d{2}$/.test(proof);
  if (result) {
    // A state is never ahead of its proof: no result while something it needs is not there.
    for (const id of waiting) faults.push(`Proof: a smoke check result while ${id} is waiting`);
    for (const id of scripted) faults.push(`Proof: a smoke check result while ${id} is scripted`);
    for (const label of unestablished) faults.push(`Proof: a smoke check result while the command ${label} is not established`);
  } else {
    if (proof !== NOT_ESTABLISHED) faults.push(`Proof: the Smoke check line is neither a result with its date nor ${NOT_ESTABLISHED}`);
    waits.push({ id: 'reference run', what: "the smoke check's result is not recorded" });
  }
  // Kit 3.5.0: the data set the parity tests use is proven present after Reset and Start, by a line of the smoke check
  // that reads something only the seeded data shows; Parity data says which data set, or none.
  const parityData = lines('Reference').get('Parity data');
  // Kit 3.6.0: the fault names the line's two forms.
  if (!parityData) faults.push('Reference: no Parity data line: add `- **Parity data**: none`, or `- **Parity data**: <the data set and what seeds it>`, after Date read');
  else if (!/^none\b/i.test(parityData) && !/^<.*>$/.test(parityData)) {
    const seeded = lines('Proof').get('Seeded data');
    if (seeded === undefined) faults.push('Proof: no Seeded data line while Parity data names a data set');
    else if (!/\S.*, \d{4}-\d{2}-\d{2}$/.test(seeded) && seeded !== NOT_ESTABLISHED) faults.push(`Proof: the Seeded data line is neither a result with its date nor ${NOT_ESTABLISHED}`);
    if (seeded === undefined || !/\S.*, \d{4}-\d{2}-\d{2}$/.test(seeded)) waits.push({ id: 'reference run', what: 'the seeded data is not proven after Reset and Start' });
  }
  faults.push(...placeholderFaults(text, REFERENCE_RUN_TEMPLATE));
  // Green is no need waiting, the five commands, a result (BR-25); its questions are listed only when it is not green.
  return { faults, waits: waits.length ? [...undecided, ...waits] : [], undecided: undecided.map((question) => question.id) };
}

/** What keeps the reference run from being green (BR-26, BR-27), as { id, what }; none when it is green. */
function referenceRunWaits(folder, original) {
  const rel = `${folder}reference-run.md`;
  const text = readOrNull(rel);
  return text === null ? [{ id: 'reference run', what: `no ${rel}` }] : readReferenceRun(text, original, folder).waits;
}

const idNumber = (id) => Number(id.replace(/^\D+-/, ''));
const runKind = (id) => [/^reference run$/, /^N-/, /^Q-/].findIndex((prefix) => prefix.test(id));
/** The ids of the reference run's waits, once each: `reference run` first, then the needs, then the questions. */
const runWaitIds = (waits) => [...new Set(waits.map((wait) => wait.id))].sort((a, b) => runKind(a) - runKind(b) || idNumber(a) - idNumber(b));

/** The port folder: the Pack value **Port folder**, default _port/, with one trailing slash. */
const portFolder = (claude) => `${slashes(claude === null ? '_port' : packValue(claude, 'Port folder') ?? '_port').replace(/\/+$/, '')}/`;

function readOrNull(rel) {
  const path = join(ROOT, rel);
  return existsSync(path) ? readFileSync(path, 'utf8') : null;
}

/**
 * Kit 3.5.1: the tables next or cost reads that cannot be read (a missing section, or a header that is not the expected
 * one, such as a roadmap written before the Size column), as lines "<file>: the <name> table cannot be read". Such a
 * table is never taken as empty: the command refuses (exit 1), and check names what is wrong with it.
 */
function unreadableTables(folder, roadmap, names, { deviations = false, run = false } = {}) {
  const lines = [];
  const roadmapTables = sectionTables(roadmap, ROADMAP).tables;
  for (const name of names) if (!roadmapTables.has(name)) lines.push(`${folder}roadmap.md: the ${name} table cannot be read`);
  const deviationsText = deviations ? readOrNull(`${folder}deviations.md`) : null;
  if (deviationsText !== null && headed(deviationsText.split(/\r?\n/), DEVIATION_COLUMNS) === null) lines.push(`${folder}deviations.md: the deviation table cannot be read`);
  const runText = run ? readOrNull(`${folder}reference-run.md`) : null;
  if (runText !== null) {
    const runTables = sectionTables(runText, REFERENCE_RUN).tables;
    for (const name of ['Needs', 'Questions']) if (!runTables.has(name)) lines.push(`${folder}reference-run.md: the ${name} table cannot be read`);
  }
  return lines;
}

/** Kit 3.5.1: prints each unreadable table with the command and what to run, and answers whether there was one. */
function refuseUnreadable(command, lines) {
  for (const line of lines) console.log(`port ${command}: ${line}: run node scripts/port.mjs check`);
  return lines.length > 0;
}

/** Kit 3.5.0: an id named in an artefact's text; a text in backticks or in a code block is code, not an id. */
const NAMED_ID = /\b(?:PRJ|EP|D|F|X|N|DEV|Q)-\d+\b|\bP-\d{3}\b/g;
const INVENTORY_PREFIXES = ['PRJ', 'EP', 'D', 'F', 'X'];

/** The ids of the first column of a section's table that match the pattern. */
const firstColumn = (rows, pattern) => (rows ?? []).map((row) => row[0] ?? '').filter((id) => pattern.test(id));

/** The text with the cells of the given columns emptied in every row whose first cell matches the pattern: those cells are checked by their own rule. */
function withoutCells(text, pattern, columns, names) {
  return text.split(/\r?\n/).map((line) => {
    if (!line.trimStart().startsWith('|')) return line;
    const parts = line.split(/(?<!\\)\|/);
    if (!pattern.test((parts[1] ?? '').trim())) return line;
    for (const name of names) parts[columns.indexOf(name) + 1] = ' ';
    return parts.join('|');
  }).join('\n');
}

/**
 * Kit 3.5.0 (BR-18): every id an artefact names exists in the artefact that defines it: an inventory id (PRJ-, EP-, D-,
 * F-, X-) in the inventory, a need (N-) in the reference run, an item (P-) in the roadmap, a deviation (DEV-) in the
 * deviation list, and a question (Q-) in the artefact's own questions (the deviation list's are the roadmap's; a port
 * note's are its own or the roadmap's). An artefact that does not exist yet is not read for it.
 */
function referenceFaults(text, homes, questions) {
  const faults = [];
  // Kit 3.6.0 (Data, Id): a question of another artefact is named with that artefact before it, `inventory Q-12`,
  // `reference run Q-5`, `roadmap Q-3`, and is resolved there, never as the artefact's own question of that number.
  const qualified = new Set();
  const prose = withoutCode(text).replace(/<!--[\s\S]*?-->/g, '').replace(QUALIFIED_QUESTION, (whole, qualifier, id) => {
    const name = qualifier.toLowerCase().replace(/\s+/g, ' ');
    const home = homes[QUALIFIER_HOMES[name]];
    if (home && !home.ids.has(id)) qualified.add(`${name} ${id} is named here and is not in ${home.rel}`);
    return ' ';
  });
  faults.push(...qualified);
  for (const id of new Set(prose.match(NAMED_ID) ?? [])) {
    const prefix = id.slice(0, id.indexOf('-'));
    const home = INVENTORY_PREFIXES.includes(prefix) ? homes.inventory : prefix === 'N' ? homes.run : prefix === 'P' ? homes.roadmap : prefix === 'DEV' ? homes.deviations : questions;
    if (home && !home.ids.has(id)) {
      // Kit 3.6.0: an unresolved question says how a question of another artefact is named. Kit 3.7.0: naming only the
      // artefacts that hold a question of that number, or saying that none does.
      const holders = Object.keys(QUALIFIER_HOMES).filter((name) => homes[QUALIFIER_HOMES[name]]?.ids.has(id));
      const how = prefix !== 'Q' ? '' : holders.length
        ? `: a question of another artefact is named with that artefact before it: ${holders.map((name) => `${name} ${id}`).join(', ').replace(/, (?=[^,]*$)/, ' or ')}`
        : `: no artefact of the port holds a question ${id}: add it to the questions of ${home.rel}, or correct the id`;
      faults.push(`${id} is named here and is not in ${home.rel}${how}`);
    }
  }
  return faults;
}

/** Kit 3.6.0: a qualified question, `<artefact> Q-<n>`, and the home each qualifier names. */
const QUALIFIED_QUESTION = /\b(inventory|reference[ \t]+run|roadmap)[ \t]+(Q-\d+)\b/gi;
const QUALIFIER_HOMES = { inventory: 'inventory', 'reference run': 'run', roadmap: 'roadmap' };

/**
 * Kit 3.6.1: the question ids a text names as the artefact's own. A question qualified with another artefact
 * (`inventory Q-12`) is none of its own; one qualified with the artefact itself (`self`: `reference run` in the reference
 * run, `roadmap` in the roadmap) is. Every reading of a question id in free text other than referenceFaults (which
 * resolves each qualified id in its own artefact) goes through here, so no bare pattern reads `inventory Q-1` as Q-1.
 */
function ownQuestionIds(text, self = null) {
  const own = text.replace(QUALIFIED_QUESTION, (whole, qualifier, id) => (self !== null && qualifier.toLowerCase().replace(/\s+/g, ' ') === self ? id : ' '));
  return own.match(/\bQ-\d+\b/g) ?? [];
}

/**
 * Kit 3.5.0 (BR-9): a figure of a cost row, the Costs row `analyse` read from the inventory's Cost, where the analysis
 * keeps it, whenever the inventory holds a figure there; otherwise the roadmap's own.
 */
function phaseFigure(key, name, figure, analysis) {
  const kept = key === 'analyse' ? analysis.get(name) ?? '' : '';
  return kept !== '' && kept !== 'pending' && !/<[^<>]+>/.test(kept) ? kept : figure;
}

const SECURITY_REVIEW = /^- \*\*Security review\*\*:[ \t]*\d{4}-\d{2}-\d{2}, *\S.*$/;

/**
 * What the close needs of the roadmap (BR-20, BR-22): every item `accepted` or `dropped`, no deviation `open`, every
 * question answered, no cost figure `pending` or empty, and when an item that is not `dropped` is ⚠️ the Security review
 * line in the Status. The reference run's questions are checked in check itself.
 */
function closeFaults(roadmap, deviations, analysis = new Map()) {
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
      // PortLessons BR-9 (kit 3.30.0): an item's owner time is the owner's to write; a missing one does not hold the close.
      if (columns === ITEM_COLUMNS && name === 'Owner time') continue;
      const figure = phaseFigure(key, name, row[columns.indexOf(name)] ?? '', analysis);
      if (figure === '' || figure === 'pending') faults.push(`${key} ${name} is ${figure || 'empty'}`);
    }
  }
  // BR-22: a dropped item has no target paths to review.
  const flagged = items.filter((row) => at(row, 'Risk').includes('⚠️') && at(row, 'State') !== 'dropped').map((row) => row[0]);
  const status = sections(roadmap).find((s) => s.name === 'Status')?.lines ?? [];
  if (flagged.length && !status.some((line) => SECURITY_REVIEW.test(line.trim()))) faults.push(`security review of ${flagged.join(', ')} not recorded`);
  return faults;
}

const VERSION_CHECK = 'scripts/port-versions.mjs';
const VERSION_KINDS = {
  prerelease: (f) => `${f.name} ${f.current} is a prerelease, not a stable version`,
};
const escaped = (text) => String(text).replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

/**
 * LessonsLearnedDeskizr BR-20 to BR-22: the roadmap's `## Package upgrades`, one row per costly upgrade `upgrade` tried:
 * Package, From, To, Tried (`<date>, <commit>`), Estimated rework (`<n> build errors in <m> files (...), <k> failing tests
 * (...)`), Ruling (the owner's: `upgrade now`, `<package> <version> held back by DEV-<n>` with the deviation approved, or
 * `later <date>`; anything else, or empty, waits for the owner).
 */
const UPGRADE_SECTION = 'Package upgrades';
const UPGRADE_COLUMNS = ROADMAP.find((s) => s.name === UPGRADE_SECTION).columns;
const bare = (cell) => String(cell ?? '').replace(/`/g, '').trim();
const samePackage = (a, b) => bare(a).toLowerCase() === bare(b).toLowerCase();

/** The Package upgrades rows of a roadmap: [{ name, from, to, tried, rework, ruling }]; none when absent or unreadable. */
function upgradeRows(roadmap) {
  const at = (row, name) => row[UPGRADE_COLUMNS.indexOf(name)] ?? '';
  return (sectionTables(roadmap ?? '', ROADMAP).tables.get(UPGRADE_SECTION)?.rows ?? []).filter((row) => bare(row[0]))
    .map((row) => ({ name: bare(row[0]), from: bare(at(row, 'From')), to: bare(at(row, 'To')), tried: at(row, 'Tried'), rework: at(row, 'Estimated rework'), ruling: at(row, 'Ruling') }));
}

/** A text without one of its `## ` sections (its heading and its lines). */
function withoutSection(text, name) {
  const lines = String(text ?? '').split(/\r?\n/);
  const start = lines.findIndex((line) => line.trim() === `## ${name}`);
  if (start === -1) return text ?? '';
  let end = lines.findIndex((line, i) => i > start && /^## /.test(line));
  if (end === -1) end = lines.length;
  return [...lines.slice(0, start), ...lines.slice(end)].join('\n');
}

/** The pattern of BR-30's written hold, `<package> <version> held back by DEV-<n>` (backticks allowed), capturing the deviation. */
const holdPattern = (name, version) => new RegExp(`(?:^|[\\s\`|(])${[name, version].map((part) => `\`?${escaped(part)}\`?`).join('\\s+')}\\s+held back by (DEV-\\d+)\\b`, 'i');

/** The local date as YYYY-MM-DD. */
const localDate = (d = new Date()) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;

/**
 * The owner's ruling of a costly upgrade (BR-21): { kind: 'now' | 'held' | 'later' | 'none', dev, date }. A hold counts only
 * with its deviation approved and naming the package at its From version; a later date only while it is not reached.
 */
function rulingOf(row, deviationTable) {
  const text = bare(row.ruling);
  if (/^upgrade now\b/i.test(text)) return { kind: 'now' };
  const dev = holdPattern(row.name, row.from).exec(` ${row.ruling}`)?.[1];
  if (dev) return deviationTable?.get(dev)?.decision === 'approved' ? { kind: 'held', dev } : { kind: 'none' };
  const later = /^later\b[\s,:]*(\d{4}-\d{2}-\d{2})\b/i.exec(text)?.[1];
  if (later) return later > localDate() ? { kind: 'later', date: later } : { kind: 'none' };
  return { kind: 'none' };
}

/** The counts of an Estimated rework cell, as the warning gives them. */
function reworkCounts(cell) {
  const errors = /(\d+) build errors? in (\d+) files?/.exec(cell ?? '');
  const tests = /(\d+) failing tests?/.exec(cell ?? '');
  if (!errors && !tests) return bare(cell) || 'rework not recorded';
  return `${errors?.[1] ?? 0} build errors in ${errors?.[2] ?? 0} files, ${tests?.[1] ?? 0} failing tests`;
}

/** The stack's version check, or its trial with arguments: its JSON answer, or { checked: false, tried: false, reason }. */
function versionScript(args = [], timeout = 15 * 60 * 1000) {
  const run = spawnSync(process.execPath, [join(ROOT, VERSION_CHECK), ...args], { cwd: ROOT, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024, timeout });
  let answer = null;
  try {
    answer = JSON.parse((run.stdout ?? '').trim().split(/\r?\n/).pop() ?? '');
  } catch {
    answer = null;
  }
  if (answer && typeof answer === 'object') return answer;
  const why = `${run.stderr ?? ''}${run.error?.message ?? ''}`.split(/\r?\n/).map((l) => l.trim()).find(Boolean);
  const reason = `${VERSION_CHECK}${args.length ? ` ${args[0]}` : ''} gave no answer${why ? `: ${why}` : ''}`;
  return { checked: false, tried: false, reason };
}

/** The lines that may hold a library back (BR-30): every line of the roadmap and every line under the Pack values. */
function holdLines(claude, roadmap) {
  const lines = (roadmap ?? '').split(/\r?\n/);
  const claudeLines = (claude ?? '').split(/\r?\n/);
  const start = claudeLines.findIndex((line) => /^### Pack values\s*$/.test(line));
  if (start !== -1) {
    for (const line of claudeLines.slice(start + 1)) {
      if (/^#{1,3} /.test(line)) break;
      lines.push(line);
    }
  }
  return lines;
}

/** The approved deviation that holds a package back at its version on a line outside `## Package upgrades`, or null. */
function approvedHold(claude, roadmap, deviationTable, name, version) {
  const hold = holdPattern(name, version);
  const devs = holdLines(claude, withoutSection(roadmap, UPGRADE_SECTION)).map((line) => hold.exec(line)?.[1]).filter(Boolean);
  return devs.find((dev) => deviationTable?.get(dev)?.decision === 'approved') ?? null;
}

/**
 * PortLessons BR-30 (kit 3.26.0), the porting rule's BR-30, as LessonsLearnedDeskizr BR-22 changes it (slice 8): the
 * stack's version check, when the stack pack installs one (scripts/port-versions.mjs), as { faults, notices, infos,
 * outdated, warnings, close }. A prerelease is a fault of the solution, unless a line of the roadmap or of the Pack values
 * names it at the version it has, held back by an approved deviation: "<name> <version> held back by DEV-<n>" (backticks
 * around the name or the version allowed). An outdated stable package is never a fault: not yet tried, a notice that names
 * `upgrade` (and at the close a fault); costly with no ruling in `## Package upgrades`, a warning with its estimated rework
 * (and at the close a fault); held back by an approved deviation, ruled later with a date not reached, or ruled upgrade
 * now, an info line. The target is never judged (kit 3.27.1). When the check cannot run, or cannot judge a library, a
 * notice says why, and nothing fails on it; a library whose newer version needs a newer target is an info line.
 */
function versionFaults(claude, roadmap, deviationTable) {
  const none = { faults: [], notices: [], infos: [], outdated: [], warnings: [], close: [] };
  if (!existsSync(join(ROOT, VERSION_CHECK))) return none;
  const answer = versionScript();
  if (answer.checked !== true) return { ...none, notices: [String(answer.reason ?? 'no reason given').split(/\r?\n/)[0]] };
  const solution = answer.solution ?? 'the solution';
  const oneLine = (text) => String(text ?? '').split(/\r?\n/)[0];
  const notices = (answer.unchecked ?? []).map((u) => `${u.where}: ${u.name} ${u.current}: ${oneLine(u.reason)}`);
  const infos = (answer.newer ?? []).map((n) => `${solution}: ${n.where}: ${n.name} ${n.current} is the latest stable version that supports ${n.framework}; ${n.latest} needs a newer target (BR-30, no fault)`);
  const lines = holdLines(claude, roadmap);
  const rows = upgradeRows(roadmap);
  const faults = [];
  const outdated = new Set();
  const warnings = new Set();
  const close = new Set();
  for (const found of answer.faults ?? []) {
    if (found.kind === 'package') {
      const upgrade = `${found.name} ${found.current} -> ${found.latest}`;
      const row = rows.find((r) => samePackage(r.name, found.name) && r.from === found.current && r.to === found.latest);
      const ruling = row ? rulingOf(row, deviationTable) : null;
      const held = row ? null : approvedHold(claude, roadmap, deviationTable, found.name, found.current);
      if (ruling?.kind === 'held' || held) infos.push(`${solution}: ${found.where}: ${found.name} ${found.current} held back by ${ruling?.dev ?? held} (BR-30, no fault)`);
      else if (ruling?.kind === 'later') infos.push(`${solution}: ${found.where}: ${upgrade} ruled later, ${ruling.date} (BR-30, no fault)`);
      else if (ruling?.kind === 'now') infos.push(`${solution}: ${found.where}: ${upgrade} ruled upgrade now (BR-30, no fault)`);
      else if (row) {
        warnings.add(`costly upgrade (warning, a question for the owner): ${upgrade}: ${reworkCounts(row.rework)}; rule it in the roadmap's Package upgrades`);
        close.add(`${upgrade} is a costly upgrade without a ruling: rule it in the roadmap's Package upgrades (upgrade now, held back by DEV-<n>, or later <date>)`);
      } else {
        outdated.add(`outdated (notice): ${upgrade}: not tried; \`node scripts/port.mjs upgrade\` upgrades it when the gates stay green`);
        close.add(`${upgrade} is not tried: run node scripts/port.mjs upgrade`);
      }
      continue;
    }
    if (!VERSION_KINDS[found.kind]) continue;
    const what = VERSION_KINDS[found.kind](found);
    const label = `${found.name} ${found.current}`;
    const hold = holdPattern(found.name, found.current);
    const devs = lines.map((line) => hold.exec(line)?.[1]).filter(Boolean);
    if (devs.some((dev) => deviationTable?.get(dev)?.decision === 'approved')) continue;
    const repair = devs.length
      ? `held back by ${[...new Set(devs)].join(', ')}, which is not approved: the hold needs an approved deviation`
      : `upgrade it, or hold it back with an approved deviation on its line in the roadmap or the Pack values: \`${label} held back by DEV-<n>\``;
    faults.push({ file: solution, fault: `${found.where}: ${what} (BR-30): ${repair}` });
  }
  return { faults, notices, infos, outdated: [...outdated], warnings: [...warnings], close: [...close] };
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
    const recorded = readReferenceRun(run, original, folder);
    faults.push(...recorded.faults.map((text) => ({ file: runRel, fault: text })));
    // BR-20: at the close, a question of the reference run is decided too.
    if (close) faults.push(...recorded.undecided.map((id) => ({ file: runRel, fault: `${id} is not answered` })));
  }
  const inventoryRel = `${folder}inventory.md`;
  const inventory = readOrNull(inventoryRel);
  const roadmapRel = `${folder}roadmap.md`;
  const deviationsRel = `${folder}deviations.md`;
  const roadmap = readOrNull(roadmapRel);
  const deviations = readOrNull(deviationsRel);
  // Kit 3.5.0: where each kind of id is defined, for the ids an artefact names. An artefact whose tables cannot be read
  // (a fault of its own) defines nothing to check against.
  const readable = (tables, names) => names.every((name) => tables.has(name));
  const homes = {
    inventory: inventory === null ? null : (() => {
      const { tables } = sectionTables(inventory, INVENTORY);
      return readable(tables, INVENTORY.filter((s) => s.prefix).map((s) => s.name)) ? { rel: inventoryRel, ids: inventoryIndex(inventory).ids } : null;
    })(),
    run: run === null ? null : (() => {
      const { tables } = sectionTables(run, REFERENCE_RUN);
      if (!readable(tables, ['Needs', 'Questions'])) return null;
      return { rel: runRel, ids: new Set([...firstColumn(tables.get('Needs').rows, NEED_ID), ...firstColumn(tables.get('Questions').rows, /^Q-\d+$/)]) };
    })(),
    roadmap: roadmap === null ? null : (() => {
      const { tables } = sectionTables(roadmap, ROADMAP);
      if (!readable(tables, ['Items', 'Questions for the owner'])) return null;
      return { rel: roadmapRel, ids: new Set([...firstColumn(tables.get('Items').rows, ITEM_ID), ...firstColumn(tables.get('Questions for the owner').rows, /^Q-\d+$/)]) };
    })(),
    deviations: deviations === null || headed(deviations.split(/\r?\n/), DEVIATION_COLUMNS) === null ? null : { rel: deviationsRel, ids: new Set(deviationRows(deviations).keys()) },
  };
  if (run !== null) faults.push(...referenceFaults(run, homes, homes.run).map((text) => ({ file: runRel, fault: text })));
  if (inventory !== null) {
    faults.push(...checkInventory(inventory, original).map((text) => ({ file: inventoryRel, fault: text })));
    faults.push(...referenceFaults(inventory, homes, homes.inventory).map((text) => ({ file: inventoryRel, fault: text })));
  }
  if (roadmap !== null) {
    const scanned = withoutCells(roadmap, ITEM_ID, ITEM_COLUMNS, ['Covers', 'Depends on', 'Deviations']);
    faults.push(...referenceFaults(scanned, homes, homes.roadmap).map((text) => ({ file: roadmapRel, fault: text })));
  }
  // Kit 3.6.0: the deviation rows, or null when the deviation table cannot be read (a fault of its own): the faults that
  // only follow from it are then left out. No deviation list at all is an empty one.
  const deviationTable = deviations === null ? new Map() : headed(deviations.split(/\r?\n/), DEVIATION_COLUMNS) === null ? null : deviationRows(deviations);
  if (roadmap !== null) {
    const rows = deviationTable ?? new Map();
    faults.push(...checkRoadmap(roadmap, inventory, deviationTable, original).map((text) => ({ file: roadmapRel, fault: text })));
    // BR-26: no item is beyond todo before the original runs; a dropped item never needed it.
    const started = [...itemStates(roadmap)].filter(([, state]) => STATES.includes(state) && state !== 'todo' && state !== 'dropped');
    const waits = started.length ? referenceRunWaits(folder, original) : [];
    if (waits.length) {
      const missing = waits.map((wait) => wait.what).join('; ');
      for (const [id, state] of started) faults.push({ file: roadmapRel, fault: `${id} is ${state} and the reference run is not green: ${missing}` });
    }
    if (close) faults.push(...closeFaults(roadmap, rows, inventoryFigures(inventory)).map((text) => ({ file: roadmapRel, fault: text })));
  } else if (close) {
    faults.push({ file: roadmapRel, fault: 'no roadmap: the close needs one' });
  }
  if (deviations !== null) {
    const items = roadmap === null ? new Set() : roadmapItems(roadmap);
    // items is null when the Items table cannot be read: checkDeviations then does not judge the items a row names.
    faults.push(...checkDeviations(deviations, items, original).map((text) => ({ file: deviationsRel, fault: text })));
    const scanned = withoutCells(deviations, DEVIATION_ID, DEVIATION_COLUMNS, ['Item']);
    faults.push(...referenceFaults(scanned, homes, homes.roadmap).map((text) => ({ file: deviationsRel, fault: text })));
  }
  const itemsDir = join(ROOT, `${folder}items`);
  const olderNotes = [];
  // Kit 3.31.0 (PortLessons BR-60): the notes whose Flaky line names tests, shown as notices.
  const flakyNotes = [];
  // LessonsLearnedDeskizr BR-14: the reviewed notes with flows and no walk record, named on one line each.
  const walkRecordNotes = [];
  if (existsSync(itemsDir)) {
    const states = roadmap === null ? new Map() : itemStates(roadmap);
    for (const id of readdirSync(itemsDir).sort()) {
      const noteRel = `${folder}items/${id}/note.md`;
      const note = readOrNull(noteRel);
      if (note === null) continue;
      faults.push(...checkNote(note, states.get(id), original, deviationTable).map((text) => ({ file: noteRel, fault: text })));
      if (olderNote(note, states.get(id))) olderNotes.push(noteRel);
      if (lacksWalkRecord(note, states.get(id))) walkRecordNotes.push(`port check: ${noteRel}: no walk record under ## Review (a note from before the walk record, LessonsLearnedDeskizr BR-14): its flows are read from the Walk-through line`);
      // Kit 3.31.0 (PortLessons BR-60): a recorded flaky gate is shown as a notice, never a fault.
      const flaky = /^- \*\*Flaky\*\*:[ \t]*(.*?)\s*$/m.exec(note)?.[1];
      if (flaky && /`[^`]+`/.test(flaky)) flakyNotes.push(`port check: notice: ${noteRel}: flaky gate: ${flaky}`);
      // LessonsLearnedDeskizr BR-19 (Q-7): at the close, a flaky test not yet fixed in a commit is a fault.
      if (close) for (const test of openFlakyTests(note)) faults.push({ file: noteRel, fault: `${id}: flaky test \`${test}\` is not fixed` });
      // Kit 3.5.0: a note's questions are its own or the roadmap's; its Deviations section has its own rule.
      // Kit 3.6.0: an id in code (the template's own example) or of another artefact (`inventory Q-12`) is none of the note's.
      const own = ownQuestionIds(withoutCode((sections(note).find((s) => s.name === 'Questions')?.lines ?? []).join('\n')));
      const questions = { rel: homes.roadmap?.rel ?? noteRel, ids: new Set([...own, ...(homes.roadmap?.ids ?? [])]) };
      const scanned = note.split(/\r?\n/).filter((line, i, all) => {
        const heading = all.slice(0, i + 1).reverse().find((l) => /^## /.test(l));
        return heading === undefined || !/^## Deviations\s*$/.test(heading);
      }).join('\n');
      faults.push(...referenceFaults(scanned, homes, questions).map((text) => ({ file: noteRel, fault: text })));
    }
  }
  // PortLessons BR-30 (kit 3.26.0, 3.27.1): the stack's version check; when it cannot run, or cannot judge a library, one
  // line each, and no fault for that alone; a library whose newer version needs a newer target, one line, no fault.
  // LessonsLearnedDeskizr BR-22 (slice 8): an outdated stable package is a notice, a costly one a warning, never a fault;
  // at the close, a package not tried and a costly one without a ruling are undecided questions (porting BR-20).
  const versions = versionFaults(claude, roadmap, deviationTable);
  faults.push(...versions.faults);
  if (close) faults.push(...versions.close.map((text) => ({ file: roadmapRel, fault: text })));
  const reportVersions = () => {
    for (const info of versions.infos) console.log(`port check: ${info}`);
    for (const line of versions.outdated) console.log(`port check: ${line}`);
    for (const line of versions.warnings) console.log(`port check: ${line}`);
    for (const notice of versions.notices) console.log(`port check: versions not checked: ${notice}`);
  };
  // PortLessons BR-23 (kit 3.22.0): an item in progress that waits for the owner on an open deviation is a wait, not a fault.
  const ownerWaits = roadmap === null || deviationTable === null ? [] : waitingOnOwner(roadmap, deviationTable);
  const reportWaits = () => {
    for (const { id, devs } of ownerWaits) console.log(`port check: ${id} is in progress, waiting for the owner on ${devs.join(', ')}`);
    // Kit 3.31.0 (PortLessons BR-60): the notices of the recorded flaky gates.
    for (const line of flakyNotes) console.log(line);
    // Kit 3.28.0 (PortLessons BR-48): a note without a Tests section is read in the older Seen red forms, and named.
    for (const rel of olderNotes) console.log(`port check: ${rel}: no ## Tests section (a note from before kit 3.28.0): its Seen red line is read in the older forms`);
    for (const line of walkRecordNotes) console.log(line);
  };
  if (!faults.length) {
    console.log('port check: green');
    // Kit 3.4.0: a green check is about form; it says when the reference run is not green yet.
    const runWaits = referenceRunWaits(folder, original);
    if (runWaits.length) console.log(`port check: the reference run is not green, waiting: ${runWaitIds(runWaits).join(', ')}`);
    reportVersions();
    reportWaits();
    return 0;
  }
  for (const { file, fault } of faults) console.log(`port check: ${file}: ${fault}`);
  reportVersions();
  reportWaits();
  return 1;
}

/**
 * next (BR-19): the first item in roadmap order that is todo, whose dependencies are all reviewed, accepted or dropped,
 * and whose deviations are all approved; an item of class Drop with its approved Drop is reported as to be set dropped,
 * not ported; an item of another class is ported without the part its approved Drop drops. When items are
 * todo and none is free, exit 3 with what they wait for and every undecided question; when none is todo, exit 4, unless an
 * item waits for the owner's manual validation (BR-29): then exit 3 naming it.
 */
function next() {
  const folder = portFolder(readOrNull(CLAUDE_MD));
  const roadmap = readOrNull(`${folder}roadmap.md`);
  if (roadmap === null) {
    console.log(`port next: no roadmap at ${folder}roadmap.md: plan-roadmap writes it`);
    // Kit 3.4.0: what the reference run waits for is named without a roadmap too.
    const runWaits = referenceRunWaits(folder, null);
    if (runWaits.length) {
      console.log(`waiting: ${runWaitIds(runWaits).join(', ')}`);
      for (const wait of runWaits) console.log(`- reference run: ${wait.what}`);
    }
    return 1;
  }
  // Kit 3.5.1: a table that cannot be read is never taken as empty.
  if (refuseUnreadable('next', unreadableTables(folder, roadmap, ['Items', 'Questions for the owner'], { deviations: true, run: true }))) return 1;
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
  // PortLessons BR-23 (kit 3.22.0): the items in progress an open deviation holds back, named with the deviation.
  const progressing = waitingOnOwner(roadmap, deviations);
  const inProgressHeld = (dev) => progressing.filter(({ devs }) => devs.includes(dev)).map(({ id }) => `${id} (in progress)`);
  if (!todo.length) {
    if (validations.length) {
      console.log(`waiting: ${validations.map((id) => `${id} manual validation of its flows`).join(', ')}`);
      for (const line of ownerLines()) console.log(line);
      return 3;
    }
    if (progressing.length) {
      const devs = [...new Set(progressing.flatMap(({ devs: open }) => open))].sort((a, b) => idNumber(a) - idNumber(b));
      console.log(`waiting: ${devs.join(', ')}`);
      console.log('to decide by the owner:');
      for (const dev of devs) console.log(`- ${dev}: open, holds back ${inProgressHeld(dev).join(', ')}`);
      return 3;
    }
    console.log('nothing left to port');
    return 4;
  }
  // BR-27: an item is named only when the reference run is green.
  const runWaits = referenceRunWaits(folder, null);
  // Kit 3.5.0: an undecided question of the roadmap that an item's row names holds the item back (BR-8).
  const undecided = (tables.get('Questions for the owner')?.rows ?? []).filter((row) => /^Q-\d+$/.test(row[0] ?? '') && !(row[3] ?? '')).map((row) => row[0]);
  // Kit 3.6.0: a question of another artefact (`inventory Q-2`, `reference run Q-2`) is not the roadmap's Q-2.
  const namedQuestions = (row) => [...new Set(ownQuestionIds(withoutCode(row.slice(1).join(' | ')), 'roadmap'))].filter((q) => undecided.includes(q));
  const edges = edgeRows(tables);
  const waiting = new Map();
  let free = false;
  for (const row of todo) {
    const id = row[0];
    const reasons = [];
    for (const dependency of idList(at(row, 'Depends on'))) {
      const state = states.get(dependency);
      if (!ENDED.includes(state)) reasons.push({ id: dependency, line: `- ${id}: dependency ${dependency} is ${state ?? 'no item'}` });
    }
    // Kit 3.5.0: the deviations it lists, the ones that name it, and the port-wide ones (BR-3).
    const concern = itemDeviations(id, at(row, 'Deviations'), deviations);
    for (const dev of concern.all) {
      const decision = deviations.get(dev)?.decision;
      if (decision !== 'approved') reasons.push({ id: dev, line: `- ${id}: deviation ${dev} is ${decision || 'not in the deviation list'}` });
    }
    for (const question of namedQuestions(row)) reasons.push({ id: question, line: `- ${id}: question ${question} is undecided` });
    // LessonsLearnedDeskizr BR-10: an edge behaviour case of the item without a ruling holds it, as an open question does.
    for (const { kind: edgeKind } of edges.filter((edge) => edge.id === id && unruled(edge.ruling))) {
      reasons.push({ id: `edge behaviour ${id} ${edgeKind}`, line: `- ${id} waits for the owner: edge behaviour ${edgeKind} has no ruling` });
    }
    if (!reasons.length && (runWaits.length || validations.length)) {
      free = true;
      break;
    }
    if (!reasons.length) {
      // Kit 3.28.1: an item is dropped only when its own class is Drop; an approved Drop an item of another class lists
      // drops that part of it, and the item is ported without it.
      const drop = at(row, 'Class') === 'Drop' && [...concern.listed, ...concern.named].find((dev) => deviations.get(dev)?.kind === 'Drop');
      console.log(drop
        ? `next: ${id} ${at(row, 'Item')}: Drop ${drop} is approved: set it \`dropped\`, do not port it`
        : `next: ${id} ${at(row, 'Item')}`);
      return 0;
    }
    waiting.set(id, { row, reasons });
  }
  const kind = (id) => [/^DEV-/, /^P-/, /^Q-/, /^edge behaviour /].findIndex((prefix) => prefix.test(id));
  const byKind = (a, b) => kind(a) - kind(b) || idNumber(a) - idNumber(b);
  const runIds = runWaitIds(runWaits);
  const owner = validations.map((id) => `${id} manual validation of its flows`);
  // The roadmap's own waits count only when no item is free: a free item waits for the reference run alone.
  if (free) {
    console.log(`waiting: ${[...new Set([...owner, ...runIds])].join(', ')}`);
    for (const line of ownerLines()) console.log(line);
    for (const wait of runWaits) console.log(`- reference run: ${wait.what}`);
    return 3;
  }
  // Kit 3.5.0 (BR-19): first what the owner must decide, each open deviation and each undecided question once, with the
  // items it holds back; then the first item in line, the first `todo` item in roadmap order, and what it waits for.
  const heldBack = (id) => [...waiting].filter(([, { reasons }]) => reasons.some((reason) => reason.id === id)).map(([item]) => item);
  const decide = [];
  for (const [dev, { decision, items: named }] of [...deviations].sort(([a], [b]) => idNumber(a) - idNumber(b))) {
    if (decision !== 'open') continue;
    const held = named === PORT_WIDE ? 'every item' : [...heldBack(dev), ...inProgressHeld(dev)].join(', ');
    decide.push({ id: dev, line: `- ${dev}: open${held ? `, holds back ${held}` : ''}` });
  }
  for (const question of undecided) {
    const held = heldBack(question).join(', ');
    decide.push({ id: question, line: `- ${question}: undecided${held ? `, holds back ${held}` : ''}` });
  }
  const [firstId, first] = [...waiting][0];
  const ids = [...new Set([...decide.map((wait) => wait.id), ...first.reasons.map((reason) => reason.id)])].sort(byKind);
  console.log(`waiting: ${[...new Set([...owner, ...runIds, ...ids])].join(', ')}`);
  for (const line of ownerLines()) console.log(line);
  for (const wait of runWaits) console.log(`- reference run: ${wait.what}`);
  if (decide.length) {
    console.log('to decide by the owner:');
    for (const { line } of decide) console.log(line);
  }
  console.log(`first in line: ${firstId} ${at(first.row, 'Item')}`);
  for (const line of new Set(first.reasons.map((reason) => reason.line))) console.log(line);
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

/**
 * Kit 3.6.0 (BR-20): a total as it can be told. Over figures that are all recorded, the sum. Over pending or empty
 * figures it says so: `pending` when none is recorded, else the sum `so far`, and the count, `<n> of <m> figures pending
 * or empty`; a figure `not recorded` is left out of the sum and counted, `<n> of <m> figures not recorded`.
 */
function totalOf(figures, sum) {
  const pending = figures.filter((figure) => figure === '' || figure === 'pending').length;
  const notRecorded = figures.filter((figure) => figure === NOT_RECORDED).length;
  const counted = figures.length - pending - notRecorded;
  let text = counted ? sum : pending ? 'pending' : notRecorded ? NOT_RECORDED : sum;
  if (counted && pending) text += ' so far';
  const counts = [];
  if (pending) counts.push(`${pending} of ${figures.length} figures pending or empty`);
  if (notRecorded) counts.push(`${notRecorded} of ${figures.length} figures not recorded`);
  return [text, ...counts].join(', ');
}

/** cost (BR-20): every cost row of the roadmap (the phases, then the items), the three totals, and every pending or empty figure. */
function cost() {
  const folder = portFolder(readOrNull(CLAUDE_MD));
  const rel = `${folder}roadmap.md`;
  const roadmap = readOrNull(rel);
  if (roadmap === null) {
    console.log(`port cost: no roadmap at ${rel}: plan-roadmap writes it`);
    return 1;
  }
  // Kit 3.5.1: a table that cannot be read is never taken as empty: no row silently left out.
  if (refuseUnreadable('cost', unreadableTables(folder, roadmap, ['Items', 'Costs']))) return 1;
  const { tables } = sectionTables(roadmap, ROADMAP);
  const costColumns = ROADMAP.find((s) => s.name === 'Costs').columns;
  // Kit 3.5.0: the analysis keeps its figures in the inventory's Cost; they stand for the Costs row `analyse`.
  const analysis = inventoryFigures(readOrNull(`${folder}inventory.md`));
  const figuresOf = (row, columns) => FIGURES.map((name) => phaseFigure(row[0], name, row[columns.indexOf(name)] ?? '', analysis));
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
  console.log(`total agent cost: ${totalOf(rows.map((row) => row.figures[0]), agentTotal(rows.map((row) => row.figures[0])))}`);
  console.log(`total elapsed: ${totalOf(rows.map((row) => row.figures[1]), hours(sum(1)))}`);
  console.log(`total owner time: ${totalOf(rows.map((row) => row.figures[2]), hours(sum(2)))}`);
  console.log(`pending figures: ${pending.length || 'none'}`);
  for (const line of pending) console.log(line);
  return 0;
}

/**
 * preflight (PortLessons BR-32, kit 3.30.0): for the next <n> `todo` rows in roadmap order (3 by default), everything
 * the owner can decide in one sitting before they are built: each open deviation that concerns them with its
 * recommendation, each undecided question of the roadmap with its recommended answer, each dependency not yet ended,
 * and each item of size L, to split. It only reads; exit 0, 1 without a roadmap, 2 on a count that is no whole number.
 */
function preflight(count = '3') {
  if (!/^[1-9]\d*$/.test(count)) return usage();
  const folder = portFolder(readOrNull(CLAUDE_MD));
  const roadmap = readOrNull(`${folder}roadmap.md`);
  if (roadmap === null) {
    console.log(`port preflight: no roadmap at ${folder}roadmap.md: plan-roadmap writes it`);
    return 1;
  }
  if (refuseUnreadable('preflight', unreadableTables(folder, roadmap, ['Items', 'Questions for the owner'], { deviations: true }))) return 1;
  const deviationsText = readOrNull(`${folder}deviations.md`);
  const deviations = deviationsText === null ? new Map() : deviationRows(deviationsText);
  const recommendations = new Map((deviationsText === null ? [] : headed(deviationsText.split(/\r?\n/), DEVIATION_COLUMNS)?.rows ?? [])
    .map((row) => [row[0], column(row, 'Recommendation')]));
  const { tables } = sectionTables(roadmap, ROADMAP);
  const at = (row, name) => row[ITEM_COLUMNS.indexOf(name)] ?? '';
  const items = (tables.get('Items')?.rows ?? []).filter((row) => ITEM_ID.test(row[0] ?? ''));
  const states = new Map(items.map((row) => [row[0], at(row, 'State')]));
  const batch = items.filter((row) => at(row, 'State') === 'todo').slice(0, Number(count));
  const edges = edgeRows(tables);
  console.log(`preflight: ${batch.map((row) => row[0]).join(', ') || 'no item todo'}`);
  const lines = [];
  const held = new Map();
  for (const row of batch) {
    for (const dev of itemDeviations(row[0], at(row, 'Deviations'), deviations).all) {
      if (deviations.get(dev)?.decision === 'approved') continue;
      if (!held.has(dev)) held.set(dev, []);
      held.get(dev).push(row[0]);
    }
  }
  for (const [dev, ids] of [...held].sort(([a], [b]) => idNumber(a) - idNumber(b))) {
    const decision = deviations.get(dev)?.decision || 'not in the deviation list';
    lines.push(`- ${dev}: ${decision}, holds back ${ids.join(', ')}; recommended: ${recommendations.get(dev) || 'none written'}`);
  }
  for (const row of tables.get('Questions for the owner')?.rows ?? []) {
    if (/^Q-\d+$/.test(row[0] ?? '') && !(row[3] ?? '')) lines.push(`- ${row[0]}: undecided; recommended: ${row[2] || 'none written'}`);
  }
  for (const row of batch) {
    for (const dependency of idList(at(row, 'Depends on'))) {
      const state = states.get(dependency);
      if (!ENDED.includes(state) && !batch.some((other) => other[0] === dependency)) lines.push(`- ${row[0]}: dependency ${dependency} is ${state ?? 'no item'}`);
    }
    if (at(row, 'Size') === 'L') lines.push(`- ${row[0]}: size L: split it before it is built`);
    // Kit 3.31.0 (PortLessons BR-56): scope against the later rows, and a count the row's own list does not reach.
    const covers = idList(at(row, 'Covers'));
    const later = items.slice(items.indexOf(row) + 1);
    for (const id of covers) {
      const claims = later.filter((other) => idList(at(other, 'Covers')).includes(id)).map((other) => other[0]);
      if (claims.length) lines.push(`- ${row[0]}: covers ${id}, which the later row${claims.length > 1 ? 's' : ''} ${claims.join(', ')} also claim${claims.length > 1 ? '' : 's'}: decide which row owns it`);
    }
    const named = /\b(\d+)\s+([A-Za-z][\w-]*)/.exec(at(row, 'Item'));
    if (named && Number(named[1]) > 1 && Number(named[1]) > covers.length) lines.push(`- ${row[0]}: names ${named[1]} ${named[2]}, its Covers lists ${covers.length}: decide the scope before the build`);
    // LessonsLearnedDeskizr BR-9: the original's edge behaviour, each kind checked, each case ruled before the build.
    const cases = edges.filter((edge) => edge.id === row[0]);
    for (const kind of EDGE_KINDS) if (!cases.some((edge) => edge.kind === kind)) lines.push(`- ${row[0]}: edge behaviour not checked: ${kind}`);
    for (const edge of cases.filter((found) => unruled(found.ruling))) {
      lines.push(`- ${row[0]}: edge behaviour ${edge.kind} has no ruling; recommended: ${edge.ruling.replace(RECOMMENDED, '') || 'none written'}`);
    }
  }
  console.log(lines.length ? 'to decide by the owner before the build:' : 'nothing to decide before the build');
  for (const line of lines) console.log(line);
  return 0;
}

/**
 * LessonsLearnedDeskizr BR-6: an item's four steps in order, each with the note lines that prove it, as { section, label,
 * proven(value, text) }. build: the Reference gate, Seen red on the port and Item gate lines of Proof; evidence: the Mutation
 * line and the Feature gate line of Proof; walk: the Review that `reviewed` needs (PARITY, or NOT WALKED with the owner's
 * Walk-through line; the Walk-through line for a note with flows); verify: the Review line `Verified: green, <date>, ...`.
 */
const STEPS = ['build', 'evidence', 'walk', 'verify'];
const VERIFIED = /^green, \d{4}-\d{2}-\d{2}\b/;

/** The first note line a step lacks, as `Proof line <label>` or `Review line <label>`, or null when the step is proven. */
function stepGap(step, text) {
  const found = sections(text);
  const linesOf = (name) => new Map([...(found.find((s) => s.name === name)?.lines ?? []).join('\n').matchAll(/^- \*\*(.+?)\*\*:[ \t]*(.*?)\s*$/gm)].map((m) => [m[1], m[2]]));
  const proof = linesOf('Proof');
  const templateText = [...placeholders(NOTE_TEMPLATE), '<the failure\'s message>'];
  const stands = (label, pattern) => {
    const value = proof.get(label);
    return value !== undefined && pattern.test(value) && !templateText.some((placeholder) => value.includes(placeholder));
  };
  const strict = found.some((s) => s.name === 'Tests');
  const pattern = (label) => (strict && label === 'Seen red on the port' ? /\S/ : PROOF.find((p) => p.label === label).pattern);
  if (step === 'build') return ['Reference gate', 'Seen red on the port', 'Item gate'].map((label) => (stands(label, pattern(label)) ? null : `Proof line ${label}`)).find(Boolean) ?? null;
  if (step === 'evidence') {
    if (!stands('Mutation', pattern('Mutation'))) return 'Proof line Mutation';
    return stands('Feature gate', /^Verification green:/) ? null : 'Proof line Feature gate';
  }
  const reviewSection = found.find((s) => s.name === 'Review')?.lines ?? [];
  if (step === 'walk') {
    // DIFFERENCES is no walk done: the repair of port-item § 5 runs in the walk step, and the review again.
    if (!['PARITY', 'NOT WALKED'].includes(verdictOf(reviewLines(reviewSection)))) return 'Review line Verdict';
    const flows = found.find((s) => s.name === 'Flows');
    const flowCount = flows ? (table(flows.lines)?.rows ?? []).filter((row) => /^W-\d+$/.test(row[0] ?? '')).length : 0;
    return reviewFaults(reviewSection, 'reviewed', flowCount).length ? 'Review line Walk-through' : null;
  }
  return VERIFIED.test(reviewLines(reviewSection).get('Verified') ?? '') ? null : 'Review line Verified';
}

/**
 * step <id> [<step>] (LessonsLearnedDeskizr BR-6): without a step, prints the item's next step from its note's Proof and
 * Review lines, `build`, `evidence`, `walk`, `verify` or `done` (no note: `build`); with one, prints it when every earlier
 * step is proven, and otherwise refuses it naming the first missing line. Exit codes: 0 printed; 1 refused, no roadmap, or
 * an id the roadmap does not hold; 2 a usage error.
 */
function step(id, asked, ...rest) {
  if (!ITEM_ID.test(id ?? '') || rest.length || (asked !== undefined && !STEPS.includes(asked))) return usage();
  const folder = portFolder(readOrNull(CLAUDE_MD));
  const roadmap = readOrNull(`${folder}roadmap.md`);
  if (roadmap === null) {
    console.log(`port step: no roadmap at ${folder}roadmap.md: plan-roadmap writes it`);
    return 1;
  }
  if (!itemStates(roadmap).has(id)) {
    console.log(`port step: ${id} is not an item of the roadmap`);
    return 1;
  }
  const note = readOrNull(`${folder}items/${id}/note.md`) ?? '';
  const gaps = STEPS.map((name) => ({ name, gap: stepGap(name, note) }));
  if (asked === undefined) {
    console.log(gaps.find(({ gap }) => gap)?.name ?? 'done');
    return 0;
  }
  const missing = gaps.slice(0, STEPS.indexOf(asked)).find(({ gap }) => gap);
  if (missing) {
    console.log(`step \`${asked}\` of \`${id}\` needs \`${missing.name}\` first: \`${missing.gap}\``);
    return 1;
  }
  console.log(asked);
  return 0;
}

/**
 * The roadmap with its `## Package upgrades` rows of the given packages removed and the new rows added after the others;
 * the section is written before `## Status` (or at the end) when it is missing and there is a row to write.
 */
function withUpgradeRows(text, rows, dropped) {
  // Each line keeps its own ending; a line written here takes the text's (CRLF when the text has one).
  const eol = '\n';
  const cr = text.includes('\r\n') ? '\r' : '';
  const lines = text.split('\n');
  const render = (cells) => `| ${cells.join(' | ')} |${cr}`;
  const header = [render(UPGRADE_COLUMNS), `|${UPGRADE_COLUMNS.map(() => '---').join('|')}|${cr}`];
  const start = lines.findIndex((line) => line.trim() === `## ${UPGRADE_SECTION}`);
  if (start === -1) {
    if (!rows.length) return text;
    const block = [`## ${UPGRADE_SECTION}${cr}`, cr, ...header, ...rows.map(render), cr];
    const status = lines.findIndex((line) => /^## Status\s*$/.test(line));
    if (status !== -1) lines.splice(status, 0, ...block);
    else {
      if (lines[lines.length - 1] === '') lines.pop();
      lines.push(cr, ...block, '');
    }
    return lines.join(eol);
  }
  let end = lines.findIndex((line, i) => i > start && /^## /.test(line));
  if (end === -1) end = lines.length;
  const at = lines.findIndex((line, i) => i > start && i < end && line.trimStart().startsWith('|'));
  if (at === -1) {
    lines.splice(start + 1, 0, cr, ...header, ...rows.map(render));
    return lines.join(eol);
  }
  let count = 0;
  while (at + 2 + count < end && lines[at + 2 + count].trimStart().startsWith('|')) count += 1;
  const kept = lines.slice(at + 2, at + 2 + count).filter((line) => !dropped.some((name) => samePackage(cells(line)[0], name)));
  lines.splice(at + 2, count, ...kept, ...rows.map(render));
  return lines.join(eol);
}

/** The estimated rework of a red trial, for its roadmap cell: the build errors and their files, the failing tests. */
function reworkCell(result) {
  const files = result.files ?? [];
  const failing = result.failing ?? [];
  const list = (names) => (names.length ? ` (${names.map((name) => `\`${name}\``).join(', ')})` : '');
  const checkRed = result.green && result.checkGreen === false ? '; the port check red' : '';
  return `${result.errors ?? 0} build errors in ${files.length} files${list(files)}, ${failing.length} failing tests${list(failing)}${checkRed}`;
}

/**
 * upgrade (LessonsLearnedDeskizr BR-20, BR-21): tries every outdated stable package at its latest stable version for the
 * target, through the stack's trial (scripts/port-versions.mjs --trial), then the port check. All green: every upgrade is
 * cheap and stays in the working tree. Red: one at a time, in the version check's order, each on top of the ones kept;
 * a package red on its own is costly: undone, and its row written in the roadmap's `## Package upgrades` for the owner.
 * A package whose row there has the same From and To was tried already and is not tried again; one held back by an
 * approved deviation on a line outside that section is left as it is. Apart from the cheap upgrades the tree is left as
 * it was found (the gate record too when nothing is kept). A trial that cannot run changes nothing: `upgrade: not tried`.
 * Exit codes: 0 done (whatever the outcome); 1 no roadmap, or the port check red before any upgrade; 2 a usage error.
 */
function upgrade(...args) {
  if (args.length) return usage();
  const claude = readOrNull(CLAUDE_MD);
  const folder = portFolder(claude);
  const roadmapRel = `${folder}roadmap.md`;
  const roadmap = readOrNull(roadmapRel);
  if (roadmap === null) {
    console.log(`port upgrade: no roadmap at ${roadmapRel}: plan-roadmap writes it`);
    return 1;
  }
  const notTried = (why) => {
    console.log(`upgrade: not tried: ${String(why ?? 'no reason given').split(/\r?\n/)[0]}`);
    return 0;
  };
  if (!existsSync(join(ROOT, VERSION_CHECK))) return notTried(`no version check of the stack is installed (${VERSION_CHECK})`);
  const answer = versionScript();
  if (answer.checked !== true) return notTried(answer.reason);
  const deviationsText = readOrNull(`${folder}deviations.md`);
  const deviationTable = deviationsText === null || headed(deviationsText.split(/\r?\n/), DEVIATION_COLUMNS) === null ? new Map() : deviationRows(deviationsText);
  const rows = upgradeRows(roadmap);
  const seen = new Set();
  const candidates = [];
  for (const found of answer.faults ?? []) {
    if (found.kind !== 'package' || seen.has(found.name.toLowerCase())) continue;
    seen.add(found.name.toLowerCase());
    const upgradeText = `${found.name} ${found.current} -> ${found.latest}`;
    const row = rows.find((r) => samePackage(r.name, found.name) && r.from === found.current && r.to === found.latest);
    if (row) {
      const ruling = rulingOf(row, deviationTable);
      const said = { held: `held back by ${ruling.dev}`, later: `ruled later, ${ruling.date}`, now: 'ruled upgrade now', none: 'waits for the owner\'s ruling' }[ruling.kind];
      console.log(`upgrade: skipped: ${upgradeText}: tried on ${row.tried}; ${said}`);
      continue;
    }
    const held = approvedHold(claude, roadmap, deviationTable, found.name, found.current);
    if (held) {
      console.log(`upgrade: skipped: ${found.name} ${found.current} held back by ${held}`);
      continue;
    }
    candidates.push(found);
  }
  if (!candidates.length) {
    console.log('upgrade: nothing to upgrade');
    return 0;
  }
  const portCheck = () => spawnSync(process.execPath, [fileURLToPath(import.meta.url), 'check'], { cwd: ROOT, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024, timeout: 60 * 60 * 1000 }).status === 0;
  if (!portCheck()) {
    console.log('upgrade: not tried: the port check is red before any upgrade: run node scripts/port.mjs check');
    return 1;
  }
  const gatesRel = '.claude/gates.json';
  const gatesBefore = readOrNull(gatesRel);
  const undo = (changed) => { for (const { file, before } of changed ?? []) writeFileSync(join(ROOT, file), before); };
  const tryOn = (packages) => {
    const result = versionScript(['--trial', ...packages.map((p) => `${p.name}=${p.latest}`)], 4 * 60 * 60 * 1000);
    if (result.tried !== true) return { tried: false, reason: result.reason };
    if (result.green) {
      result.checkGreen = portCheck();
      if (!result.checkGreen) undo(result.changed);
    }
    return result;
  };
  const cheapLine = (p) => `upgrade: cheap: ${p.name} ${p.current} -> ${p.latest} (build, feature gate and port check green)`;
  const kept = [];
  const costly = [];
  const all = tryOn(candidates);
  if (!all.tried) {
    return notTried(all.reason);
  }
  if (all.green && all.checkGreen) kept.push(...candidates);
  else if (candidates.length === 1) costly.push({ found: candidates[0], result: all });
  else {
    for (const found of candidates) {
      const one = tryOn([found]);
      if (!one.tried) console.log(`upgrade: not tried: ${found.name} ${found.current} -> ${found.latest}: ${String(one.reason ?? '').split(/\r?\n/)[0]}`);
      else if (one.green && one.checkGreen) kept.push(found);
      else costly.push({ found, result: one });
    }
  }
  for (const found of kept) console.log(cheapLine(found));
  const commit = (git(ROOT, 'rev-parse', '--short', 'HEAD') ?? '').trim() || 'no commit';
  const written = costly.map(({ found, result }) => {
    const cell = reworkCell(result);
    const counts = reworkCounts(cell);
    console.log(`upgrade: costly: ${found.name} ${found.current} -> ${found.latest}: ${counts}; undone, written to the roadmap for the owner`);
    // An earlier ruling stays only when it holds the package back at the version it still has (an approved deviation).
    const earlier = rows.find((r) => samePackage(r.name, found.name) && r.from === found.current && rulingOf(r, deviationTable).kind === 'held');
    return [found.name, found.current, found.latest, `${localDate()}, ${commit}`, cell, earlier ? earlier.ruling : ''];
  });
  const dropped = [...kept, ...costly.map(({ found }) => found)].map((found) => found.name);
  const next = withUpgradeRows(roadmap, written, dropped);
  if (next !== roadmap) writeFileSync(join(ROOT, roadmapRel), next);
  // The gate record keeps the trees the gates were green on; with nothing kept, it is left as it was found.
  if (!kept.length) {
    const gates = join(ROOT, gatesRel);
    if (gatesBefore === null) {
      if (existsSync(gates)) rmSync(gates);
    } else writeFileSync(gates, gatesBefore);
  }
  return 0;
}

function usage() {
  console.error('usage: node scripts/port.mjs check [--close]|next|cost|preflight [<n>]|step <id> [build|evidence|walk|verify]|upgrade');
  return 2;
}

const COMMANDS = { check, next, cost, preflight, step, upgrade };
const command = COMMANDS[process.argv[2]];
process.exit(command ? command(...process.argv.slice(3)) : usage());
