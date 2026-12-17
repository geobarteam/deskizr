// The porting pack (spec _specs/PortingPack/spec.md), grown per slice. Test names carry the criterion as `Porting AC-<n>`.
// Integration: the installer of a copy of the kit run as a child process against an empty temporary project.
// Unit: the pack sources as data, with a planted pack where a check must be seen failing.

import assert from 'node:assert/strict';
import { execFileSync, spawn, spawnSync } from 'node:child_process';
import { copyFileSync, cpSync, existsSync, mkdirSync, readdirSync, readFileSync, rmSync, symlinkSync, writeFileSync } from 'node:fs';
import { once } from 'node:events';
import { createServer } from 'node:net';
import { dirname, join, relative } from 'node:path';
import { after, before, describe, test } from 'node:test';
import { pathToFileURL } from 'node:url';
import { frontmatterField, frontmatterList, packValueLabels, templatePackValues } from '../tools/pack-checks.mjs';
import { kitPacks, packSources, readPack } from '../tools/packs.mjs';
import { cleanup, install, KIT, kitCopy, project, record, sha, tempDir, tree } from './helpers.mjs';

// The kit's current version: every test that reads what the kit carries now reads this one. Slice 21 moved it to 3.7.1, slice 23 to 3.8.0, slice 22 to 3.9.0, slice 24 to 3.10.0; slice 1 of the scaffold pack to 3.11.0, slice 2 to 3.12.0, slice 3 to 3.13.0, slice 4 to 3.14.0, slice 5 to 3.15.0; slice 1 of the owner grants to 3.16.0; slice 1 of the port lessons to 3.17.0, slice 2 to 3.18.0, slice 3 to 3.19.0, slice 4 to 3.20.0, its correction to 3.20.1; slice 5 to 3.21.0; slice 6 to 3.22.0; build-slice on Sonnet to 3.23.0; slice 7 of the port lessons to 3.24.0; slice 8 to 3.25.0, its corrections to 3.25.1 and 3.25.2; slice 9 to 3.26.0; slice 10 to 3.27.0, the correction of slice 9 to 3.27.1; build-slice on Opus 5.5 at low effort to 3.27.2; slice 11 of the port lessons to 3.28.0; the fix of a partial Drop to 3.28.1; the dev branch flow to 3.29.0; slice 12 of the port lessons to 3.30.0; slice 13 to 3.31.0.
const KIT_NOW = '3.32.0';

const RULE = '.claude/rules/porting.md';
const TEMPLATES = ['inventory', 'roadmap', 'deviations', 'note', 'reference-run'].map((name) => `.claude/templates/port-${name}-template.md`);
const PACK_FILES = [RULE, ...TEMPLATES];
const PROCESS = { name: 'porting', rule: 'porting', unit: 'roadmap item' };

const read = (dir, rel) => readFileSync(join(dir, rel), 'utf8');
/** The installer's output rows as { path: action }. */
const rows = (stdout) => Object.fromEntries(stdout.split(/\r?\n/)
  .map((line) => /^(\S.*?)\s{2,}(\S+)(?:\s{2}\(.*\))?$/.exec(line)).filter(Boolean).map((m) => [m[2], m[1].trim()]));

/**
 * AC-5: the rule-scope faults of a pack: a process whose rule is not one of the pack's rules or has a `paths` scope,
 * and every other rule without a `paths` scope. A pack without a process may have no unscoped rule at all.
 */
function ruleScopeFaults(kit, pack) {
  const declared = readPack(kit, pack);
  const sources = packSources(kit, pack);
  const unscoped = (rule) => {
    const source = sources.find((s) => s.target === `.claude/rules/${rule}.md`);
    return !source || (frontmatterList(source.text, 'paths') ?? []).length === 0;
  };
  const faults = [];
  const processRule = declared.process?.rule ?? null;
  if (processRule !== null && !declared.rules.includes(processRule)) faults.push(`process rule ${processRule} is not one of the pack's rules`);
  if (processRule !== null && declared.rules.includes(processRule) && !unscoped(processRule)) faults.push(`process rule ${processRule} has a paths scope`);
  for (const rule of declared.rules.filter((name) => name !== processRule && unscoped(name))) faults.push(`rule ${rule} has no paths scope`);
  return faults;
}

/** AC-8: the stack terms no text of the porting pack may name. */
const STACK_TERMS = [/\.NET\b/i, /C#/, /NuGet/i, /csproj/i, /Entity Framework/i, /ASP\.NET/i, /\bJava/i, /\bnpm\b/i, /\bdotnet\b/i, /Stryker/i,
  // Slice 16 (AC-45): nor a browser tool; the Project settings name the one a port uses.
  /Playwright/i, /Puppeteer/i, /Selenium/i, /Cypress/i, /WebDriver/i, /Chrome DevTools/i];
const stackHits = (text) => STACK_TERMS.filter((term) => term.test(text)).map(String);

describe('Porting slice 1: the porting pack installs at level 2 and records its process', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-1: level 2 with --packs porting puts the guards, the review agents, the rule and the five templates in place, no level 3 file, and records the process', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting');
    assert.equal(run.status, 0, run.output);
    for (const rel of ['.claude/hooks/guard.mjs', '.claude/hooks/verify.mjs', '.claude/agents/spec-critic.md', '.claude/agents/spec-reviewer.md']) {
      assert.ok(existsSync(join(dir, rel)), `${rel} is not installed`);
    }
    assert.match(read(dir, '.claude/settings.json'), /guard\.mjs/, 'the guard is not in settings.json');
    for (const rel of PACK_FILES) assert.ok(existsSync(join(dir, rel)), `${rel} is not installed`);
    assert.ok(!existsSync(join(dir, '.claude/rules/spec-driven.md')), 'the spec-driven rules file is installed at level 2');
    // Slice 5: the pack brings skills of its own (analyse-source), so the check is on the kit's level 3 skills by name.
    // Kit 3.28.0 (PortLessons BR-50): but build-slice, which the pack brings for port-item's reference (AC-58).
    for (const name of readdirSync(join(KIT, '.claude/skills')).filter((skill) => skill !== 'build-slice')) {
      assert.ok(!existsSync(join(dir, '.claude/skills', name)), `the level 3 skill ${name} is installed at level 2`);
    }
    const rec = record(dir);
    assert.equal(rec.level, 2);
    assert.deepEqual(rec.packs, ['porting']);
    for (const rel of PACK_FILES) assert.equal(rec.files[rel], sha(read(dir, rel)), `${rel} not recorded with its hash`);
    assert.deepEqual(rec.process, PROCESS, 'the record does not hold the process');
    assert.match(run.stdout, /^process: porting \(rule \.claude\/rules\/porting\.md, unit of work: roadmap item\)$/m, 'the output does not name the process');
  });

  test('Porting AC-2: a second run keeps level, pack and process with every pack file same; --packs none removes the unchanged pack files and the process, keeps and lists a changed template', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const again = install(kit, 'apply', dir);
    assert.equal(again.status, 0, again.output);
    const kept = record(dir);
    assert.equal(kept.level, 2);
    assert.deepEqual(kept.packs, ['porting']);
    assert.deepEqual(kept.process, PROCESS);
    for (const rel of PACK_FILES) assert.equal(rows(again.stdout)[rel], 'same', `${rel} is not same:\n${again.stdout}`);

    const changed = TEMPLATES[1];
    writeFileSync(join(dir, changed), `${read(dir, changed)}\nThe project's own line.\n`);
    const none = install(kit, 'apply', dir, '--packs', 'none');
    assert.equal(none.status, 0, none.output);
    for (const rel of PACK_FILES.filter((p) => p !== changed)) assert.ok(!existsSync(join(dir, rel)), `${rel} was not removed`);
    assert.ok(existsSync(join(dir, changed)), 'the changed template was removed');
    assert.match(none.stdout, new RegExp(`^modified, kept\\s+${changed.replace(/[.]/g, '\\.')}\\s+\\(no longer part of the install\\)$`, 'm'), 'the changed template is not listed');
    const rec = record(dir);
    assert.deepEqual(rec.packs, []);
    assert.ok(!('process' in rec), 'the record still holds a process');
    assert.doesNotMatch(none.stdout, /^process:/m, 'the output still names a process');
  });

});

describe('Porting slice 1: the pack sources', () => {
  after(cleanup);

  // That every declared template has its file is checked with the other kinds in pack-sources.test.mjs (AC-13, Porting AC-5).
  test('Porting AC-5: porting declares its process and its five templates; a process rule is one of its pack\'s rules and the only unscoped one', () => {
    const porting = readPack(KIT, 'porting');
    assert.deepEqual(porting.process, PROCESS);
    assert.deepEqual(porting.templates, TEMPLATES.map((rel) => rel.split('/').pop()));
    for (const pack of kitPacks(KIT)) {
      assert.deepEqual(ruleScopeFaults(KIT, pack), [], `pack ${pack}`);
    }
    assert.equal(readPack(KIT, 'dotnet-shared').process, null, 'a pack without a process declares one');
  });

  test('Porting AC-5: a planted second unscoped rule, and a process rule that is not the pack\'s, fail the check', () => {
    const kit = tempDir('planted-kit');
    const put = (rel, text) => { mkdirSync(join(kit, rel, '..'), { recursive: true }); writeFileSync(join(kit, rel), text); };
    put('packs/planted/pack.json', JSON.stringify({ rules: ['flow', 'extra'], process: { name: 'flow', rule: 'flow', unit: 'step' } }));
    put('packs/planted/rules/flow.md', '# Flow\n');
    put('packs/planted/rules/extra.md', '---\ndescription: x\n---\n# Extra\n');
    assert.deepEqual(ruleScopeFaults(kit, 'planted'), ['rule extra has no paths scope']);
    put('packs/planted/pack.json', JSON.stringify({ rules: ['extra'], process: { name: 'flow', rule: 'flow', unit: 'step' } }));
    assert.deepEqual(ruleScopeFaults(kit, 'planted'), ['process rule flow is not one of the pack\'s rules', 'rule extra has no paths scope']);
    put('packs/planted/pack.json', JSON.stringify({ rules: ['flow'], process: { name: 'flow', rule: 'flow', unit: 'step' } }));
    put('packs/planted/rules/flow.md', '---\npaths:\n  - "src/**"\n---\n# Flow\n');
    assert.deepEqual(ruleScopeFaults(kit, 'planted'), ['process rule flow has a paths scope']);
  });

  test('Porting AC-8: no text of the porting pack names a stack', () => {
    const sources = packSources(KIT, 'porting');
    assert.ok(sources.length >= 5, 'the porting pack has no rule and templates to check');
    for (const source of sources) assert.deepEqual(stackHits(source.text), [], `${source.rel} names a stack`);
  });

  test('Porting AC-8: a planted stack term fails', () => {
    for (const planted of ['Port the .NET Framework app', 'every C# file', 'restore from NuGet', 'the csproj', 'Entity Framework migrations',
      'ASP.NET MVC', 'a Java service', 'run npm install', 'dotnet test', 'Stryker.NET',
      'the Playwright MCP server', 'Puppeteer', 'a Selenium grid', 'Cypress', 'a WebDriver session', 'the Chrome DevTools MCP server']) {
      assert.notDeepEqual(stackHits(`Some text.\n${planted}\n`), [], `not found: ${planted}`);
    }
    assert.deepEqual(stackHits('Port the original, then check the network and the internet layer.'), []);
  });
});

describe('Porting slice 1: the porting rule (AC-7)', () => {
  const rule = () => readFileSync(join(KIT, 'packs/porting/rules/porting.md'), 'utf8');
  /** The rule's table row that starts with the given first cell. */
  const row = (first) => {
    const found = rule().split(/\r?\n/).filter((line) => line.startsWith(`| ${first} |`));
    assert.equal(found.length, 1, `the rule has ${found.length} rows for ${first}`);
    return found[0];
  };
  const says = (text, terms, what) => { for (const term of terms) assert.match(text, term, `${what} does not say ${term}`); };

  test('Porting AC-7: the rule has no paths scope, so it loads in every session', () => {
    assert.deepEqual(frontmatterList(rule(), 'paths') ?? [], []);
  });

  const PHASES = [
    ['0. Set up', [/level 2/, /`porting`/, /first commit/], /The owner/],
    ['2. Analyse', [/`analyse-source`/, /`_port\/inventory\.md`/], /Claude/],
    ['3. Roadmap', [/`plan-roadmap`/, /`_port\/roadmap\.md`/, /`_port\/deviations\.md`/], /The owner: each deviation and each question, nothing else/],
    ['4. Port an item', [/parity tests/i, /`_port\/items\/<id>\/note\.md`/, /`ported`/], /Claude/],
    ['5. Parity review', [/`parity-reviewer`/, /`artifacts\/<id>-parity-report\.md`/, /`reviewed`/], /The reviewer/],
    ['6. Accept', [/own time/, /`accepted`/], /The owner/],
    ['7. Close', [/security review/i, /closed/i], /The owner/],
  ];
  for (const [phase, terms, decides] of PHASES) {
    test(`Porting AC-7: the phase ${phase}, what it writes where and who decides`, () => {
      const line = row(phase);
      says(line, terms, phase);
      assert.match(line.split('|')[5], decides, `${phase}: who decides`);
    });
  }

  const RULES = {
    'BR-1': [/source of truth/, /recorded commit/, /the code wins/],
    'BR-2': [/\*\*Port\*\*/, /\*\*Redesign\*\*/, /\*\*Replace\*\*/, /\*\*Drop\*\*/, /justification/, /Replace is chosen over Redesign, and Redesign over Port/],
    'BR-3': [/deviation is every Drop, every Replace, every Redesign/, /Change/, /recommendation/, /decided by the owner/, /Claude never writes a decision/],
    'BR-4': [/`ported`/, /green on the original/, /reference gate/, /seen red on the port before its code existed/, /item gate/, /mutation check/, /port note is complete/, /PARITY/, /`accepted` only by the owner/],
    'BR-5': [/asserts the same on both code bases/, /`DEV-<n>`/, /never resolved by changing the original, weakening the assertion or skipping the test/],
    'BR-6': [/Nobody grades their own work/, /nothing from the session that ported it/, /never set ahead of its proof/],
    'BR-7': [/original is read-only/, /disposable copy at the recorded commit/, /outside the original and outside the target/],
    'BR-8': [/without an interview/, /recommended answer first/, /`Q-<n>`/, /`ZYGGY_JOB`/, /names the ids that wait/],
    'BR-9': [/agent cost/, /elapsed time/, /owner's own time/, /never estimated/, /`pending`/],
    'BR-10': [/first roadmap item is the parity harness/, /one parity test green on both/, /not established yet/],
    'BR-11': [/One branch per roadmap item/, /\*\*Port branch\*\*/, /commits only on request/],
    'BR-12': [/⚠️/, /every case the original enforces/, /refused case/],
    'BR-13': [/reference check is red/, /waits for the owner/, /do not bend the test/, /deviation nobody decided/, /reviewer cannot be started/, /after each item/],
  };
  for (const [id, terms] of Object.entries(RULES)) {
    test(`Porting AC-7: the rule states ${id}`, () => says(row(id), terms, id));
  }

  test('Porting AC-7: the rule says where each artefact is written and which template it is made from', () => {
    const text = rule();
    for (const [artefact, template] of [['_port/inventory.md', 'port-inventory-template.md'], ['_port/roadmap.md', 'port-roadmap-template.md'],
      ['_port/deviations.md', 'port-deviations-template.md'], ['_port/items/<id>/note.md', 'port-note-template.md']]) {
      const line = row(`\`${artefact}\``);
      assert.ok(line.includes(`\`.claude/templates/${template}\``), `${artefact} does not name its template`);
    }
    says(text, [/mutation-<id>\.md/, /\*\*Port folder\*\*/, /\*\*Reference source\*\*/], 'the artefacts section');
  });
});

describe('Porting slice 2: a process pack in a combination that cannot work is refused, and nothing is written', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const NEEDS_GUARDS = 'install: pack porting brings its own process and needs the guards: install it at level 2, or at level 3 with --manual-skills';

  for (const args of [['--level', '1'], ['--level', '3']]) {
    test(`Porting AC-3: --packs porting at ${args.join(' ')} exits non-zero with the BR-15 message and writes nothing`, () => {
      const dir = project();
      const run = install(kit, 'apply', dir, ...args, '--packs', 'porting');
      assert.notEqual(run.status, 0, run.output);
      assert.ok(run.stderr.includes(NEEDS_GUARDS), `not the BR-15 message:\n${run.output}`);
      assert.deepEqual(tree(dir), {}, 'the installer wrote into the project');
    });
  }

  test('Porting AC-3: --packs porting at level 3 with --manual-skills installs, with the pack, the process and the workflow files', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '3', '--manual-skills', '--packs', 'porting');
    assert.equal(run.status, 0, run.output);
    for (const rel of [...PACK_FILES, '.claude/rules/spec-driven.md']) assert.ok(existsSync(join(dir, rel)), `${rel} is not installed`);
    const rec = record(dir);
    assert.equal(rec.level, 3);
    assert.equal(rec.manualSkills, true);
    assert.deepEqual(rec.packs, ['porting']);
    assert.deepEqual(rec.process, PROCESS);
  });

  test('Porting AC-4: a second planted pack that also declares a process is refused with both named, and nothing is written', () => {
    const planted = kitCopy();
    mkdirSync(join(planted, 'packs/migrating/rules'), { recursive: true });
    writeFileSync(join(planted, 'packs/migrating/pack.json'), JSON.stringify({
      name: 'migrating', description: 'a second process pack', rules: ['migrating'], process: { name: 'migrating', rule: 'migrating', unit: 'step' },
    }));
    writeFileSync(join(planted, 'packs/migrating/rules/migrating.md'), '# Migrating\n');
    const dir = project();
    const run = install(planted, 'apply', dir, '--level', '2', '--packs', 'porting,migrating');
    assert.notEqual(run.status, 0, run.output);
    assert.ok(run.stderr.includes('install: packs porting and migrating each bring a process; choose one'), `not the BR-15 message:\n${run.output}`);
    assert.deepEqual(tree(dir), {}, 'the installer wrote into the project');
  });
});

describe('Porting slice 3: /setup sets up a port', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-9: the level 2 install with porting leaves the config template with the process key, null, for setup to fill', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting');
    assert.equal(run.status, 0, run.output);
    const config = JSON.parse(read(dir, '.claude/templates/spec-driven.json'));
    assert.ok('process' in config, 'the config template has no process key');
    assert.equal(config.process, null, 'the config template\'s process is not null');
  });
});

describe('Porting slice 3: the Pack values of porting (AC-6)', () => {
  const LABELS = ['Reference source', 'Port folder', 'Port branch', 'Stacks', 'Reference run folder'];
  const settings = () => readFileSync(join(KIT, '.claude/templates/project-settings.md'), 'utf8');

  /** AC-6: a label an item of the pack names that the template lacks, and a template line of the pack no item names. */
  function packValueFaults(templateLines, sources, pack) {
    const own = templateLines.filter((line) => line.pack === pack).map((line) => line.label);
    const named = new Set(sources.flatMap((source) => packValueLabels(source.text)));
    return [
      ...[...named].filter((label) => !templateLines.some((line) => line.label === label)).map((label) => `named, not in the template: ${label}`),
      ...own.filter((label) => !named.has(label)).map((label) => `in the template, named by no item: ${label}`),
    ];
  }

  test('Porting AC-6: the template holds the five Pack values lines of porting, each marked with the pack and with its value in backticks', () => {
    assert.deepEqual(templatePackValues(settings()).filter((line) => line.pack === 'porting').map((line) => line.label), LABELS);
    const text = settings().split(/\r?\n/);
    const line = (label) => text.find((l) => l.startsWith(`- **${label}**:`));
    for (const label of LABELS) assert.match(line(label), /^- \*\*[^*]+\*\*: `[^`]+`/, `the ${label} line has no value in backticks`);
    assert.match(line('Port folder'), /^- \*\*Port folder\*\*: `_port\/`/, 'the Port folder line does not offer _port/');
    assert.match(line('Reference source'), /^- \*\*Reference source\*\*: `[^`]+ @ [^`]+`/, 'the Reference source line has no folder @ commit');
  });

  test('Porting AC-6: each Pack values line of porting is named by at least one item of the pack', () => {
    assert.deepEqual(packValueFaults(templatePackValues(settings()), packSources(KIT, 'porting'), 'porting'), []);
  });

  test('Porting AC-6: a label an item names and the template lacks fails, and so does a line no item names', () => {
    const lines = templatePackValues(settings());
    const planted = [...packSources(KIT, 'porting'), { text: 'Read the Pack values **Original host** first.' }];
    assert.deepEqual(packValueFaults(lines, planted, 'porting'), ['named, not in the template: Original host']);
    const silent = [{ text: 'Read the Pack values **Reference source** and **Port folder**.' }];
    assert.deepEqual(packValueFaults(lines, silent, 'porting'),
      ['Port branch', 'Stacks', 'Reference run folder'].map((label) => `in the template, named by no item: ${label}`));
  });
});

describe('Porting slice 3: the setup skill (AC-9)', () => {
  const skill = () => readFileSync(join(KIT, '.claude/skills/setup/SKILL.md'), 'utf8');
  const section = (heading) => {
    const lines = skill().split(/\r?\n/);
    const start = lines.findIndex((line) => line === `## ${heading}`);
    assert.notEqual(start, -1, `no section "## ${heading}"`);
    const end = lines.findIndex((line, i) => i > start && /^## /.test(line));
    return lines.slice(start + 1, end === -1 ? undefined : end).join('\n');
  };
  const bullet = (text, label) => {
    const found = text.split(/\r?\n/).find((line) => line.trimStart().startsWith(`- **${label}`));
    assert.ok(found, `no bullet **${label}**`);
    return found;
  };
  const says = (text, terms, what) => { for (const term of terms) assert.match(text, term, `${what} does not say ${term}`); };
  const ASK = '5. Ask what the project cannot tell you';
  const VERIFY = '7. Establish the Verification Commands';
  const REPORT = '10. Report and hand back';

  test('Porting AC-9: setup offers the process before the level: the spec-driven workflow at level 3, or a port at level 2 with porting, recommended for an empty target with an original', () => {
    const lines = section('4. Agree with the user what the kit takes over').split(/\r?\n/);
    const process = lines.findIndex((l) => l.startsWith('- **Process**'));
    const level = lines.findIndex((l) => l.startsWith('- **Level'));
    assert.ok(process !== -1 && process < level, 'setup does not offer the process before the level');
    says(lines[process], [/spec-driven workflow \(level 3\)/, /a port \(level 2, `porting`, and the stack pack/, /recommend the port when the target is empty and the owner names an original/i], 'the Process bullet');
  });

  test('Porting AC-9: setup asks the five Pack values of porting, offering the original\'s commit it reads', () => {
    const port = section(ASK).split(/\r?\n/).find((l) => l.trimStart().startsWith('- `porting`'));
    assert.ok(port, 'setup has no Pack values line for porting');
    says(port, [/\*\*Reference source\*\*/, /\*\*Port folder\*\*/, /\*\*Port branch\*\*/, /\*\*Stacks\*\*/, /\*\*Reference run folder\*\*/], 'the porting Pack values line');
    says(port, [/`git -C <original> rev-parse HEAD`/, /read-only/], 'the porting Pack values line');
  });

  test('Porting AC-9: when the request holds every answer, setup asks nothing more for the port', () => {
    says(bullet(section(ASK), 'Pack values'), [/every answer is in the request[^\n]*asks? nothing more/i], 'the Pack values bullet');
  });

  test('Porting AC-9: for a port setup writes process, readOnlyDirs and the port folder in allowOnProtected, the CLAUDE.md line that the process leads, and creates the port folder', () => {
    says(bullet(section(VERIFY), 'For a port'), [/`process`[^\n]*pack's declaration/, /`readOnlyDirs`[^\n]*original's folder/, /port folder[^\n]*`allowOnProtected`/], 'the config for a port');
    says(section('8. Write the project settings'), [/the porting process leads/, /create the port folder/i], 'the project settings for a port');
  });

  test('Porting AC-9: for an empty target setup skips the green run and says so, and records P-000 as what establishes the commands and the reference gate', () => {
    says(bullet(section(VERIFY), 'Empty target'), [/not established yet: item P-000 establishes them/, /reference gate/, /skip(s|ped)? the green run/i, /say so/i], 'the empty target');
  });

  // Slice 15 (AC-42): the port's first phase is the reference run, so the next step is run-reference.
  test('Porting AC-9: for a port setup names the skill of the port\'s first phase, run-reference, as the next step, after the owner\'s first commit', () => {
    says(bullet(section(REPORT), 'For a port'), [/`run-reference`/, /after the owner's first commit/], 'the next step of a port');
  });

  test('Porting AC-9: in a job setup asks nothing, takes the recommended value for each value left out and lists each in the final answer', () => {
    says(bullet(section(ASK), 'In a job'), [/`ZYGGY_JOB`/, /asks nothing/, /recommended value/, /level 2/, /`_port\/`/, /branch pattern/, /run folder next to the target/, /final answer lists each value/], 'the job bullet');
  });

  test('Porting AC-9: in a job setup writes nothing when the request does not name the original\'s folder', () => {
    says(bullet(section(ASK), 'In a job'), [/does not name the original's folder[^\n]*writes nothing[^\n]*final answer says so/], 'the job bullet');
  });
});

// Porting slice 4 ⚠️: the guards under the porting process. Integration: the installed guard fed tool calls the way
// Claude Code does (on stdin, with the session's cwd), and the installed runner, both from a level 2 or 3 install.
const GUARD = '.claude/hooks/guard.mjs';
const RUNNER = '.claude/hooks/verify.mjs';
const READ_ONLY = /is under the read-only folder .+: the original of a port is never changed\. Write in the target project\./;
const gitIn = (dir, args) => execFileSync('git', ['-c', 'user.name=kit', '-c', 'user.email=kit@example.org', ...args], { cwd: dir, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });
const slash = (path) => path.split('\\').join('/');
const LINK = process.platform === 'win32' ? 'junction' : 'dir';

/** The original of a port: a folder outside the project with source files, and a sibling whose name starts the same. */
function original() {
  const base = tempDir('ports');
  const dir = join(base, 'ticketdesk');
  mkdirSync(join(dir, 'src', 'deep', 'a'), { recursive: true });
  writeFileSync(join(dir, 'src', 'App.cs'), 'class App {}\n');
  writeFileSync(join(dir, 'src', 'deep', 'a', 'b.cs'), 'class B {}\n');
  mkdirSync(join(base, 'ticketdesk-old'));
  return dir;
}

/** A project of the given level with its config and a git repository on the given branch; with porting when a process is given. */
function guardedProject(kit, { level = 2, branch = 'feature/x', process: proc = PROCESS, readOnlyDirs = [], commands = [], integration } = {}) {
  const dir = project();
  const run = install(kit, 'apply', dir, '--level', String(level), ...(level === 2 && proc ? ['--packs', 'porting'] : []));
  assert.equal(run.status, 0, run.output);
  const config = {
    specsDir: '_specs', protectedBranches: ['main'], allowOnProtected: ['_specs/', '.claude/', 'CLAUDE.md', ...(proc ? ['_port/'] : [])],
    process: proc, readOnlyDirs, verify: { shell: null, failPattern: null, commands, ...(integration ? { integration } : {}) },
  };
  writeFileSync(join(dir, '.claude/spec-driven.json'), JSON.stringify(config, null, 2));
  gitIn(dir, ['init', '-q', '-b', branch]);
  gitIn(dir, ['commit', '-q', '--allow-empty', '-m', 'init']);
  return dir;
}

/** Runs the installed guard with a tool call, attended (no ZYGGY_JOB) or as a job; cwd is the session's folder. */
function guardRun(dir, input, { job = false, cwd = dir } = {}) {
  const env = { ...process.env };
  delete env.ZYGGY_JOB;
  if (job) env.ZYGGY_JOB = '01TESTJOB';
  const run = spawnSync(process.execPath, [join(dir, GUARD)], { input: JSON.stringify({ cwd, ...input }), encoding: 'utf8', env, cwd: dir });
  const decision = run.stdout.trim() ? JSON.parse(run.stdout).hookSpecificOutput : null;
  return { status: run.status, stderr: run.stderr, stdout: run.stdout, reason: decision?.permissionDecisionReason ?? null, decision: decision?.permissionDecision ?? null };
}

const call = (tool, path, agent) => ({
  tool_name: tool,
  tool_input: tool === 'NotebookEdit' ? { notebook_path: path, new_source: 'x' } : tool === 'Edit' ? { file_path: path, old_string: 'a', new_string: 'b' } : { file_path: path, content: 'x' },
  ...(agent ? { agent_type: agent } : {}),
});
const shell = (command) => ({ tool_name: 'Bash', tool_input: { command } });
/** The refusal without the hook's own name, which every message of the kit's guard starts with. */
const reasonOf = (text) => text.replace(/spec-driven guard:\s*/g, '');

describe('Porting slice 4: the guards speak the porting process (AC-10)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-10: with the process in the config, on a protected branch, the refusal of a source edit and of git commit cites the porting rule, says roadmap item and never the spec', () => {
    const dir = guardedProject(kit, { branch: 'main' });
    for (const [what, input] of [['an edit', call('Edit', 'src/App.cs')], ['git commit', shell('git commit -m x')]]) {
      for (const job of [false, true]) {
        const run = guardRun(dir, input, { job });
        assert.equal(run.status, 2, `${what} on main is not refused (job: ${job})`);
        assert.match(run.stderr, /\.claude\/rules\/porting\.md/, `${what}: the refusal does not cite the porting rule: ${run.stderr}`);
        assert.match(run.stderr, /roadmap item/, `${what}: the refusal does not say roadmap item`);
        assert.doesNotMatch(reasonOf(run.stderr), /spec/i, `${what}: the refusal speaks of the spec`);
        assert.doesNotMatch(run.stderr, /spec-driven\.md/, `${what}: the refusal cites spec-driven.md`);
      }
    }
  });

  test('Porting AC-10: with the process in the config, the confirmation of git commit and git push cites the porting rule and never the spec', () => {
    const dir = guardedProject(kit);
    for (const command of ['git commit -m x', 'git push']) {
      const run = guardRun(dir, shell(command));
      assert.equal(run.decision, 'ask', `${command} is not put to the user: ${run.stdout}${run.stderr}`);
      assert.match(run.reason, /\.claude\/rules\/porting\.md/, `${command}: the confirmation does not cite the porting rule: ${run.reason}`);
      assert.doesNotMatch(reasonOf(run.reason), /spec/i, `${command}: the confirmation speaks of the spec`);
    }
  });

  test('Porting AC-10: at level 2 without a process, the refusals and the confirmation cite no rule file', () => {
    const dir = guardedProject(kit, { process: null, branch: 'main' });
    for (const input of [call('Edit', 'src/App.cs'), shell('git commit -m x')]) {
      const run = guardRun(dir, input);
      assert.equal(run.status, 2, 'not refused on main');
      assert.doesNotMatch(run.stderr, /\.claude\/rules\//, `the refusal cites a rule file: ${run.stderr}`);
    }
    gitIn(dir, ['switch', '-q', '-c', 'feature/x']);
    const ask = guardRun(dir, shell('git commit -m x'));
    assert.equal(ask.decision, 'ask');
    assert.doesNotMatch(ask.reason, /\.claude\/rules\//, `the confirmation cites a rule file: ${ask.reason}`);
  });

  test('Porting AC-10: at level 3 without a process, the texts are today\'s', () => {
    const dir = guardedProject(kit, { level: 3, process: null, branch: 'main' });
    const edit = guardRun(dir, call('Edit', 'src/App.cs'));
    assert.equal(edit.status, 2);
    assert.match(edit.stderr, /"main" is a protected branch and src\/App\.cs is not one of Claude's own files\. Switch to the branch named in the spec's Status, or create one as \.claude\/rules\/spec-driven\.md § One branch per spec says \(git fetch, then git switch -c <branch> origin\/<base>\), then continue there\./);
    const spec = guardRun(dir, call('Write', '_specs/Feature/spec.md'));
    assert.match(spec.stderr, /"main" is a protected branch, and every spec is written on a branch of its own\. Switch to the branch named in the spec's Status/);
    const commit = guardRun(dir, shell('git commit -m x'));
    assert.match(commit.stderr, /"main" is a protected branch: no git commit there\. Create or switch to the spec's branch as \.claude\/rules\/spec-driven\.md § One branch per spec says, then commit there\./);
    gitIn(dir, ['switch', '-q', '-c', 'feature/x']);
    assert.match(guardRun(dir, shell('git commit -m x')).reason, /git commit is the user's acceptance of the work; the user confirms it \(\.claude\/rules\/spec-driven\.md § Commit and push\)\./);
    assert.match(guardRun(dir, shell('git push')).reason, /git push publishes the branch; the user confirms it \(\.claude\/rules\/spec-driven\.md § Commit and push\)\./);
  });

  test('Porting AC-10: the runner\'s slice gate says item in its label and its zero-tests message with the process, and today\'s words without one', () => {
    const it = 'node -e "console.log(\'No tests found\')"';
    const gate = { commands: [it], integration: { command: it } };
    const runGate = (dir) => spawnSync(process.execPath, [join(dir, RUNNER), '--slice', 'PortTests'], { encoding: 'utf8' });
    const port = runGate(guardedProject(kit, gate));
    assert.equal(port.status, 1, port.stdout + port.stderr);
    assert.match(port.stdout, /zero tests: the roadmap item is not done/, `the zero-tests message does not name the item: ${port.stdout}`);
    assert.match(port.stdout, /Verification red: roadmap item gate \(integration tests: PortTests\)/, `the label does not name the item: ${port.stdout}`);
    assert.doesNotMatch(port.stdout, /slice gate|the slice/i, 'the gate still speaks of a slice');
    const today = runGate(guardedProject(kit, { ...gate, level: 3, process: null }));
    assert.equal(today.status, 1);
    assert.match(today.stdout, /zero tests: the slice is not done until --slice names its integration test class/);
    assert.match(today.stdout, /Verification red: slice gate \(integration tests: PortTests\)/);
  });
});

describe('Porting slice 4: the original is read-only for the edit tools (AC-11)', () => {
  let kit;
  let orig;
  let feature;
  let main;
  before(() => {
    kit = kitCopy();
    orig = original();
    feature = guardedProject(kit, { readOnlyDirs: [orig] });
    main = guardedProject(kit, { readOnlyDirs: [orig], branch: 'main' });
    symlinkSync(orig, join(feature, 'orig-link'), LINK);
  });
  after(cleanup);

  const refused = (run, what) => {
    assert.equal(run.status, 2, `${what} is not refused: ${run.stdout}${run.stderr}`);
    assert.match(run.stderr, READ_ONLY, `${what}: not the read-only message: ${run.stderr}`);
  };

  test('Porting AC-11: Edit, Write and NotebookEdit under the folder are refused on a feature and a protected branch, attended and in a job, from the main session, spec-critic and an unlisted agent', () => {
    for (const [branch, dir] of [['feature/x', feature], ['main', main]]) {
      for (const tool of ['Edit', 'Write', 'NotebookEdit']) {
        for (const agent of [undefined, 'spec-critic', 'general-purpose']) {
          for (const job of [false, true]) refused(guardRun(dir, call(tool, join(orig, 'src', 'App.cs'), agent), { job }), `${tool} on ${branch} from ${agent ?? 'the main session'} (job: ${job})`);
        }
      }
    }
  });

  test('Porting AC-11: every form of a path into the folder is refused', () => {
    const forms = {
      'an absolute path': join(orig, 'src', 'App.cs'),
      'a relative path with ..': slash(relative(feature, join(orig, 'src', 'App.cs'))),
      'a backslash path': join(orig, 'src', 'App.cs').split('/').join('\\'),
      'a nested file': join(orig, 'src', 'deep', 'a', 'b.cs'),
      'a new file in a subfolder that does not exist yet': join(orig, 'new', 'folder', 'x.cs'),
      'a file reached through a directory link inside the project': 'orig-link/src/App.cs',
    };
    for (const [what, path] of Object.entries(forms)) refused(guardRun(feature, call('Write', path)), what);
    refused(guardRun(feature, call('Write', join(orig, 'artifacts', 'PortingPack-critic-report.md'), 'spec-critic')), 'a report-channel file name under it');
    refused(guardRun(feature, call('Write', join(orig, 'artifacts', 'x-report.md'), 'spec-critic'), { job: true }), 'a report-channel file name under it in a job');
  });

  test('Porting AC-11: an edit in a sibling folder whose name starts the same passes', () => {
    const run = guardRun(feature, call('Write', join(dirname(orig), 'ticketdesk-old', 'x.cs')));
    assert.equal(run.status, 0, run.stderr);
  });

  test('Porting AC-11: letter case is ignored on Windows and counts elsewhere', () => {
    const run = guardRun(feature, call('Write', join(dirname(orig), 'TICKETDESK', 'src', 'App.cs')));
    if (process.platform === 'win32') refused(run, 'the path in another letter case on Windows');
    else assert.equal(run.status, 0, `another folder is refused: ${run.stderr}`);
  });
});

describe('Porting slice 4: git that reaches the original only reads (AC-12)', () => {
  let kit;
  let orig;
  let dir;
  before(() => {
    kit = kitCopy();
    orig = original();
    dir = guardedProject(kit, { readOnlyDirs: [orig] });
    symlinkSync(orig, join(dir, 'orig-link'), LINK);
  });
  after(cleanup);

  test('Porting AC-12: every git command that reaches the folder and changes something is refused, attended and in a job', () => {
    const o = slash(orig);
    const rel = slash(relative(dir, orig));
    const commands = [
      `git -C ${o} commit -m x`, `git --git-dir ${o}/.git reset --hard`, `git --work-tree ${o} checkout -- x`, `git -C ${o} clean -fd`,
      `git --git-dir=${o}/.git reset --hard`, `git --work-tree=${o} checkout -- x`, `git -C ${rel} commit -m x`, 'git -C orig-link clean -fd',
      `git -c user.name=x -C ${o} commit -m x`, `cd ${o} && git commit -m x`, `git -C ${o} branch -D x`,
    ];
    for (const command of commands) {
      for (const job of [false, true]) {
        const run = guardRun(dir, shell(command), { job });
        assert.equal(run.status, 2, `not refused (job: ${job}): ${command}: ${run.stdout}`);
        assert.match(run.stderr, READ_ONLY, `${command}: not the read-only message: ${run.stderr}`);
      }
    }
    const inside = guardRun(dir, shell('git commit -m x'), { cwd: join(orig, 'src') });
    assert.equal(inside.status, 2, 'git commit with the session\'s folder under the original is not refused');
    assert.match(inside.stderr, READ_ONLY);
  });

  test('Porting AC-12: the reading subcommands pass, and a git commit that does not reach the folder is judged as before', () => {
    const o = slash(orig);
    for (const command of [`git -C ${o} log`, `git -C ${o} show`, `git -C ${o} status`, `git -C ${o} diff`, `git -C ${o} rev-parse HEAD`, `cd ${o} && git log`]) {
      const run = guardRun(dir, shell(command));
      assert.equal(run.status, 0, `${command}: ${run.stderr}`);
      assert.equal(run.stdout.trim(), '', `${command} is put to the user`);
    }
    assert.equal(guardRun(dir, shell('git commit -m x')).decision, 'ask', 'a commit in the project is not judged as before');
  });
});

describe('Porting slice 4: the read-only folder in the config template, the setup check and the README (AC-11)', () => {
  test('Porting AC-11: the config template holds readOnlyDirs, empty, for setup to fill', () => {
    assert.deepEqual(JSON.parse(readFileSync(join(KIT, '.claude/templates/spec-driven.json'), 'utf8')).readOnlyDirs, []);
  });

  test('Porting AC-11: setup\'s check pipes an edit of a file in the original into the guard and expects the refusal', () => {
    const skill = readFileSync(join(KIT, '.claude/skills/setup/SKILL.md'), 'utf8');
    const check = skill.slice(skill.indexOf('## 9. Check the setup'), skill.indexOf('## 10.'));
    assert.match(check, /For a port, an edit of a file in the original[^\n]*read-only refusal[^\n]*exits with code 2/i, 'step 9 does not check the read-only refusal');
    assert.match(check, /"tool_name":"Edit","tool_input":\{"file_path":"<original>\/x"\}\}' \| node <project>\/\.claude\/hooks\/guard\.mjs/, 'step 9 does not pipe the edit into the guard');
  });

  test('Porting AC-11: the README says what the read-only folder enforces and what no hook can see', () => {
    const readme = readFileSync(join(KIT, 'README.md'), 'utf8');
    const enforced = readme.slice(readme.indexOf('## What is enforced'), readme.indexOf('## Unattended jobs'));
    assert.match(enforced, /`readOnlyDirs`[^\n]*no Edit, Write or NotebookEdit[^\n]*reading subcommand/i, 'the README does not name the read-only folder');
    assert.match(enforced, /cannot be seen by a hook[^\n]*`node scripts\/port\.mjs check` detects its result/i, 'the README does not name the limit');
  });
});

describe('Porting slice 4: the port folder on a protected branch (AC-13)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-13: on main the port folder may be edited; a source file, a spec file and git commit may not', () => {
    const dir = guardedProject(kit, { branch: 'main' });
    for (const path of ['_port/roadmap.md', '_port/items/P-001/note.md']) assert.equal(guardRun(dir, call('Write', path)).status, 0, `${path} is refused on main`);
    for (const input of [call('Edit', 'src/App.cs'), call('Write', '_specs/Feature/spec.md'), shell('git commit -m x')]) {
      assert.equal(guardRun(dir, input).status, 2, `${JSON.stringify(input.tool_input)} is not refused on main`);
    }
  });
});

// Porting slice 5: the inventory. Integration: the installed `scripts/port.mjs check`, run as a child process in a
// level 2 target with porting, the fixture tests/fixtures/port-target/ laid over it, and a temporary git repository
// outside it as the original. Unit: the analyse-source skill's text.
const PORT = 'scripts/port.mjs';
const INVENTORY = '_port/inventory.md';
const REFERENCE_RUN = '_port/reference-run.md';
const FIXTURE = join(KIT, 'tests/fixtures/port-target');
/** A text of the given number of lines. */
const numbered = (word, count) => Array.from({ length: count }, (_, i) => `${word} ${i + 1}\n`).join('');
/**
 * The original's files the fixture's inventory names, and a .gitignore for build output. Kit 3.5.0 (AC-56): the
 * fixtures' source references name lines (`:40-88`, `:210`), and a line a reference names must exist in its file.
 */
const ORIGINAL_FILES = {
  '.gitignore': 'bin/\n',
  'Web/Controllers/TicketController.src': numbered('controller', 120),
  'Web/Startup.src': 'startup\n',
  'Jobs/Mailer.src': 'mailer\n',
  'Domain/Ticket.src': numbered('ticket', 250),
  'Domain/Model/Comment.src': 'comment\n',
  // Kit 3.5.1: a project no row of the inventory refers to, for a Drop of a whole project.
  'Setup/Install.src': 'installer\n',
  // Kit 3.6.0: a project named by its project file, and a project folder inside another one.
  'Domain/Domain.proj': 'project\n',
  'Setup/Tools/Run.src': 'tool\n',
  // Kit 3.7.0: the first port's shape, a solution file at the root of the sources and sibling project folders.
  'Source TicketDesk/TicketDesk-2.5.sln': 'solution\n',
  'Source TicketDesk/TicketDesk.Web/TicketDesk.Web.proj': 'project\n',
  'Source TicketDesk/TicketDesk.Web/Home.src': 'home\n',
  'Source TicketDesk/TicketDesk.Search/TicketDesk.Search.proj': 'project\n',
};

/** A git repository with the original's files and one commit, in the given folder; returns the commit. */
function originalRepo(dir) {
  for (const [rel, text] of Object.entries(ORIGINAL_FILES)) {
    mkdirSync(dirname(join(dir, rel)), { recursive: true });
    writeFileSync(join(dir, rel), text);
  }
  gitIn(dir, ['init', '-q', '-b', 'main']);
  gitIn(dir, ['add', '-A']);
  gitIn(dir, ['commit', '-q', '-m', 'original']);
  return gitIn(dir, ['rev-parse', 'HEAD']).trim();
}

/** Replaces the fixture's markers in every file it brought. */
function fillMarkers(dir, values) {
  for (const rel of ['CLAUDE.md', '.claude/spec-driven.json', '_port/inventory.md', '_port/roadmap.md', REFERENCE_RUN]) {
    let text = read(dir, rel);
    for (const [marker, value] of Object.entries(values)) text = text.split(marker).join(value);
    writeFileSync(join(dir, rel), text);
  }
}

/**
 * A level 2 target with porting and the fixture, and its original (outside it unless inside is set): { dir, orig, commit }.
 * The fixture's next/ and cost/ folders hold the roadmaps of slices 7 and 10 and are not copied; with roadmaps (a case
 * of next/) or cost (a case of cost/), the files of that case replace the fixture's. Slice 12: review/ holds the note of
 * a reviewed item; with review (a case of review/), its files replace the fixture's in the port folder. Slice 13: close/
 * holds a closed roadmap and its deviation list; with close (a case of close/), they replace the fixture's. Kit 3.26.0:
 * packs is the installer's --packs list, `porting` unless given.
 */
function portTarget(kit, { inside = false, roadmaps, cost, review, close, packs = 'porting' } = {}) {
  const dir = project();
  const run = install(kit, 'apply', dir, '--level', '2', '--packs', packs);
  assert.equal(run.status, 0, run.output);
  cpSync(FIXTURE, dir, { recursive: true, filter: (src) => !['next', 'cost', 'review', 'close'].includes(relative(FIXTURE, src).split(/[\\/]/)[0]) });
  if (review) cpSync(join(FIXTURE, 'review', review), join(dir, '_port'), { recursive: true });
  if (roadmaps) cpSync(join(FIXTURE, 'next', roadmaps), join(dir, '_port'), { recursive: true });
  if (cost) cpSync(join(FIXTURE, 'cost', cost), join(dir, '_port'), { recursive: true });
  if (close) cpSync(join(FIXTURE, 'close', close), join(dir, '_port'), { recursive: true });
  const orig = inside ? join(dir, 'ticketdesk') : join(tempDir('ports'), 'ticketdesk');
  mkdirSync(orig, { recursive: true });
  const commit = originalRepo(orig);
  // Slice 14: what the owner supplied to the reference run stands outside the project and outside the original.
  const supply = join(tempDir('supplies'), 'grid.lic');
  writeFileSync(supply, 'licence\n');
  fillMarkers(dir, { __ORIGINAL__: slash(orig), __COMMIT__: commit, __RUN__: slash(join(tempDir('runs'), 'run')), __SUPPLY__: slash(supply) });
  return { dir, orig, commit, supply };
}

/** Runs the installed port.mjs in the project. */
function portRun(dir, ...args) {
  const run = spawnSync(process.execPath, [join(dir, PORT), ...args], { cwd: dir, encoding: 'utf8' });
  return { status: run.status, output: `${run.stdout ?? ''}${run.stderr ?? ''}` };
}

/** Asserts that check is red with a line for the given file that holds the fault. */
function assertRed(dir, file, fault) {
  const run = portRun(dir, 'check');
  assert.equal(run.status, 1, `check is not red:\n${run.output}`);
  const line = new RegExp(`^port check: ${file.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}: ${fault.source}$`, 'm');
  assert.match(run.output, line, `no fault line for ${file}`);
}

/** Changes one file of the project. */
const edit = (dir, rel, change) => writeFileSync(join(dir, rel), change(read(dir, rel)));

describe('Porting slice 5: the reference is checked (AC-14)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-14: the level 2 install with porting puts port.mjs in the project\'s scripts/ and the analyse-source skill in place, recorded', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    for (const rel of [PORT, '.claude/skills/analyse-source/SKILL.md']) {
      assert.ok(existsSync(join(dir, rel)), `${rel} is not installed`);
      assert.equal(record(dir).files[rel], sha(read(dir, rel)), `${rel} is not recorded with its hash`);
    }
  });

  test('Porting AC-14: with the Pack values and a clean original at the recorded commit, check is green', () => {
    const { dir } = portTarget(kit);
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
  });

  test('Porting AC-14: no Pack value Reference source is red', () => {
    const { dir } = portTarget(kit);
    edit(dir, 'CLAUDE.md', (t) => t.replace(/^- \*\*Reference source\*\*.*$/m, ''));
    assertRed(dir, 'CLAUDE.md', /no Pack value Reference source/);
  });

  test('Porting AC-14: a Reference source without the full commit is red', () => {
    const { dir, commit } = portTarget(kit);
    edit(dir, 'CLAUDE.md', (t) => t.replace(` @ ${commit}`, ` @ ${commit.slice(0, 7)}`));
    assertRed(dir, 'CLAUDE.md', /Reference source is not `<folder> @ <full commit>`/);
  });

  test('Porting AC-14: the original\'s folder missing is red', () => {
    const { dir, orig } = portTarget(kit);
    edit(dir, 'CLAUDE.md', (t) => t.replace(`${slash(orig)} @`, `${slash(orig)}-gone @`));
    assertRed(dir, 'CLAUDE.md', /Reference source .+-gone does not exist/);
  });

  test('Porting AC-14: the original inside the project is red', () => {
    const { dir } = portTarget(kit, { inside: true });
    assertRed(dir, 'CLAUDE.md', /Reference source .+ lies inside the project/);
  });

  test('Porting AC-14: an original that is not a git repository is red', () => {
    const { dir, orig } = portTarget(kit);
    const plain = join(tempDir('plain'), 'ticketdesk');
    cpSync(orig, plain, { recursive: true, filter: (src) => !/[\\/]\.git$/.test(src) });
    edit(dir, 'CLAUDE.md', (t) => t.split(slash(orig)).join(slash(plain)));
    edit(dir, '.claude/spec-driven.json', (t) => t.split(slash(orig)).join(slash(plain)));
    assertRed(dir, 'CLAUDE.md', /Reference source .+ is not a git repository/);
  });

  test('Porting AC-14: an original at another commit is red', () => {
    const { dir, orig, commit } = portTarget(kit);
    gitIn(orig, ['commit', '-q', '--allow-empty', '-m', 'later']);
    const head = gitIn(orig, ['rev-parse', 'HEAD']).trim();
    assertRed(dir, 'CLAUDE.md', new RegExp(`Reference source .+ is at ${head}, not at the recorded commit ${commit}`));
  });

  const DIRTY = [
    ['a modified tracked file', (orig) => writeFileSync(join(orig, 'Domain/Ticket.src'), 'changed\n'), /Reference source .+ has a modified file `Domain\/Ticket\.src`/],
    ['a deleted file', (orig) => rmSync(join(orig, 'Jobs/Mailer.src')), /Reference source .+ has a deleted file `Jobs\/Mailer\.src`/],
    ['an untracked file', (orig) => writeFileSync(join(orig, 'Web/New.src'), 'new\n'), /Reference source .+ has an untracked file `Web\/New\.src`/],
  ];
  for (const [what, change, fault] of DIRTY) {
    test(`Porting AC-14: ${what} in the original is red`, () => {
      const { dir, orig } = portTarget(kit);
      change(orig);
      assertRed(dir, 'CLAUDE.md', fault);
    });
  }

  test('Porting AC-14: a file git ignores in the original does not make check red', () => {
    const { dir, orig } = portTarget(kit);
    mkdirSync(join(orig, 'bin'));
    writeFileSync(join(orig, 'bin/App.out'), 'build output\n');
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
  });

  test('Porting AC-14: the original not listed in readOnlyDirs is red', () => {
    const { dir } = portTarget(kit);
    edit(dir, '.claude/spec-driven.json', (t) => JSON.stringify({ ...JSON.parse(t), readOnlyDirs: [] }));
    assertRed(dir, '.claude/spec-driven.json', /Reference source .+ is not listed in readOnlyDirs/);
  });

  test('Porting AC-14: the original listed in readOnlyDirs with backslashes, a trailing slash or a relative path is green', () => {
    const { dir, orig } = portTarget(kit);
    for (const listed of [`${slash(orig).split('/').join('\\')}\\`, `${slash(orig)}/`, slash(relative(dir, orig))]) {
      edit(dir, '.claude/spec-driven.json', (t) => JSON.stringify({ ...JSON.parse(t), readOnlyDirs: [listed] }));
      const run = portRun(dir, 'check');
      assert.equal(run.status, 0, `${listed}:\n${run.output}`);
    }
  });
});

describe('Porting slice 5: the inventory\'s format is checked (AC-15)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-15: an inventory that does not exist yet is no fault', () => {
    const { dir } = portTarget(kit);
    rmSync(join(dir, INVENTORY));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
  });

  const FAULTS = [
    ['a missing section', (t) => t.replace(/## Data model[\s\S]*?(?=## Features)/, ''), /section ## Data model is missing/],
    ['a section out of order', (t) => {
      const cross = /## Cross-cutting[\s\S]*?(?=## Questions)/.exec(t)[0];
      return t.replace(cross, '').replace('## Features', `${cross}## Features`);
    }, /section ## Features stands out of order/],
    ['a row without an id', (t) => t.replace('| F-2 | Close a ticket', '|  | Close a ticket'), /Features: row 2 has no id/],
    ['a row with the id of another section', (t) => t.replace('| F-2 | Close a ticket', '| EP-9 | Close a ticket'), /Features: row 2 has no id/],
    ['an id used twice', (t) => t.replace('| F-2 | Close a ticket', '| F-1 | Close a ticket'), /id F-1 is used twice/],
    ['a source file that does not exist in the original', (t) => t.replace('`Domain/Ticket.src:210`', '`Domain/Missing.src:210`'), /F-2: source path `Domain\/Missing\.src` does not exist in the original/],
    ['a source folder that does not exist in the original', (t) => t.replace('`Domain/Model/`', '`Domain/Gone/`'), /D-1: source path `Domain\/Gone\/` does not exist in the original/],
    ['a row without a source path', (t) => t.replace('| `Web/Startup.src` |', '| Web/Startup.src |'), /X-1: no source path/],
    ['a placeholder of the template', (t) => t.replace('| Submit a ticket |', '| <name> |'), /placeholder <name> still stands/],
    ['a question without a recommended answer', (t) => t.replace('| Yes: port it as EP-2 |', '| |'), /Q-1 has no recommended answer/],
  ];
  for (const [what, change, fault] of FAULTS) {
    test(`Porting AC-15: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      edit(dir, INVENTORY, change);
      assertRed(dir, INVENTORY, fault);
    });
  }

  test('Porting AC-15: angle brackets that are no placeholder of the template, and an escaped pipe in a cell, are no fault', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace('a ticket with its state and its comments', 'a ticket with a List<Comment> of comments'));
    assert.match(read(dir, INVENTORY), /\\\|/, 'the fixture has no escaped pipe');
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
  });
});

describe('Porting slice 5: the analyse-source skill (AC-16)', () => {
  const skill = () => readFileSync(join(KIT, 'packs/porting/skills/analyse-source/SKILL.md'), 'utf8');
  const says = (terms, what) => { for (const term of terms) assert.match(skill(), term, `the skill does not say ${what}: ${term}`); };

  test('Porting AC-16: the pack declares the skill and the script', () => {
    const porting = readPack(KIT, 'porting');
    assert.ok(porting.skills.includes('analyse-source'), `skills: ${porting.skills}`);
    // PortLessons slice 10 (3.27.0): the reference run's cache beside the check (AC-50).
    assert.deepEqual(porting.scripts, ['port.mjs', 'reference-cache.mjs']);
  });

  test('Porting AC-16: analyse-source has its name and a description that says when to use it', () => {
    assert.match(skill(), /^---\r?\nname: analyse-source\r?\ndescription: "[^"\n]*\bUse when\b[^"\n]*"\r?\n/);
  });

  test('Porting AC-16: analyse-source checks the reference first and stops on a red reference', () => {
    says([/first[^\n]*`node scripts\/port\.mjs check`/i, /reference is red[^\n]*stop/i], 'the reference first');
  });

  test('Porting AC-16: analyse-source reads only the original, through the Pack value Reference source, and never changes it', () => {
    says([/Pack value \*\*Reference source\*\*/, /reads? only the original/i, /never changes?, builds? or runs? the original/i], 'read only the original');
  });

  test('Porting AC-16: analyse-source writes only the inventory, made from its template', () => {
    says([/writes? only `_port\/inventory\.md`/i, /`\.claude\/templates\/port-inventory-template\.md`/], 'write only the inventory');
  });

  test('Porting AC-16: what reading cannot establish is a question with its recommended answer, not a guess', () => {
    says([/a question, not a guess/i, /recommended answer first/i], 'a question instead of a guess');
  });

  test('Porting AC-16: in a job analyse-source puts no question in the conversation and names the waiting ids in its final answer', () => {
    says([/`ZYGGY_JOB`[^\n]*no question in the conversation/i, /final answer names the ids/i], 'BR-8 in a job');
  });

  test('Porting AC-16: analyse-source stops when the target has no commit to branch from', () => {
    says([/no commit to branch from[^\n]*stop/i], 'the stop without a commit');
  });

  test('Porting AC-16: analyse-source ends on port.mjs check green and the cost row of the analysis', () => {
    says([/ends? on `node scripts\/port\.mjs check` green/i, /cost row of the analysis/i, /agent cost `pending`/i, /elapsed/i, /owner time `pending`/i], 'the end');
  });
});

// Porting slice 6: the roadmap, checked. Integration: the installed `scripts/port.mjs check` on the fixture's roadmap
// and deviation list, and on one planted fault each. Unit: the plan-roadmap skill's text.
const ROADMAP = '_port/roadmap.md';
const DEVIATIONS = '_port/deviations.md';
// Kit 3.5.0 (AC-60): the Items table has a Size column after Class.
const ITEM_COLUMNS = ['#', 'Item', 'Covers', 'Depends on', 'Class', 'Size', 'Why', 'Deviations', 'Risk', 'State', 'Agent cost', 'Elapsed', 'Owner time'];
const DEVIATION_COLUMNS = ['Id', 'Item', 'Kind', 'What the original does', 'What the port does instead', 'Why', 'Recommendation', 'Decision', 'Date'];

/** A change that sets one cell of the table row whose first cell is the id; the row's other cells, escaped pipes included, stay as written. */
const setCell = (columns) => (id, column, value) => (text) => text.split('\n').map((line) => {
  if (!line.startsWith(`| ${id} |`)) return line;
  const parts = line.split(/(?<!\\)\|/);
  parts[columns.indexOf(column) + 1] = value === '' ? ' ' : ` ${value} `;
  return parts.join('|');
}).join('\n');
const item = setCell(ITEM_COLUMNS);
const deviation = setCell(DEVIATION_COLUMNS);

describe('Porting slice 6: the roadmap and the deviation list are checked (AC-17)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-17: the complete roadmap and deviation fixtures are green', () => {
    const { dir } = portTarget(kit);
    assert.ok(existsSync(join(dir, ROADMAP)) && existsSync(join(dir, DEVIATIONS)), 'the fixture has no roadmap or deviation list');
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
  });

  test('Porting AC-17: a roadmap and a deviation list that do not exist yet are no fault', () => {
    const { dir } = portTarget(kit);
    rmSync(join(dir, ROADMAP));
    rmSync(join(dir, DEVIATIONS));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
  });

  test('Porting AC-17: an inventory id covered by two items is no fault', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, item('P-002', 'Covers', 'F-1, EP-1, F-2'));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
  });

  const ROADMAP_FAULTS = [
    ['an inventory id no item covers', item('P-004', 'Covers', 'F-1'), /inventory id X-1 is covered by no item/],
    ['a first row that is not the harness', item('P-000', 'Covers', 'F-1'), /the first item P-000 does not cover harness/],
    ['a dependency on a later item', item('P-001', 'Depends on', 'P-002'), /P-001: depends on P-002, which stands later/],
    ['a dependency on an unknown item', item('P-002', 'Depends on', 'P-009'), /P-002: depends on P-009, which is no item/],
    ['a fifth class', item('P-002', 'Class', 'Rewrite'), /P-002: class Rewrite is not Port, Redesign, Replace or Drop/],
    ['no justification', item('P-002', 'Why', ''), /P-002: no justification/],
    ['a class other than Port without a deviation', item('P-003', 'Deviations', ''), /P-003: class Redesign without a deviation/],
    ['a deviation that is not in the deviation list', item('P-003', 'Deviations', 'DEV-9'), /P-003: deviation DEV-9 is not in the deviation list/],
    // PortLessons BR-23 (3.22.0): in progress, an open deviation is a wait for the owner, not a fault; from ported on it is.
    ['a state beyond in progress with an open deviation', item('P-003', 'State', 'ported'), /P-003: state ported with deviation DEV-1 not approved/],
    ['a state beyond todo with an unreviewed dependency', item('P-002', 'State', 'in progress'), /P-002: state in progress with dependency P-001 not reviewed, accepted or dropped/],
    ['dropped without an approved Drop', item('P-005', 'Deviations', 'DEV-2'), /P-005: state dropped without an approved Drop/],
    // Kit 3.28.1: only an item whose own class is Drop is dropped; a Drop deviation it lists drops a part of it.
    ['dropped while the class is not Drop', item('P-005', 'Class', 'Replace'), /P-005: state dropped while its class is Replace: only an item whose own class is Drop is dropped; its Drop deviation drops that part, and the item is ported without it/],
    ['an item id used twice', item('P-002', '#', 'P-001'), /item id P-001 is used twice/],
    ['a row without an item id', item('P-002', '#', 'P-2'), /Items: row 3 has no item id/],
    ['a row without an item', item('P-002', 'Item', ''), /P-002: no item/],
    ['an unknown state', item('P-002', 'State', 'done'), /P-002: state done is not todo, in progress, ported, reviewed, accepted or dropped/],
    ['an empty cost cell beyond todo', item('P-001', 'Elapsed', ''), /P-001: Elapsed is empty while the state is ported: write pending until the figure is known/],
    ['an agent cost without its unit', item('P-000', 'Agent cost', '3.10'), /P-000: Agent cost `3\.10` is not a figure with its unit, pending or not recorded/],
    ['an elapsed time not in hours and minutes', item('P-000', 'Elapsed', '65 minutes'), /P-000: Elapsed `65 minutes` is not hours and minutes, pending or not recorded/],
    ['a missing section', (t) => t.replace(/## Costs[\s\S]*?(?=## Questions for the owner)/, ''), /section ## Costs is missing/],
    ['a placeholder of the template', item('P-002', 'Why', '<the justification>'), /placeholder <the justification> still stands/],
  ];
  for (const [what, change, fault] of ROADMAP_FAULTS) {
    test(`Porting AC-17: roadmap: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      edit(dir, ROADMAP, change);
      assertRed(dir, ROADMAP, fault);
    });
  }

  const DEVIATION_FAULTS = [
    ['an unknown item', deviation('DEV-2', 'Item', 'P-099'), /DEV-2: item P-099 is no roadmap item/],
    ['an unknown kind', deviation('DEV-2', 'Kind', 'Rewrite'), /DEV-2: kind Rewrite is not Drop, Replace, Redesign or Change/],
    ['an unknown decision', deviation('DEV-2', 'Decision', 'maybe'), /DEV-2: decision maybe is not open, approved or rejected/],
    ['a decision without a date', deviation('DEV-2', 'Date', ''), /DEV-2: decision approved without a date/],
    ['an empty cell before the decision', deviation('DEV-1', 'Why', ''), /DEV-1: Why is empty/],
    ['a row without a deviation id', deviation('DEV-2', 'Id', 'DEV'), /row 2 has no deviation id/],
  ];
  for (const [what, change, fault] of DEVIATION_FAULTS) {
    test(`Porting AC-17: deviation list: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      edit(dir, DEVIATIONS, change);
      assertRed(dir, DEVIATIONS, fault);
    });
  }
});

describe('Porting slice 6: the plan-roadmap skill (AC-19)', () => {
  const skill = () => readFileSync(join(KIT, 'packs/porting/skills/plan-roadmap/SKILL.md'), 'utf8');
  const says = (terms, what) => { for (const term of terms) assert.match(skill(), term, `the skill does not say ${what}: ${term}`); };

  test('Porting AC-19: the pack declares plan-roadmap, and the level 2 install puts it in place, recorded', () => {
    assert.ok(readPack(KIT, 'porting').skills.includes('plan-roadmap'), 'porting does not declare plan-roadmap');
    const kit = kitCopy();
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const rel = '.claude/skills/plan-roadmap/SKILL.md';
    assert.ok(existsSync(join(dir, rel)), `${rel} is not installed`);
    assert.equal(record(dir).files[rel], sha(read(dir, rel)), `${rel} is not recorded with its hash`);
    cleanup();
  });

  test('Porting AC-19: plan-roadmap has its name and a description that says when to use it', () => {
    assert.match(skill(), /^---\r?\nname: plan-roadmap\r?\ndescription: "[^"\n]*\bUse when\b[^"\n]*"\r?\n/);
  });

  test('Porting AC-19: plan-roadmap needs a green inventory', () => {
    says([/inventory[^\n]*`node scripts\/port\.mjs check`[^\n]*green/i, /not green[^\n]*stop/i], 'a green inventory first');
  });

  test('Porting AC-19: plan-roadmap puts the harness first and orders the items by dependency', () => {
    says([/first item[^\n]*parity harness[^\n]*`harness`/i, /order[^\n]*by dependency/i, /depends on stands? earlier/i], 'the harness first and the order');
  });

  test('Porting AC-19: plan-roadmap classifies each item by BR-2, with its order of preference', () => {
    says([/BR-2/, /\*\*Port\*\*/, /\*\*Redesign\*\*/, /\*\*Replace\*\*/, /\*\*Drop\*\*/, /Replace over Redesign, and Redesign over Port/i, /justification/i], 'BR-2');
  });

  test('Porting AC-19: every deviation is a proposal with a recommendation, and the skill writes no decision', () => {
    says([/every Drop, Replace and Redesign[^\n]*Change/i, /proposal[^\n]*recommendation/i, /decision `open`/i, /never writes? (a|the) decision/i], 'deviations as proposals');
  });

  test('Porting AC-19: questions follow BR-8: the recommended answer first, none in the conversation in a job, the waiting ids in the final answer', () => {
    says([/Questions for the owner/, /recommended answer first/i, /`ZYGGY_JOB`[^\n]*no question in the conversation/i, /final answer names the ids/i], 'BR-8');
  });

  test('Porting AC-19: plan-roadmap ends on port.mjs check green and the cost row of the roadmap', () => {
    says([/ends? on `node scripts\/port\.mjs check` green/i, /Costs row `roadmap`/i, /agent cost `pending`/i], 'the end');
  });
});

// Porting slice 7: which item comes next (version 0, kit 3.1.0). Integration: the installed `scripts/port.mjs next`
// on the five roadmaps of tests/fixtures/port-target/next/ (AC-18), and the installer's record (AC-20). Unit: the
// kit's texts (AC-20).
describe('Porting slice 7: port.mjs next names the next item, or what waits (AC-18)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-18: next exits 0 naming the first free item', () => {
    const { dir } = portTarget(kit, { roadmaps: 'first-free' });
    const run = portRun(dir, 'next');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^next: P-000 the original and the target both run one parity test$/m);
    assert.doesNotMatch(run.output, /P-001/);
  });

  test('Porting AC-18: next skips a first todo item that waits and names the second, which is free', () => {
    const { dir } = portTarget(kit, { roadmaps: 'skip-waiting' });
    const run = portRun(dir, 'next');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^next: P-002 a user submits a ticket$/m);
  });

  test('Porting AC-18: with items todo and none free, next exits 3 listing the open deviations, the dependencies not yet reviewed and the undecided questions', () => {
    const { dir } = portTarget(kit, { roadmaps: 'none-free' });
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    // Kit 3.5.0 (AC-64): the owner's decisions once each, with the items they hold back, then the first item in line and
    // what it waits for; an item that is only a dependency (P-002, of P-004) is no longer listed.
    assert.match(run.output, /^waiting: DEV-1, P-001, Q-2$/m);
    assert.match(run.output, /^- P-002: dependency P-001 is ported$/m);
    assert.match(run.output, /^- DEV-1: open, holds back P-003$/m);
    assert.match(run.output, /^- Q-2: undecided$/m);
    assert.doesNotMatch(run.output, /Q-1|^next:/m);
  });

  test('Porting AC-18: with no item todo, next exits 4: nothing left to port', () => {
    const { dir } = portTarget(kit, { roadmaps: 'nothing-left' });
    const run = portRun(dir, 'next');
    assert.equal(run.status, 4, run.output);
    assert.match(run.output, /^nothing left to port$/m);
  });

  test('Porting AC-18: the first free item with an approved Drop is reported as to be set dropped, not ported', () => {
    const { dir } = portTarget(kit, { roadmaps: 'drop' });
    const run = portRun(dir, 'next');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^next: P-001 the nightly mailer: Drop DEV-1 is approved: set it `dropped`, do not port it$/m);
    assert.doesNotMatch(run.output, /P-002/);
  });

  // Kit 3.28.1: an item is dropped only when its own class is Drop; an approved Drop deviation an item of another class
  // lists drops that part of it, and the item is ported without it.
  for (const cls of ['Replace', 'Port']) {
    test(`Porting AC-18 (3.28.1): a ${cls} item that lists an approved Drop of one part of it is named to port, never to set dropped`, () => {
      const { dir } = portTarget(kit, { roadmaps: 'partial-drop' });
      if (cls !== 'Replace') edit(dir, ROADMAP, item('P-001', 'Class', cls));
      const run = portRun(dir, 'next');
      assert.equal(run.status, 0, run.output);
      assert.match(run.output, /^next: P-001 the nightly mailer$/m);
      assert.doesNotMatch(run.output, /dropped|do not port/, run.output);
      const check = portRun(dir, 'check');
      assert.doesNotMatch(check.output, /P-001|DEV-1|DEV-2/, check.output);
    });
  }
});

describe('Porting slice 7: the kit is 3.1.0, version 0 of the porting pack (AC-20)', () => {
  const VERSION_0 = '3.1.0';
  const text = (rel) => readFileSync(join(KIT, rel), 'utf8');

  // Slice 12 moves the kit to 3.2.0 (AC-32), slice 13 to 3.3.0 (AC-35), the fix pass to 3.3.1, the correction pass to 3.3.2, slice 17 to 3.4.0, slice 18 to 3.5.0, its correction pass to 3.5.1, slice 19 to 3.6.0, its correction pass to 3.6.1, round 4 to 3.7.0: these two read the kit's current version; the 3.1.0 entry below stays.
  const CURRENT = KIT_NOW;
  test('Porting AC-20: the rules file and the plugin manifest carry the kit\'s version (3.1.0, now 3.7.0)', () => {
    assert.equal(text('.claude/rules/spec-driven.md').split(/\r?\n/)[0], `<!-- spec-driven-kit ${CURRENT} -->`);
    assert.equal(JSON.parse(text('.claude-plugin/plugin.json')).version, CURRENT);
  });

  test('Porting AC-20: a fresh install with porting records the kit\'s version (3.1.0, now 3.7.0)', () => {
    const kit = kitCopy();
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    assert.equal(record(dir).kitVersion, CURRENT);
    cleanup();
  });

  test('Porting AC-20: CHANGELOG has a 3.1.0 entry above 3.0.1 that describes the pack, the process, version 0 and port.mjs next, with upgrade notes', () => {
    const changelog = text('CHANGELOG.md');
    const at = changelog.indexOf('## 3.1.0 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.0.1 ('), 'no 3.1.0 entry above 3.0.1');
    const entry = changelog.slice(at, changelog.indexOf('## 3.0.1 ('));
    for (const term of [/`porting`/, /process pack/i, /roadmap item/i, /version 0/i, /`node scripts\/port\.mjs next`/, /`node scripts\/port\.mjs check`/, /readOnlyDirs/, /### Upgrade notes/]) {
      assert.match(entry, term, `the 3.1.0 entry does not say ${term}`);
    }
  });

  test('Porting AC-20: the README describes version 0 and port.mjs next', () => {
    const readme = text('README.md');
    for (const term of [/[Vv]ersion 0 of the porting pack/, /`node scripts\/port\.mjs next`/, /exits? 3/, /exits? 4/]) {
      assert.match(readme, term, `the README does not say ${term}`);
    }
  });
});

// Porting slice 8: the .NET guidance. Integration: the installer with the stack pack (AC-21). Unit: the stack pack's
// rule and the generic texts as data (AC-22). The mutation check's --evidence (AC-28) is in tests/mutation-check.test.mjs.
const DOTNET_RULE = 'packs/porting-dotnet/rules/porting-dotnet-framework.md';
const DOTNET_RULE_TARGET = '.claude/rules/porting-dotnet-framework.md';

describe('Porting slice 8: the porting-dotnet pack installs with what it needs (AC-21)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-21: --packs porting-dotnet alone is refused naming the pack it needs, and nothing is written', () => {
    for (const [packs, needed] of [['porting-dotnet', 'porting'], ['porting-dotnet,porting', 'dotnet-shared'], ['porting-dotnet,dotnet-shared', 'porting']]) {
      const dir = project();
      const run = install(kit, 'apply', dir, '--level', '2', '--packs', packs);
      assert.notEqual(run.status, 0, `${packs}: ${run.output}`);
      assert.match(run.stderr, new RegExp(`install: pack porting-dotnet needs pack ${needed}; add it to --packs`), `${packs}: ${run.output}`);
      assert.deepEqual(tree(dir), {}, `${packs}: something was written`);
    }
  });

  test('Porting AC-21: with porting and dotnet-shared it installs at level 2, the guideline in place, and the record holds the three packs', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet');
    assert.equal(run.status, 0, run.output);
    assert.ok(existsSync(join(dir, DOTNET_RULE_TARGET)), `${DOTNET_RULE_TARGET} is not installed`);
    const rec = record(dir);
    assert.equal(rec.level, 2);
    assert.deepEqual([...rec.packs].sort(), ['dotnet-shared', 'porting', 'porting-dotnet']);
    assert.equal(rec.files[DOTNET_RULE_TARGET], sha(read(dir, DOTNET_RULE_TARGET)), 'the guideline is not recorded with its hash');
    assert.deepEqual(rec.process, PROCESS, 'the stack pack changed the process');
  });
});

describe('Porting slice 8: the .NET Framework guideline (AC-22)', () => {
  const rule = () => readFileSync(join(KIT, DOTNET_RULE), 'utf8');
  const body = () => rule().replace(/^---\r?\n[\s\S]*?\r?\n---\r?\n/, '');
  const says = (terms, what) => { for (const term of terms) assert.match(rule(), term, `the guideline does not say ${what}: ${term}`); };

  test('Porting AC-22: porting-dotnet needs porting and dotnet-shared, declares its one rule and no process', () => {
    const pack = readPack(KIT, 'porting-dotnet');
    assert.deepEqual([...pack.needs].sort(), ['dotnet-shared', 'porting']);
    assert.deepEqual(pack.rules, ['porting-dotnet-framework']);
    assert.equal(pack.process, null);
    assert.match(pack.recommend, /\.NET Framework/);
  });

  test('Porting AC-22: the rule starts with the guideline line of role porting and is scoped to the port folder', () => {
    assert.equal(body().split(/\r?\n/)[0], '<!-- guideline: porting -->');
    assert.deepEqual(frontmatterList(rule(), 'paths'), ['_port/**']);
  });

  test('Porting AC-22: the rule names what to inventory in a .NET Framework 4.x application', () => {
    says([/\.NET Framework 4\.x/, /`\.csproj`/, /packages\.config/, /`[Ww]eb\.config`/, /Global\.asax/, /OWIN/, /Entity Framework 6|EF6/, /migrations/i, /dependency injection container/i, /bundling/i, /background job/i], 'what to inventory');
  });

  test('Porting AC-22: the rule names the usual Replace candidates on modern .NET', () => {
    says([/Replace candidates/i, /ASP\.NET Core/, /EF Core/, /ASP\.NET Core Identity/, /built-in dependency injection/i, /IConfiguration|appsettings\.json/, /hosted service/i], 'the Replace candidates');
  });

  test('Porting AC-22: the rule says how the parity harness reaches both code bases', () => {
    says([/parity harness/i, /Reference run folder/, /over HTTP|through HTTP/i], 'the parity harness');
  });

  test('Porting AC-22: the rule maps the testing rules to a roadmap item, and names the mutation check\'s command for an item', () => {
    says([/<!-- guideline: testing -->/, /roadmap item[^\n]*(in place of|where it says) (a|the) slice/i, /T-1 to T-13/, /R-1 to R-7/, /parity test[^\n]*slice test/i,
      /`node scripts\/mutation-check\.mjs --slice <item id> --base <[^>]+> --evidence _port\/items\/<item id>\/`/], 'the mapping of the testing rules');
  });

  test('Porting AC-22: the generic texts find the stack guidance by its first line and name no stack pack', () => {
    for (const rel of ['packs/porting/rules/porting.md', 'packs/porting/skills/analyse-source/SKILL.md', 'packs/porting/skills/plan-roadmap/SKILL.md']) {
      const text = readFileSync(join(KIT, rel), 'utf8');
      assert.match(text, /guideline of role `porting`[^\n]*`<!-- guideline: porting -->`|`<!-- guideline: porting -->`[^\n]*when one is installed/, `${rel} does not find the guidance by its first line`);
      assert.doesNotMatch(text, /porting-dotnet/, `${rel} names the stack pack`);
    }
  });
});

// Porting slice 9: the reference gate. Integration: the installed runner of a level 2 install with porting, with
// recording step commands: each appends its name, the reference environment value it saw and its arguments to a log.
const RECORDER = `import { appendFileSync } from 'node:fs';
const [step, ...args] = process.argv.slice(2);
appendFileSync('steps.log', [step, process.env.PORT_TARGET ?? '-', ...args].join(' ') + String.fromCharCode(10));
if (step === 'fail') process.exit(1);
if (args.includes('Missing')) console.log('No tests found');
`;
const REFERENCE = {
  commands: ['node rec.mjs build-original', 'node rec.mjs test-original'],
  integration: { command: 'node rec.mjs test-original', filter: '--filter {tests}', separator: '|' },
  env: { PORT_TARGET: 'original' },
};
const STATE_FILE = '.claude/spec-driven.state.json';

/** A level 2 port with recording commands for the item gate and the feature gate, and the given verify.reference ('none': no key). */
function referenceProject(kit, reference = REFERENCE) {
  const dir = guardedProject(kit, { commands: ['node rec.mjs build', 'node rec.mjs test'], integration: { command: 'node rec.mjs test', filter: '--filter {tests}' } });
  const config = JSON.parse(read(dir, '.claude/spec-driven.json'));
  if (reference === 'none') delete config.verify.reference;
  else config.verify.reference = reference;
  writeFileSync(join(dir, '.claude/spec-driven.json'), JSON.stringify(config, null, 2));
  writeFileSync(join(dir, 'rec.mjs'), RECORDER);
  writeFileSync(join(dir, STATE_FILE), '{ "verifiedFingerprint": "before" }\n');
  return dir;
}
const runner = (dir, ...args) => {
  const env = { ...process.env };
  delete env.PORT_TARGET;
  const run = spawnSync(process.execPath, [join(dir, RUNNER), ...args], { encoding: 'utf8', env });
  return { status: run.status, output: `${run.stdout}${run.stderr}` };
};
const steps = (dir) => (existsSync(join(dir, 'steps.log')) ? read(dir, 'steps.log').trim().split(/\r?\n/) : []);

describe('Porting slice 9: the reference gate runs the tests against the original (AC-23)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-23: both reference commands ran in order, the second filtered to the test, each saw the environment value; the output names the reference gate; exit 0; the verified-tree state unchanged', () => {
    const dir = referenceProject(kit);
    const run = runner(dir, '--reference', 'Harness_StartsBoth');
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(steps(dir), ['build-original original', 'test-original original --filter Harness_StartsBoth']);
    assert.match(run.output, /Verification green: reference gate/, `the output does not name the reference gate: ${run.output}`);
    assert.equal(read(dir, STATE_FILE), '{ "verifiedFingerprint": "before" }\n', 'the reference gate changed the verified-tree state');
  });

  test('Porting AC-23: the config template holds verify.reference null, and the porting rule names the reference gate and the item gate', () => {
    assert.equal(JSON.parse(readFileSync(join(KIT, '.claude/templates/spec-driven.json'), 'utf8')).verify.reference, null);
    const rule = readFileSync(join(KIT, 'packs/porting/rules/porting.md'), 'utf8');
    assert.match(rule, /`node \.claude\/hooks\/verify\.mjs --reference <test>/, 'the porting rule does not name the reference gate');
    assert.match(rule, /`node \.claude\/hooks\/verify\.mjs --slice <test>/, 'the porting rule does not name the item gate');
  });
});

describe('Porting slice 9: the reference gate is red when it cannot prove anything (AC-24)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-24: without verify.reference it exits 1 with the BR-17 message and runs nothing', () => {
    for (const reference of ['none', null]) {
      const dir = referenceProject(kit, reference);
      const run = runner(dir, '--reference', 'Harness_StartsBoth');
      assert.equal(run.status, 1, run.output);
      assert.match(run.output, /Gate not run: no verify\.reference in \.claude\/spec-driven\.json: the reference gate needs the commands that run the tests against the original\./);
      assert.deepEqual(steps(dir), []);
    }
  });

  test('Porting AC-24: a failing reference command makes it exit 1 and stops the gate', () => {
    const dir = referenceProject(kit, { ...REFERENCE, commands: ['node rec.mjs fail', 'node rec.mjs test-original'] });
    const run = runner(dir, '--reference', 'Harness_StartsBoth');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /FAIL {2}node rec\.mjs fail/);
    assert.match(run.output, /Verification red: reference gate/);
    assert.deepEqual(steps(dir), ['fail original']);
    assert.equal(read(dir, STATE_FILE), '{ "verifiedFingerprint": "before" }\n', 'a red reference gate changed the verified-tree state');
  });

  test('Porting AC-24: a filter that matches zero tests makes it exit 1', () => {
    const dir = referenceProject(kit);
    const run = runner(dir, '--reference', 'Missing');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /the filter matched zero tests: the reference gate proves nothing until --reference names parity tests/);
  });

  test('Porting AC-24: without a test name it exits 1 and runs nothing', () => {
    const dir = referenceProject(kit);
    const run = runner(dir, '--reference');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /Gate not run: the reference gate needs the parity tests to run against the original: --reference <test>/);
    assert.deepEqual(steps(dir), []);
  });
});

describe('Porting slice 9: the item gate and the feature gate run nothing of the reference (AC-25)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-25: the item gate and the feature gate run no reference command and no command sees the reference environment value', () => {
    for (const args of [['--slice', 'PortTests'], ['--feature'], []]) {
      const dir = referenceProject(kit);
      const run = runner(dir, ...args);
      assert.equal(run.status, 0, `${args.join(' ')}: ${run.output}`);
      const ran = steps(dir);
      assert.ok(ran.length === 2, `${args.join(' ')}: ${ran.join('; ')}`);
      for (const line of ran) {
        assert.doesNotMatch(line, /original/, `${args.join(' ')}: a reference command ran or the reference value was seen: ${line}`);
        assert.match(line, /^(build|test) -( |$)/, `${args.join(' ')}: ${line}`);
      }
    }
  });
});

// Porting slice 10: the port note and the cost. Integration: the installed `scripts/port.mjs check` on the fixture's
// port note of P-001 and on one planted fault each (AC-26); the installed `scripts/port.mjs cost` on the two roadmaps of
// tests/fixtures/port-target/cost/ (AC-27). Unit: the porting rule's hand procedure.
const NOTE = '_port/items/P-001/note.md';
const proofLine = (label, value) => (t) => t.replace(new RegExp(`^- \\*\\*${label}\\*\\*:.*$`, 'm'), value === null ? '' : `- **${label}**: ${value}`);

describe('Porting slice 10: the port note is checked (AC-26)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-26: the complete port note of a ported item is green', () => {
    const { dir } = portTarget(kit);
    assert.ok(existsSync(join(dir, NOTE)), 'the fixture has no port note');
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
  });

  // Slice 12: the Verdict line arrived (AC-32), so a reviewed item with an empty Review section is now red.
  test('Porting AC-26: the note of a reviewed item with an empty Review section is red from slice 12 on (AC-32)', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, item('P-001', 'State', 'reviewed'));
    assert.match(read(dir, NOTE), /## Review\r?\n\r?\n## Questions/, 'the fixture\'s Review section is not empty');
    assertRed(dir, NOTE, /state reviewed without a Verdict line that says PARITY/);
  });

  test('Porting AC-26: the text "no mutation check for this stack" is accepted as the score line', () => {
    const { dir } = portTarget(kit);
    edit(dir, NOTE, proofLine('Mutation', 'no mutation check for this stack'));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
  });

  test('Porting AC-26: the note of an item in progress needs no Proof yet', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, item('P-001', 'State', 'in progress'));
    for (const label of ['Reference gate', 'Seen red on the port', 'Item gate', 'Mutation']) edit(dir, NOTE, proofLine(label, null));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
  });

  const NOTE_FAULTS = [
    ['a missing section', (t) => t.replace(/## Questions\r?\n\r?\nnone\r?\n\r?\n/, ''), /section ## Questions is missing/],
    ['a section out of order', (t) => t.replace(/## Lessons for the pack\r?\n\r?\nnone\r?\n/, '').replace(/## Item\r?\n/, '## Lessons for the pack\n\nnone\n\n## Item\n'), /section ## Item stands out of order/],
    ['a source path that does not exist in the original', (t) => t.replace('`Domain/Ticket.src`, `Domain/Model/`', '`Domain/Missing.src`, `Domain/Model/`'), /Source paths: `Domain\/Missing\.src` does not exist in the original/],
    ['a source folder that does not exist in the original', (t) => t.replace('`Domain/Ticket.src`, `Domain/Model/`', '`Domain/Ticket.src`, `Domain/Gone/`'), /Source paths: `Domain\/Gone\/` does not exist in the original/],
    ['a behaviour\'s source path that does not exist in the original', (t) => t.replace('`Domain/Ticket.src:12-40`', '`Domain/Gone.src:12-40`'), /Behaviour: row 1: `Domain\/Gone\.src` does not exist in the original/],
    ['a target path that does not exist in the project', (t) => t.replace('`src/Tickets/TicketStore.src`', '`src/Tickets/Gone.src`'), /Target paths: `src\/Tickets\/Gone\.src` does not exist in the project/],
    ['a target folder that does not exist in the project', (t) => t.replace('`tests/Tickets/`', '`tests/Gone/`'), /Target paths: `tests\/Gone\/` does not exist in the project/],
    ['a behaviour without a parity test', (t) => t.replace('| `Ticket_Comments_KeepTheirOrder` |', '| |'), /Behaviour: row 2 has no parity test/],
    ['a behaviour without its source', (t) => t.replace('| `Domain/Model/Comment.src` |', '| |'), /Behaviour: row 2 has no source/],
    ['a Behaviour table with other columns', (t) => t.replace('| Behaviour | Source | Parity test |', '| Behaviour | Parity test |'), /Behaviour: the table's header is not \| Behaviour \| Source \| Parity test \|/],
    ['a deviation that is not in the deviation list', (t) => t.replace(/## Deviations\r?\n\r?\nnone/, '## Deviations\n\nDEV-9'), /deviation DEV-9 is not in the deviation list/],
    ['a deviation that is not approved', (t) => t.replace(/## Deviations\r?\n\r?\nnone/, '## Deviations\n\nDEV-2, DEV-1'), /deviation DEV-1 is not approved/],
    ['a ported item without the Proof line Reference gate', proofLine('Reference gate', null), /state ported without the Proof line Reference gate/],
    ['a ported item without the Proof line Seen red on the port', proofLine('Seen red on the port', null), /state ported without the Proof line Seen red on the port/],
    ['a ported item without the Proof line Item gate', proofLine('Item gate', null), /state ported without the Proof line Item gate/],
    ['a ported item without the Proof line Mutation', proofLine('Mutation', null), /state ported without the Proof line Mutation/],
    ['a ported item whose Reference gate line is not the runner\'s green line', proofLine('Reference gate', 'Verification red: reference gate'), /state ported without the Proof line Reference gate/],
    ['a ported item whose Item gate line is a placeholder', proofLine('Item gate', '<the item gate\'s last line>'), /state ported without the Proof line Item gate/],
    ['a ported item with an empty Seen red on the port', proofLine('Seen red on the port', ''), /state ported without the Proof line Seen red on the port/],
    ['a ported item whose Seen red on the port is the template\'s placeholder', proofLine('Seen red on the port', '<the failure\'s message>'), /state ported without the Proof line Seen red on the port/],
    ['a ported item whose Mutation line is not the score line', proofLine('Mutation', 'not run'), /state ported without the Proof line Mutation/],
  ];
  for (const [what, change, fault] of NOTE_FAULTS) {
    test(`Porting AC-26: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      edit(dir, NOTE, change);
      assertRed(dir, NOTE, fault);
    });
  }

  for (const state of ['reviewed', 'accepted']) {
    test(`Porting AC-26: a ${state} item without a Proof line is red`, () => {
      const { dir } = portTarget(kit);
      edit(dir, ROADMAP, item('P-001', 'State', state));
      edit(dir, NOTE, proofLine('Item gate', null));
      assertRed(dir, NOTE, new RegExp(`state ${state} without the Proof line Item gate`));
    });
  }
});

describe('Porting slice 10: port.mjs cost shows what the port has cost (AC-27)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-27: cost prints every cost row, the three totals per unit, and lists each pending or empty figure', () => {
    const { dir } = portTarget(kit, { cost: 'pending' });
    const run = portRun(dir, 'cost');
    assert.equal(run.status, 0, run.output);
    const lines = run.output.split(/\r?\n/);
    for (const row of [
      'analyse: agent cost 2.40 USD, elapsed 1h 10m, owner time 0h 15m',
      'roadmap: agent cost pending, elapsed 0h 30m, owner time pending',
      'close: agent cost empty, elapsed empty, owner time empty',
      'P-000 the original and the target both run one parity test: agent cost 3.10 USD, elapsed 1h 05m, owner time 0h 20m',
      'P-001 tickets are stored and read back: agent cost pending, elapsed 2h 10m, owner time pending',
      'P-002 a user submits a ticket: agent cost empty, elapsed empty, owner time empty',
      'P-003 a closed ticket cannot be edited | only reopened: agent cost empty, elapsed empty, owner time empty',
      'P-004 every page needs a signed-in user: agent cost pending, elapsed 0h 40m, owner time pending',
      'P-005 the nightly mailer: agent cost 0.15 EUR, elapsed 0h 05m, owner time 0h 02m',
      'total agent cost: 5.50 USD, 0.15 EUR so far, 6 of 9 figures pending or empty',
      'total elapsed: 5h 40m so far, 3 of 9 figures pending or empty',
      'total owner time: 0h 37m so far, 6 of 9 figures pending or empty',
      'pending figures: 15',
    ]) assert.ok(lines.includes(row), `no line "${row}":\n${run.output}`);
    assert.deepEqual(lines.filter((line) => line.startsWith('- ')), [
      '- roadmap Agent cost: pending', '- roadmap Owner time: pending',
      '- close Agent cost: empty', '- close Elapsed: empty', '- close Owner time: empty',
      '- P-001 Agent cost: pending', '- P-001 Owner time: pending',
      '- P-002 Agent cost: empty', '- P-002 Elapsed: empty', '- P-002 Owner time: empty',
      '- P-003 Agent cost: empty', '- P-003 Elapsed: empty', '- P-003 Owner time: empty',
      '- P-004 Agent cost: pending', '- P-004 Owner time: pending',
    ]);
  });

  test('Porting AC-27: a roadmap without a pending figure lists none, and its totals add every row', () => {
    const { dir } = portTarget(kit, { cost: 'none-pending' });
    const run = portRun(dir, 'cost');
    assert.equal(run.status, 0, run.output);
    const lines = run.output.split(/\r?\n/);
    for (const row of ['total agent cost: 11.55 USD', 'total elapsed: 5h 20m', 'total owner time: 1h 22m', 'pending figures: none']) {
      assert.ok(lines.includes(row), `no line "${row}":\n${run.output}`);
    }
    assert.equal(lines.filter((line) => line.startsWith('- ')).length, 0, run.output);
  });

  test('Porting AC-27: without a roadmap cost exits 1 and says so', () => {
    const { dir } = portTarget(kit);
    rmSync(join(dir, ROADMAP));
    const run = portRun(dir, 'cost');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /^port cost: no roadmap at _port\/roadmap\.md: plan-roadmap writes it$/m);
  });
});

describe('Porting slice 10: the hand procedure names the note\'s check and the cost (AC-26, AC-27)', () => {
  // Slice 11: the hand procedure moved from the rule to the port-item skill; the statements are read there.
  test('Porting AC-26 AC-27: the item procedure (port-item) checks the completed note with port.mjs check and shows the cost with port.mjs cost', () => {
    const hand = readFileSync(join(KIT, 'packs/porting/skills/port-item/SKILL.md'), 'utf8');
    assert.match(hand, /note[^\n]*`node scripts\/port\.mjs check`[^\n]*green/i, 'the hand procedure does not check the note');
    assert.match(hand, /`node scripts\/port\.mjs cost`[^\n]*pending/i, 'the hand procedure does not name port.mjs cost');
  });
});

// Porting slice 14 ⚠️: the reference run, checked. Integration: the installed `scripts/port.mjs check` on the fixture's
// reference run and on one planted fault each (AC-38), with the roadmap's item states (AC-39); the installed
// `scripts/port.mjs next` (AC-40); the installer (AC-37). Unit: the porting rule's text (AC-37).
const NEED_COLUMNS = ['#', 'Need', 'Kind', 'Source', 'Supplied by', 'Where', 'State'];
const need = setCell(NEED_COLUMNS);
const runLine = (label, value) => (t) => t.replace(new RegExp(`^- \\*\\*${label}\\*\\*:.*$`, 'm'), `- **${label}**: ${value}`);
const NOT_YET = 'not established yet';
/** The Proof section's line; the Commands section has a line with the same label, which runLine changes. */
const proof = (value) => (t) => t.replace(/(## Proof[\s\S]*?^- \*\*Smoke check\*\*:).*$/m, `$1 ${value}`);
const noProof = proof(NOT_YET);
const then = (...changes) => (t) => changes.reduce((text, change) => change(text), t);
/** The reference run with a need that waits for the owner: nothing can be started yet, so no command and no result. */
const waitingRun = (place) => then(need('N-3', 'Where', `\`${place}\``), need('N-3', 'State', 'waiting'),
  ...['Build', 'Reset', 'Start', 'Smoke check', 'Stop'].map((label) => runLine(label, NOT_YET)), noProof);
/** A second question of the reference run, not answered yet. */
const undecidedQuestion = (t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-2 | May a copy of the production data be used? | No: an anonymised copy | | |\n');
/** Kit 3.6.1: the left-out fault names whose question it lacks, and the repair. */
const LEFT_OUT_FAULT = /N-5: left out without an answered question: the need names no answered question of the reference run; name it in Where, Q-<n> or reference run Q-<n>/;
const checkGreen = (dir, what) => {
  const run = portRun(dir, 'check');
  assert.equal(run.status, 0, `${what}:\n${run.output}`);
};

describe('Porting slice 14: the reference run\'s format is checked (AC-38)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const FAULTS = [
    ['a missing section', () => (t) => t.replace(/## Proof[\s\S]*?(?=## Questions)/, ''), /section ## Proof is missing/],
    ['a need without an id', () => (t) => t.replace('| N-2 | the ticket database', '|  | the ticket database'), /Needs: row 2 has no id/],
    ['an id used twice', () => (t) => t.replace('| N-2 | the ticket database', '| N-1 | the ticket database'), /id N-1 is used twice/],
    ['a fifth state', () => need('N-1', 'State', 'installed'), /N-1: state installed is not provided, stubbed, scripted, waiting or left out/],
    ['an unknown kind', () => need('N-1', 'Kind', 'Hardware'), /N-1: kind Hardware is not Build, Data, Configuration, Licence, Machine, External service or Install step/],
    ['an unknown supplier', () => need('N-1', 'Supplied by', 'the vendor'), /N-1: supplier the vendor is not Claude or owner/],
    ['a source path that is not in the original', () => need('N-4', 'Source', '`Jobs/Missing.src`'), /N-4: source path `Jobs\/Missing\.src` does not exist in the original/],
    ['a need without a source path', () => need('N-4', 'Source', 'the mailer'), /N-4: no source path/],
    ['an owner\'s place that is a relative path', () => need('N-3', 'Where', '`supplies/grid.lic`'), /N-3: the owner's place `supplies\/grid\.lic` is not an absolute path/],
    ['an owner\'s place inside the project', ({ dir }) => need('N-3', 'Where', `\`${slash(join(dir, 'CLAUDE.md'))}\``), /N-3: the owner's place `.+` lies inside the project/],
    ['an owner\'s place inside the original', ({ orig }) => need('N-3', 'Where', `\`${slash(join(orig, 'Web/Startup.src'))}\``), /N-3: the owner's place `.+` lies inside the original/],
    ['an owner\'s place that does not exist while the state is provided', ({ supply }) => need('N-3', 'Where', `\`${slash(supply)}.gone\``), /N-3: the owner's place `.+\.gone` does not exist while the state is provided/],
    ['an owner\'s need without a place', () => need('N-3', 'Where', 'the owner has it'), /N-3: no place for what the owner supplies/],
    ['a need Claude supplies that does not say what makes it available', () => need('N-1', 'Where', ''), /N-1: nothing says what makes it available/],
    ['left out without a question', () => need('N-5', 'Where', 'not needed'), LEFT_OUT_FAULT],
    ['left out with a question that has no answer', () => (t) => t.replace('| Yes | 2026-12-05 |', '| | |'), LEFT_OUT_FAULT],
    ['left out with a question that is not the reference run\'s', () => need('N-5', 'Where', 'Q-7'), LEFT_OUT_FAULT],
    ['a result in Proof while a need waits', ({ supply }) => then(need('N-3', 'State', 'waiting'), need('N-3', 'Where', `\`${slash(supply)}\``)), /Proof: a smoke check result while N-3 is waiting/],
    ['a result in Proof while a command is not established', () => runLine('Start', NOT_YET), /Proof: a smoke check result while the command Start is not established/],
    ['a command that is neither a command nor not established yet', () => runLine('Reset', 'the reset script'), /Commands: Reset is neither a command in backticks nor not established yet/],
    ['a command line that is missing', () => (t) => t.replace(/^- \*\*Stop\*\*:.*\r?\n/m, ''), /Commands: no line for Stop/],
    ['a Proof line that is neither a result with its date nor not established yet', () => proof('it answered'), /Proof: the Smoke check line is neither a result with its date nor not established yet/],
    ['a placeholder of the template', () => need('N-1', 'Need', '<what the original needs>'), /placeholder <what the original needs> still stands/],
    ['a question without a recommended answer', () => (t) => t.replace('| Yes: leave it out, the local sign-in is enough |', '| |'), /Q-1 has no recommended answer/],
  ];
  for (const [what, change, fault] of FAULTS) {
    test(`Porting AC-38: the reference run is green as it stands; ${what} is red, naming the fault`, () => {
      const target = portTarget(kit);
      checkGreen(target.dir, 'the fixture');
      edit(target.dir, REFERENCE_RUN, change(target));
      assertRed(target.dir, REFERENCE_RUN, fault);
    });
  }

  test('Porting AC-38: a reference run with a need waiting, its commands and its Proof not established yet is green while no item is beyond todo', () => {
    const { dir, supply } = portTarget(kit);
    edit(dir, ROADMAP, then(...['P-000', 'P-001', 'P-004'].map((id) => item(id, 'State', 'todo')), item('P-005', 'Depends on', '')));
    edit(dir, REFERENCE_RUN, waitingRun(`${slash(supply)}.not-there-yet`));
    checkGreen(dir, 'a reference run that waits for the owner, every item todo or dropped');
  });

  test('Porting AC-38: an owner\'s place reached through a link into the original is red', () => {
    const { dir, orig } = portTarget(kit);
    const link = join(tempDir('links'), 'into-the-original');
    symlinkSync(orig, link, LINK);
    edit(dir, REFERENCE_RUN, need('N-3', 'Where', `\`${slash(join(link, 'Web/Startup.src'))}\``));
    assertRed(dir, REFERENCE_RUN, /N-3: the owner's place `.+` lies inside the original/);
  });

  test('Porting AC-38: the template the pack installs has the artefact\'s sections, tables and lines: its only faults are its placeholders', () => {
    const { dir } = portTarget(kit);
    writeFileSync(join(dir, REFERENCE_RUN), read(dir, '.claude/templates/port-reference-run-template.md'));
    const run = portRun(dir, 'check');
    const lines = run.output.split(/\r?\n/).filter((line) => line.startsWith(`port check: ${REFERENCE_RUN}: `));
    assert.ok(lines.length > 0, `the template's placeholders are no fault:\n${run.output}`);
    assert.ok(lines.some((line) => /placeholder <what the original needs> still stands/.test(line)), `the template's placeholders are no fault:\n${run.output}`);
    for (const line of lines) assert.doesNotMatch(line, /section ## |the table's header|has no id|no line for|neither a command/, 'the template breaks its own format');
  });
});

describe('Porting slice 14: no item is beyond todo before the original runs (AC-39)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  /** The four ways a reference run is not green, each as a change of the project and what the check says is missing. */
  const NOT_GREEN = [
    ['the artefact is missing', (dir) => rmSync(join(dir, REFERENCE_RUN)), 'no _port/reference-run.md'],
    ['a need is waiting', (dir, supply) => edit(dir, REFERENCE_RUN, waitingRun(`${slash(supply)}.not-there-yet`)), 'N-3 is waiting'],
    ['a command is not established', (dir) => edit(dir, REFERENCE_RUN, then(runLine('Start', NOT_YET), noProof)), 'the command Start is not established'],
    ['the smoke check\'s result is not recorded', (dir) => edit(dir, REFERENCE_RUN, noProof), 'the smoke check\'s result is not recorded'],
  ];
  const escaped = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

  for (const [what, change, missing] of NOT_GREEN) {
    test(`Porting AC-39: ${what}: green while every item is todo, red on each item in progress, ported or accepted, naming it`, () => {
      const todo = portTarget(kit);
      edit(todo.dir, ROADMAP, then(...['P-000', 'P-001', 'P-004'].map((id) => item(id, 'State', 'todo')), item('P-005', 'Depends on', '')));
      change(todo.dir, todo.supply);
      checkGreen(todo.dir, `every item todo and ${what}`);

      const { dir, supply } = portTarget(kit);
      checkGreen(dir, 'the green reference run with items beyond todo');
      change(dir, supply);
      for (const [id, state] of [['P-000', 'accepted'], ['P-001', 'ported'], ['P-004', 'in progress']]) {
        assertRed(dir, ROADMAP, new RegExp(`${id} is ${state} and the reference run is not green: .*${escaped(missing)}.*`));
      }
      const run = portRun(dir, 'check');
      assert.doesNotMatch(run.output, /P-00[235] is (todo|dropped) and the reference run/, 'an item that is todo or dropped needs no reference run');
    });
  }

  test('Porting AC-39: an item reviewed without a green reference run is red too', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, item('P-001', 'State', 'reviewed'));
    edit(dir, REFERENCE_RUN, noProof);
    assertRed(dir, ROADMAP, /P-001 is reviewed and the reference run is not green: the smoke check's result is not recorded/);
  });

  test('Porting AC-39: a green reference run with an undecided question of its own is green: a question alone does not keep an item in todo', () => {
    const { dir } = portTarget(kit);
    edit(dir, REFERENCE_RUN, undecidedQuestion);
    checkGreen(dir, 'a green reference run with an undecided question, items beyond todo');
  });
});

describe('Porting slice 14: port.mjs next waits for the reference run (AC-40)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-40: with a free item, next names it when the reference run is green and exits 3 naming the needs that wait and the undecided questions when it is not', () => {
    const { dir, supply } = portTarget(kit, { roadmaps: 'first-free' });
    const green = portRun(dir, 'next');
    assert.equal(green.status, 0, green.output);
    assert.match(green.output, /^next: P-000 /m);

    edit(dir, REFERENCE_RUN, then(waitingRun(`${slash(supply)}.not-there-yet`),
      (t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-2 | May a copy of the production data be used? | No: an anonymised copy | | |\n')));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^waiting: reference run, N-3, Q-2$/m);
    assert.match(run.output, /^- reference run: N-3 is waiting$/m);
    assert.match(run.output, /^- reference run: Q-2 is undecided$/m);
    assert.match(run.output, /^- reference run: the command Build is not established$/m);
    assert.doesNotMatch(run.output, /^next:|P-000|Q-1/m, 'a free item is named, or the roadmap\'s waits are listed while an item is free');
  });

  test('Porting AC-40: a green reference run with an undecided question of its own does not keep next from naming the free item', () => {
    const { dir } = portTarget(kit, { roadmaps: 'first-free' });
    edit(dir, REFERENCE_RUN, undecidedQuestion);
    const run = portRun(dir, 'next');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^next: P-000 /m);
  });

  const INCOMPLETE = [
    ['the artefact is missing', (dir) => rmSync(join(dir, REFERENCE_RUN)), /^- reference run: no _port\/reference-run\.md$/m],
    ['a command is not established', (dir) => edit(dir, REFERENCE_RUN, then(runLine('Start', NOT_YET), noProof)), /^- reference run: the command Start is not established$/m],
    ['the smoke check\'s result is not recorded', (dir) => edit(dir, REFERENCE_RUN, noProof), /^- reference run: the smoke check's result is not recorded$/m],
  ];
  for (const [what, change, line] of INCOMPLETE) {
    test(`Porting AC-40: ${what}: next exits 3 naming the reference run`, () => {
      const { dir } = portTarget(kit, { roadmaps: 'first-free' });
      change(dir);
      const run = portRun(dir, 'next');
      assert.equal(run.status, 3, run.output);
      assert.match(run.output, /^waiting: reference run$/m);
      assert.match(run.output, line);
      assert.doesNotMatch(run.output, /^next:/m);
    });
  }

  test('Porting AC-40: with no item free, the roadmap\'s own waits follow the reference run\'s in the same list', () => {
    const { dir, supply } = portTarget(kit, { roadmaps: 'none-free' });
    edit(dir, REFERENCE_RUN, waitingRun(`${slash(supply)}.not-there-yet`));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    // Kit 3.5.0 (AC-64): P-002, only a dependency, is no longer listed; the open deviation is listed once, with its item.
    assert.match(run.output, /^waiting: reference run, N-3, DEV-1, P-001, Q-2$/m);
    assert.match(run.output, /^- reference run: N-3 is waiting$/m);
    assert.match(run.output, /^- DEV-1: open, holds back P-003$/m);
    assert.match(run.output, /^- Q-2: undecided$/m);
  });

  test('Porting AC-40: with no item todo, next exits 4 whatever the reference run\'s state', () => {
    const { dir } = portTarget(kit, { roadmaps: 'nothing-left' });
    rmSync(join(dir, REFERENCE_RUN));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 4, run.output);
    assert.match(run.output, /^nothing left to port$/m);
  });
});

describe('Porting slice 14: the porting rule states the reference run (AC-37)', () => {
  const rule = () => readFileSync(join(KIT, 'packs/porting/rules/porting.md'), 'utf8');
  const row = (first) => {
    const found = rule().split(/\r?\n/).filter((line) => line.startsWith(`| ${first} |`));
    assert.equal(found.length, 1, `the rule has ${found.length} rows for ${first}`);
    return found[0];
  };
  const STATEMENTS = {
    'the reference run is phase 1, before the analysis, with what it writes where and who decides': ['1. Reference run',
      [/needs to/, /disposable copy/, /`_port\/reference-run\.md`/, /`_port\/reference\/`/, /The owner: what only the owner can supply, and each question/, /smoke check/]],
    'BR-23: the original is made to run before the analysis': ['BR-23', [/Before the analysis, the original is made to run/]],
    'BR-23: the seven kinds of need': ['BR-23', [/\*\*Build\*\*/, /\*\*Data\*\*/, /\*\*Configuration\*\*/, /\*\*Licence\*\*/, /\*\*Machine\*\*/, /\*\*External service\*\*/, /\*\*Install step\*\*/]],
    'BR-23: each need with its source path and who supplies it': ['BR-23', [/source path that shows it/, /by Claude where it can be made/, /by the owner where only the owner has it/]],
    'BR-23: the copy is never a worktree of the original': ['BR-23', [/clone or an export at the recorded commit/, /never a worktree of the original/]],
    'BR-23: the five commands and the smoke check': ['BR-23', [/build, reset, start, smoke check, stop/, /one smoke check/, /reset to the same state/]],
    'BR-24: supplies and secrets outside the target and the original': ['BR-24', [/every secret/, /outside the target project and outside the original/]],
    'BR-24: never committed, never in the port folder, never in an artefact': ['BR-24', [/never committed/, /never copied into the port folder/, /never written into an artefact/, /never its content/]],
    'BR-24: seeded or anonymised data': ['BR-24', [/seeded or anonymised/]],
    'BR-24: production data only on the owner\'s recorded decision': ['BR-24', [/copy of production data is used only on the owner's decision, recorded as an answered question/, /never asks a production system for data/]],
    'BR-24: never a production database or a live external service': ['BR-24', [/never started against a production database or a live external service/, /stand-in/]],
    'BR-25: the analysis and the roadmap go on': ['BR-25', [/`waiting`/, /analysis and the roadmap only read, so they go on/]],
    'BR-25: no item leaves todo before the reference run is green': ['BR-25', [/No roadmap item leaves `todo` before the reference run is green/, /no need `waiting`, the five commands recorded, the smoke check's result recorded/]],
    'BR-25: left out and its deviation': ['BR-25', [/`left out`/, /answered question/, /tested on the port only, under an approved deviation/]],
    'BR-10: the harness does not make the original run': ['BR-10', [/as the reference run starts it/, /does not make the original run/]],
    'BR-13: the reference run cannot go further without the owner': ['BR-13', [/reference run cannot go further without the owner/, /`N-<n>`/]],
    'BR-13: the original still does not run, and is never changed to make it run': ['BR-13', [/still does not build, start or answer/, /never a change in the original to make it run/]],
    'BR-9: the reference run has a cost row': ['BR-9', [/the reference run, the analysis, the roadmap, each item, the close/]],
    'BR-11: the reference run shares the analysis\'s branch': ['BR-11', [/the reference run, the analysis and the roadmap share one branch/]],
    'the artefact and its template': ['`_port/reference-run.md`', [/`\.claude\/templates\/port-reference-run-template\.md`/, /needs/, /five commands/, /smoke check/]],
  };
  for (const [what, [first, terms]] of Object.entries(STATEMENTS)) {
    test(`Porting AC-37: the rule states ${what}`, () => {
      for (const term of terms) assert.match(row(first), term, `${first} does not say ${term}`);
    });
  }

  test('Porting AC-37: the rule has eight phases, the reference run between the set-up and the analysis', () => {
    const phases = rule().split(/\r?\n/).map((line) => /^\| (\d)\. ([^|]+?) \|/.exec(line)).filter(Boolean).map((m) => `${m[1]}. ${m[2]}`);
    assert.deepEqual(phases, ['0. Set up', '1. Reference run', '2. Analyse', '3. Roadmap', '4. Port an item', '5. Parity review', '6. Accept', '7. Close']);
  });

  test('Porting AC-37: the level 2 install with porting puts the reference run template in place, recorded, with the sections of the artefact', () => {
    const kit = kitCopy();
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const rel = '.claude/templates/port-reference-run-template.md';
    assert.ok(existsSync(join(dir, rel)), `${rel} is not installed`);
    assert.equal(record(dir).files[rel], sha(read(dir, rel)), `${rel} is not recorded with its hash`);
    // Kit 3.4.0 (AC-51): the template has the place of the scripts not run yet, between Commands and Proof.
    assert.deepEqual(read(dir, rel).split(/\r?\n/).filter((line) => line.startsWith('## ')), ['## Reference', '## Needs', '## Commands', '## Scripts not run yet', '## Proof', '## Questions', '## Cost']);
    cleanup();
  });
});

// Porting slice 15 ⚠️: `run-reference` makes the original run. Integration: the installer puts the skill in place
// (AC-41). Unit: the skill, the set-up, the other skills, the roadmap template, the rule, the stack guidance and the
// README as texts (AC-41 to AC-43); what the skill does is the owner's human check on the first port.
const RUN_REFERENCE = 'packs/porting/skills/run-reference/SKILL.md';
const textOf = (rel) => readFileSync(join(KIT, rel), 'utf8');
/** The lines of a markdown text under the heading that starts with the given text, up to the next heading of its level or higher. */
const sectionOf = (text, heading) => {
  const lines = text.split(/\r?\n/);
  const start = lines.findIndex((line) => line.startsWith(heading));
  assert.notEqual(start, -1, `no section ${heading}`);
  const level = /^#+/.exec(heading)[0].length;
  const end = lines.findIndex((line, i) => i > start && new RegExp(`^#{1,${level}} `).test(line));
  return lines.slice(start + 1, end === -1 ? undefined : end).join('\n');
};

describe('Porting slice 15: the run-reference skill is installed (AC-41)', () => {
  after(cleanup);

  test('Porting AC-41: the pack declares run-reference; the level 2 install puts it in place, recorded, and a second run reports it same', () => {
    assert.ok(readPack(KIT, 'porting').skills.includes('run-reference'), 'porting does not declare run-reference');
    const kit = kitCopy();
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const rel = '.claude/skills/run-reference/SKILL.md';
    assert.ok(existsSync(join(dir, rel)), `${rel} is not installed`);
    assert.equal(record(dir).files[rel], sha(read(dir, rel)), `${rel} is not recorded with its hash`);
    const again = install(kit, 'apply', dir);
    assert.equal(again.status, 0, again.output);
    assert.equal(rows(again.stdout)[rel], 'same', `${rel} is not same:\n${again.stdout}`);
  });
});

describe('Porting slice 15: the run-reference skill (AC-41)', () => {
  const skill = () => textOf(RUN_REFERENCE);
  const says = (terms, what) => { for (const term of terms) assert.match(skill(), term, `the skill does not say ${what}: ${term}`); };

  test('Porting AC-41: run-reference has its name and a description that says when to use it', () => {
    assert.match(skill(), /^---\r?\nname: run-reference\r?\ndescription: "[^"\n]*\bUse when\b[^"\n]*"\r?\n/);
  });

  test('Porting AC-41: run-reference is phase 1 and writes the reference run from its template', () => {
    says([/Phase 1 of the porting process/, /`_port\/reference-run\.md`/, /`\.claude\/templates\/port-reference-run-template\.md`/], 'phase 1 and its artefact');
  });

  test('Porting AC-41: run-reference checks the reference first and stops on a red one', () => {
    says([/first[^\n]*`node scripts\/port\.mjs check`/i, /reference is red[^\n]*stop/i], 'the reference first');
  });

  test('Porting AC-41: run-reference reads the stack guidance by its first line', () => {
    says([/guideline of role `porting`[^\n]*`<!-- guideline: porting -->`[^\n]*when one is installed/], 'the stack guidance');
  });

  test('Porting AC-41: run-reference lists the needs by the seven kinds, each with its source path and who supplies it', () => {
    says([/\*\*Build\*\*/, /\*\*Data\*\*/, /\*\*Configuration\*\*/, /\*\*Licence\*\*/, /\*\*Machine\*\*/, /\*\*External service\*\*/, /\*\*Install step\*\*/,
      /source path that shows it/i, /`Claude` or `owner`/], 'the needs');
  });

  test('Porting AC-41: run-reference makes the copy in the Pack value Reference run folder, a clone or an export, never a worktree', () => {
    says([/Pack value \*\*Reference run folder\*\*/, /clone or an export at the recorded commit/i, /never a worktree of the original/i], 'the copy');
  });

  test('Porting AC-41: run-reference never writes, builds or installs in the original, and never changes it to make it run', () => {
    says([/never writes?, builds? or installs? anything in the original's folder/i, /never changes? anything of the original to make it run/i], 'the read-only original');
  });

  test('Porting AC-41: run-reference keeps its scripts under the port folder, without a secret', () => {
    says([/scripts under `_port\/reference\/`/, /no secret/i, /reads? a supplied thing from the place its need names/i], 'the scripts');
  });

  test('Porting AC-41: what only the owner can supply is written as waiting with its place, and never asked from a production system', () => {
    says([/only the owner[^\n]*`waiting`[^\n]*place/i, /outside the project and outside the original/i, /never asks? a production system/i, /never its content/i], 'the owner\'s supplies');
  });

  test('Porting AC-41: run-reference builds, starts, runs the smoke check and stops, and records the five commands and the result only when they ran', () => {
    says([/build[^\n]*start[^\n]*smoke check[^\n]*stop/i, /five commands/i, /only (when|after) they ran/i], 'the run and its record');
  });

  test('Porting AC-41: in a job run-reference puts no question in the conversation and names the waiting ids in its final answer', () => {
    says([/recommended answer first/i, /`ZYGGY_JOB`[^\n]*no question in the conversation/i, /final answer names the ids/i], 'BR-8');
  });

  test('Porting AC-41: run again, run-reference keeps every id and takes up what waited', () => {
    says([/run again[^\n]*keeps? every id/i, /takes? up what waited/i], 'the second run');
  });

  test('Porting AC-41: run-reference ends on port.mjs check green and its cost', () => {
    says([/ends? on `node scripts\/port\.mjs check` green/i, /agent cost `pending`/i, /owner time `pending`/i, /Costs row `reference run`/, /`analyse-source`[^\n]*meanwhile/i], 'the end');
  });
});

describe('Porting slice 15: the reference run is the first phase everywhere (AC-42)', () => {
  const says = (text, terms, what) => { for (const term of terms) assert.match(text, term, `${what} does not say ${term}`); };
  const setupBullet = (heading, label) => {
    const found = sectionOf(textOf('.claude/skills/setup/SKILL.md'), `## ${heading}`).split(/\r?\n/).find((line) => line.trimStart().startsWith(`- **${label}`));
    assert.ok(found, `no bullet **${label}** under ${heading}`);
    return found;
  };

  test('Porting AC-42: for a port the setup skill names run-reference as the next step, after the owner\'s first commit, and no longer analyse-source', () => {
    const line = setupBullet('10. Report and hand back', 'For a port');
    says(line, [/`run-reference`/, /after the owner's first commit/], 'the next step of a port');
    assert.doesNotMatch(line, /analyse-source/, 'the next step still names analyse-source');
  });

  test('Porting AC-42: the setup skill\'s empty target says the reference run records how the original runs and P-000 establishes the commands and the reference gate', () => {
    says(setupBullet('7. Establish the Verification Commands', 'Empty target'), [/reference run records how the original (is built and )?runs?/i, /not established yet: item P-000 establishes them/], 'the empty target');
  });

  test('Porting AC-42: analyse-source is phase 2, after run-reference, and a need that waits does not stop it', () => {
    const text = textOf('packs/porting/skills/analyse-source/SKILL.md');
    says(text, [/Phase 2 of the porting process/, /`run-reference` comes first/, /reference run's artefact[^\n]*missing[^\n]*say so/i, /need that waits[^\n]*does not stop/i], 'analyse-source');
    assert.doesNotMatch(text, /Phase 1 of the porting process/, 'analyse-source still says it is phase 1');
  });

  test('Porting AC-42: analyse-source says the original is built and run by the reference run, not by the analysis', () => {
    says(textOf('packs/porting/skills/analyse-source/SKILL.md'), [/built and run[^\n]*reference run/i], 'analyse-source');
  });

  test('Porting AC-42: plan-roadmap is phase 3; the harness is the target\'s skeleton and the first parity test on both and does not start the original', () => {
    const text = textOf('packs/porting/skills/plan-roadmap/SKILL.md');
    says(text, [/Phase 3 of the porting process/, /harness[^\n]*target's skeleton[^\n]*parity test green on both/i, /does not (make the original run|start the original)/i], 'plan-roadmap');
    assert.doesNotMatch(text, /Phase 2 of the porting process/, 'plan-roadmap still says it is phase 2');
    assert.doesNotMatch(text, /`harness`: the original built and started/, 'the harness still starts the original');
  });

  test('Porting AC-42: plan-roadmap carries the reference run\'s cost into the roadmap', () => {
    says(textOf('packs/porting/skills/plan-roadmap/SKILL.md'), [/Costs row `reference run`[^\n]*`_port\/reference-run\.md`/], 'plan-roadmap');
  });

  test('Porting AC-42: the roadmap template\'s Costs holds the row reference run, first, and the harness row says what it is', () => {
    const template = textOf('packs/porting/templates/port-roadmap-template.md');
    const phases = sectionOf(template, '## Costs').split(/\r?\n/).filter((line) => /^\| [a-z]/.test(line)).map((line) => line.split('|')[1].trim());
    assert.deepEqual(phases, ['reference run', 'analyse', 'roadmap', 'close']);
    const harness = template.split(/\r?\n/).find((line) => line.startsWith('| P-000 |'));
    assert.match(harness, /target's skeleton[^|]*parity test[^|]*both/i, 'the harness row');
  });

  test('Porting AC-42: the rule\'s phase 1 names run-reference as its skill', () => {
    const row = textOf('packs/porting/rules/porting.md').split(/\r?\n/).find((line) => line.startsWith('| 1. Reference run |'));
    assert.match(row.split('|')[3], /`run-reference`/, 'the phase does not name its skill');
    assert.doesNotMatch(row, /until its skill exists/, 'the phase still waits for its skill');
  });

  // Slice 11: the hand procedure moved from the rule to the port-item skill.
  test('Porting AC-42: the item procedure (port-item) runs the reference gate on the original as the reference run starts it', () => {
    says(textOf('packs/porting/skills/port-item/SKILL.md'), [/as the reference run starts it \(its Reset and Start commands\)[^\n]*`node \.claude\/hooks\/verify\.mjs --reference/], 'the item procedure');
  });

  test('Porting AC-42: the README\'s phase table holds the eight phases, the reference run first with its skill and artefact', () => {
    const table = sectionOf(textOf('README.md'), '#### The porting process (porting)');
    const phases = table.split(/\r?\n/).map((line) => /^\| (\d)\. ([^|]+?) \|/.exec(line)).filter(Boolean).map((m) => `${m[1]}. ${m[2]}`);
    assert.deepEqual(phases, ['0. Set up', '1. Reference run', '2. Analyse', '3. Roadmap', '4. Port an item', '5. Parity review', '6. Accept', '7. Close']);
    says(table.split(/\r?\n/).find((line) => line.startsWith('| 1. Reference run |')), [/`run-reference`/, /`_port\/reference-run\.md`/, /`_port\/reference\/`/], 'the README\'s reference run row');
  });
});

describe('Porting slice 15: the .NET guidance says what the original needs to run (AC-43)', () => {
  const rule = () => textOf(DOTNET_RULE);
  const KINDS = ['Build', 'Data', 'Configuration', 'Licence', 'Machine', 'External service', 'Install step'];

  test('Porting AC-43: the porting-dotnet rule has a row per kind of need, each saying what to look for and how it is made available', () => {
    const table = sectionOf(rule(), '## What the original needs to run').split(/\r?\n/).filter((line) => line.startsWith('| '));
    assert.deepEqual(table[0].split('|').slice(1, -1).map((cell) => cell.trim()), ['Kind', 'What to look for', 'How it is made available']);
    const kinds = table.slice(1).map((line) => line.split('|').slice(1, -1).map((cell) => cell.trim()));
    assert.deepEqual(kinds.map((cells) => cells[0]), KINDS.map((kind) => `**${kind}**`));
    for (const [kind, look, made] of kinds) {
      assert.ok(look.length > 20, `${kind}: nothing to look for`);
      assert.ok(made.length > 20, `${kind}: nothing on how it is made available`);
    }
  });

  test('Porting AC-43: the porting-dotnet rule names what a .NET Framework 4.x application needs to run', () => {
    const section = sectionOf(rule(), '## What the original needs to run');
    for (const term of [/MSBuild/, /packages\.config/, /HintPath/, /LocalDB/, /migrations/i, /connectionStrings/, /appSettings/, /licenses\.licx/, /IIS Express/, /certificate/i, /stand-in/i, /never a production/i]) {
      assert.match(section, term, `the section does not say ${term}`);
    }
  });

  test('Porting AC-43: the harness section builds on the reference run\'s commands and no longer starts the original itself', () => {
    const harness = sectionOf(rule(), '## The parity harness');
    assert.match(harness, /reference run's (Build, Reset, Start|commands)/i, 'the harness does not build on the reference run');
    assert.doesNotMatch(harness, /original is built and started/i, 'the harness still starts the original itself');
  });

  test('Porting AC-43: the porting-dotnet pack\'s description names what the original needs to run', () => {
    assert.match(readPack(KIT, 'porting-dotnet').description, /what the original needs to run/);
  });

  test('Porting AC-43: no text of the porting pack names a stack, the new skill and template included', () => {
    const sources = packSources(KIT, 'porting');
    for (const rel of [RUN_REFERENCE, 'packs/porting/templates/port-reference-run-template.md']) {
      assert.ok(sources.some((source) => source.rel === rel), `${rel} is not a source of the porting pack`);
    }
    for (const source of sources) assert.deepEqual(stackHits(source.text), [], `${source.rel} names a stack`);
  });
});

// Porting slice 16: the flows of the walk-through, checked. Integration: the installed `scripts/port.mjs check` on the
// fixture's port note of P-001 with its two flows, on the same note with the None line, and on one planted fault of Flows
// each; the installer puts the note template with Flows and the Walk-through line in place (AC-44). Unit: the porting
// rule, the stack guidance, the set-up skill, the Project settings template and the README as texts (AC-45).
const FLOWS_TABLE = /\| # \| Flow \| Outcome \|\r?\n\|---\|---\|---\|\r?\n(?:\|.*\r?\n)+/;
const NONE_LINE = '- **None**: tickets are stored and read back by a job; no page shows them\n';
/** Sets one cell of a flow's row: at 0 the Flow (its steps), at 1 the Outcome. */
const flowCell = (id, at, value) => (t) => t.replace(new RegExp(`^(\\| ${id} \\|)(.*)$`, 'm'), (whole, start, rest) => {
  const values = rest.split('|').slice(0, -1);
  values[at] = value === '' ? ' ' : ` ${value} `;
  return `${start}${values.join('|')}|`;
});
const literal = (text) => new RegExp(text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'));

describe('Porting slice 16: the port note\'s flows are checked (AC-44)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-44: the port note with two flows is green', () => {
    const { dir } = portTarget(kit);
    const flows = sectionOf(read(dir, NOTE), '## Flows');
    assert.deepEqual([...flows.matchAll(/^\| (W-\d+) \|/gm)].map((m) => m[1]), ['W-1', 'W-2'], 'the fixture\'s note has not two flows');
    checkGreen(dir, 'the note with two flows');
  });

  test('Porting AC-44: the same note with the None line and its reason in the place of the table is green', () => {
    const { dir } = portTarget(kit);
    edit(dir, NOTE, (t) => t.replace(FLOWS_TABLE, NONE_LINE));
    assert.doesNotMatch(read(dir, NOTE), /^\| W-1 \|/m, 'the table is still there');
    checkGreen(dir, 'the note with the None line');
  });

  const FLOW_FAULTS = [
    ['the Flows section missing', (t) => t.replace(/## Flows\r?\n[\s\S]*?(?=## Deviations)/, ''), /section ## Flows is missing/],
    ['neither a flow nor the None line', (t) => t.replace(FLOWS_TABLE, ''), /Flows: neither a flow nor the None line/],
    ['a table without a row and no None line', (t) => t.replace(FLOWS_TABLE, '| # | Flow | Outcome |\n|---|---|---|\n'), /Flows: neither a flow nor the None line/],
    ['both flows and the None line', (t) => t.replace(FLOWS_TABLE, (table) => `${table}\n${NONE_LINE}`), /Flows: both flows and the None line/],
    ['a flow without an id', (t) => t.replace(/^\| W-1 \|/m, '|  |'), literal('Flows: row 1 has no id W-<n>')],
    ['a flow whose id is not W-<n>', (t) => t.replace(/^\| W-1 \|/m, '| F-1 |'), literal('Flows: row 1 has no id W-<n>')],
    ['an id used twice', (t) => t.replace(/^\| W-2 \|/m, '| W-1 |'), /Flows: W-1 is used twice/],
    ['a flow without steps', flowCell('W-2', 0, ''), /Flows: row 2 has no steps/],
    ['a flow without an outcome', flowCell('W-2', 1, ''), /Flows: row 2 has no outcome/],
    ['a None line without a reason', (t) => t.replace(FLOWS_TABLE, '- **None**:\n'), /Flows: the None line has no reason/],
    ['a None line whose reason is the template\'s placeholder', (t) => t.replace(FLOWS_TABLE, '- **None**: <why no behaviour of the item is seen in a browser>\n'), /Flows: the None line has no reason/],
    ['a Flows table with other columns', (t) => t.replace('| # | Flow | Outcome |', '| # | Outcome |'), literal('Flows: the table\'s header is not | # | Flow | Outcome |')],
  ];
  for (const [what, change, fault] of FLOW_FAULTS) {
    test(`Porting AC-44: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      const unchanged = read(dir, NOTE);
      edit(dir, NOTE, change);
      assert.notEqual(read(dir, NOTE), unchanged, `${what}: the planted fault changed nothing`);
      assertRed(dir, NOTE, fault);
    });
  }

  test('Porting AC-44: the level 2 install with porting puts the note template with the Flows section and the Walk-through line in place, recorded', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const rel = '.claude/templates/port-note-template.md';
    const text = read(dir, rel);
    assert.equal(record(dir).files[rel], sha(text), `${rel} is not recorded with its hash`);
    assert.deepEqual(text.split(/\r?\n/).filter((line) => line.startsWith('## ')),
      // Kit 3.28.0 (PortLessons BR-48): the Tests section after Behaviour.
      ['## Item', '## Source paths', '## Target paths', '## Behaviour', '## Tests', '## Flows', '## Walk findings', '## Deviations', '## Proof', '## Review', '## Questions', '## Cost', '## Lessons for the pack']);
    const flows = sectionOf(text, '## Flows');
    assert.match(flows, /^\| # \| Flow \| Outcome \|$/m, 'Flows has no table with the columns #, Flow, Outcome');
    assert.match(flows, /^\| W-1 \|/m, 'the table has no row W-1');
    assert.match(flows, /- \*\*None\*\*: <[^>]+>/, 'Flows does not offer the None line as the alternative');
    assert.match(sectionOf(text, '## Review'), /^- \*\*Walk-through\*\*: <n> flows EQUIVALENT, <YYYY-MM-DD>/m, 'Review has no Walk-through line');
  });
});

describe('Porting slice 16: the walk-through is stated (AC-45)', () => {
  const rule = () => textOf('packs/porting/rules/porting.md');
  const row = (first) => {
    const found = rule().split(/\r?\n/).filter((line) => line.startsWith(`| ${first} |`));
    assert.equal(found.length, 1, `the rule has ${found.length} rows for ${first}`);
    return found[0];
  };
  const STATEMENTS = {
    'BR-28: what a flow is': ['BR-28', [/A flow is what a user does in a browser to use a behaviour of the item, from the page it starts on to its outcome/]],
    'BR-28: who writes the flows': ['BR-28', [/session that ports the item writes the item's flows into its note/]],
    'BR-28: an item without a flow says why': ['BR-28', [/has none, and its note says why/]],
    'BR-28: its parity tests are then the comparison': ['BR-28', [/parity tests at the entry point are its end-to-end comparison/]],
    'BR-28: the walk-through after the item gate and the mutation check': ['BR-28', [/after the item gate and the mutation check are green/]],
    'BR-28: by the reviewer, never the porting session': ['BR-28', [/the parity reviewer, never the session that ported the item/]],
    'BR-28: the original started as the reference run says': ['BR-28', [/starts the original \(the reference run's Reset and Start\)/]],
    'BR-28: the port started as the Project settings say': ['BR-28', [/the port \(the Project settings' \*\*Human check\*\*\)/]],
    'BR-28: with the Project settings\' browser tool': ['BR-28', [/browser tool the Project settings name \(\*\*Browser tool\*\*\)/]],
    'BR-28: the original first, then the port': ['BR-28', [/every flow on the original first and then on the port/]],
    'BR-28: the same steps': ['BR-28', [/the same steps can be taken/]],
    'BR-28: the same data': ['BR-28', [/the same data is shown/]],
    'BR-28: the same validation and message': ['BR-28', [/the same validation refuses the same input with a message that says the same/]],
    'BR-28: the same navigation': ['BR-28', [/the same navigation follows/]],
    'BR-28: the same state left behind': ['BR-28', [/the same state is left behind/]],
    'BR-28: never pixel by pixel': ['BR-28', [/never compares pixel by pixel/]],
    'BR-28: layout, styling and markup are no difference': ['BR-28', [/layout, styling, markup and the look of a control are not differences/]],
    'BR-28: an approved deviation is no difference': ['BR-28', [/difference that carries an approved deviation is none/]],
    'BR-28: a behaviour a user sees without a flow is a difference': ['BR-28', [/behaviour a user sees that no flow of the note covers is a difference/]],
    'BR-28: PARITY needs every flow walked on both': ['BR-28', [/PARITY needs every flow walked on both and equivalent/]],
    'BR-28: the browser tool is always allowed': ['BR-28', [/browser tool is always allowed/, /a job that ports items is given it/]],
    'BR-28: without the browser, the comparison through both code bases': ['BR-28', [/follows each step of the flow through the original's code and through the port's/]],
    'BR-28: without the browser, the parity tests': ['BR-28', [/checks that a parity test at the entry point pins each step that one can pin/]],
    'BR-28: NOT WALKED and never PARITY': ['BR-28', [/Reading never stands in for the walk/, /the verdict is NOT WALKED/]],
    'BR-28: the item stays ported': ['BR-28', [/the item stays `ported`/]],
    'BR-28: the stop that asks the owner for a manual validation': ['BR-28', [/stops and asks the owner for a manual validation/]],
    'BR-28: the owner\'s Walk-through line': ['BR-28', [/writes the Walk-through line, marked as the owner's/]],
    'BR-28: no new item until then': ['BR-28', [/Until then no new item is started/]],
    'BR-4: the note complete with its flows, PARITY with every flow walked': ['BR-4', [/port note is complete, its flows included/, /every flow walked and equivalent/]],
    'BR-10: the port\'s start recorded': ['BR-10', [/\*\*Human check\*\*/, /both applications can be walked/]],
    'BR-13: the stop when the walk-through cannot be carried out': ['BR-13', [/walk-through cannot be carried out/, /no new item is started/, /manual validation of the item's flows/]],
    'phase 5 with the walk-through': ['5. Parity review', [/walks each flow a user sees in a browser on the original and on the port/, /two lines in the note/]],
    'the comparison table\'s Review row': ['Review', [/in a browser against the original as it runs/]],
    'the comparison table\'s Browser row': ['Browser', [/walk-through of both applications, per item that has something to see/]],
    'the note artefact holds the flows': ['`_port/items/<id>/note.md`', [/its flows/]],
  };
  for (const [what, [first, terms]] of Object.entries(STATEMENTS)) {
    test(`Porting AC-45: the rule states ${what}`, () => {
      for (const term of terms) assert.match(row(first), term, `${first} does not say ${term}`);
    });
  }

  // Slice 11: the hand procedure moved from the rule to the port-item skill.
  const byHand = () => textOf('packs/porting/skills/port-item/SKILL.md');
  test('Porting AC-45: the item procedure (port-item) writes the item\'s flows into the note, or why it has none', () => {
    assert.match(byHand(), /write the item's flows into the note/i);
    assert.match(byHand(), /why it has none/);
  });

  // Slice 12: the reviewer exists and walks the flows; the owner walks them only for the manual validation (AC-31).
  test('Porting AC-45: the item procedure (port-item) says that the walk-through is the parity reviewer\'s', () => {
    assert.match(byHand(), /the walk-through is the parity reviewer's/i);
  });

  const dotnet = () => sectionOf(textOf(DOTNET_RULE), '## The walk-through');
  const WHAT_A_USER_SEES = { views: /views/, forms: /forms/, 'client script': /client script/, redirects: /redirects/, 'validation messages': /validation messages/ };
  for (const [what, term] of Object.entries(WHAT_A_USER_SEES)) {
    test(`Porting AC-45: the porting-dotnet rule names ${what} as what a user sees in a browser`, () => assert.match(dotnet(), term));
  }

  test('Porting AC-45: the porting-dotnet rule starts the original for the walk-through on the reference run\'s commands', () => {
    assert.match(dotnet(), /reference run's Reset and Start/);
  });

  test('Porting AC-45: the porting-dotnet rule starts the port for the walk-through by the Human check, side by side with the original', () => {
    assert.match(dotnet(), /\*\*Human check\*\*/);
    assert.match(dotnet(), /side by side/);
  });

  const setup = () => textOf('.claude/skills/setup/SKILL.md');
  const portHumanCheck = () => {
    const found = sectionOf(setup(), '## 5. Ask what the project cannot tell you').split(/\r?\n/).find((line) => line.trimStart().startsWith('- **Human check and browser tool, for a port**'));
    assert.ok(found, 'no bullet **Human check and browser tool, for a port** under step 5');
    return found;
  };

  test('Porting AC-45: for a port the setup skill records the Human check as not established yet until P-000', () => {
    assert.match(portHumanCheck(), /\*\*Human check\*\* is "not established yet: item P-000 establishes it"/);
  });

  test('Porting AC-45: for a port the setup skill always records a browser tool, never none, for the walk-through', () => {
    assert.match(portHumanCheck(), /\*\*Browser tool\*\* is always recorded, never none/);
    assert.match(portHumanCheck(), /walk-through/);
  });

  test('Porting AC-45: for a port the setup skill adds the browser tool to permissions.allow of the project\'s settings', () => {
    assert.match(portHumanCheck(), /`permissions\.allow` of the project's `\.claude\/settings\.json`/);
    assert.match(sectionOf(setup(), '## 8. Write the project settings'), /browser tool[^.]*`permissions\.allow`/i);
  });

  test('Porting AC-45: for a port the setup skill says a job that ports items must be given the browser tool', () => {
    assert.match(portHumanCheck(), /a job that ports items must be given it/);
  });

  test('Porting AC-45: the Project settings\' Browser tool line names the port\'s walk-through next to the human check', () => {
    const line = textOf('.claude/templates/project-settings.md').split(/\r?\n/).find((l) => l.startsWith('- **Browser tool**'));
    assert.ok(line, 'no Browser tool line');
    assert.match(line, /human check/);
    assert.match(line, /walk-through/);
    assert.match(line, /for a port never none/);
  });

  test('Porting AC-45: the README\'s porting process has the walk-through in phase 5 and the note\'s Flows', () => {
    const readme = sectionOf(textOf('README.md'), '#### The porting process (porting)');
    const phase5 = readme.split(/\r?\n/).find((line) => line.startsWith('| 5. Parity review |'));
    assert.ok(phase5, 'no phase 5 row');
    assert.match(phase5, /walks each flow/);
    assert.match(readme, /\*\*Flows\*\*/);
  });

  test('Porting AC-45: no text of the porting pack names a browser tool or a stack', () => {
    for (const source of packSources(KIT, 'porting')) assert.deepEqual(stackHits(source.text), [], `${source.rel} names a stack or a browser tool`);
  });
});

// Porting slice 11: port one item with `port-item`. Integration: the installer puts the skill in place (AC-29).
// Unit: the skill, the porting rule and the testing guideline as texts, one assertion per statement (AC-29); what the
// skill does is the owner's human check on the first port.
const PORT_ITEM = 'packs/porting/skills/port-item/SKILL.md';
const TESTING_GUIDELINE = 'packs/dotnet-shared/rules/testing-for-agents.md';

describe('Porting slice 11: the port-item skill is installed (AC-29)', () => {
  after(cleanup);

  test('Porting AC-29: the pack declares port-item; the level 2 install puts it in place, recorded, and a second run reports it same', () => {
    assert.ok(readPack(KIT, 'porting').skills.includes('port-item'), 'porting does not declare port-item');
    const kit = kitCopy();
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const rel = '.claude/skills/port-item/SKILL.md';
    assert.ok(existsSync(join(dir, rel)), `${rel} is not installed`);
    assert.equal(record(dir).files[rel], sha(read(dir, rel)), `${rel} is not recorded with its hash`);
    const again = install(kit, 'apply', dir);
    assert.equal(again.status, 0, again.output);
    assert.equal(rows(again.stdout)[rel], 'same', `${rel} is not same:\n${again.stdout}`);
  });
});

describe('Porting slice 11: the port-item skill (AC-29)', () => {
  const skill = () => (existsSync(join(KIT, PORT_ITEM)) ? textOf(PORT_ITEM) : '');
  const says = (terms, what) => { for (const term of terms) assert.match(skill(), term, `the skill does not say ${what}: ${term}`); };
  /** Each term found in the text, after the one before it. */
  const inOrder = (text, terms, what) => {
    let from = 0;
    for (const term of terms) {
      const at = text.slice(from).search(term);
      assert.notEqual(at, -1, `${what}: ${term} is missing or out of order`);
      from += at + 1;
    }
  };

  test('Porting AC-29: port-item has its name and a description that says when to use it', () => {
    assert.match(skill(), /^---\r?\nname: port-item\r?\ndescription: "[^"\n]*\bUse when\b[^"\n]*"\r?\n/);
  });

  test('Porting AC-29: port-item is phase 4 and writes the item\'s note from its template', () => {
    says([/Phase 4 of the porting process/, /`_port\/items\/<id>\/note\.md`/, /`\.claude\/templates\/port-note-template\.md`/], 'phase 4 and its note');
  });

  test('Porting AC-29: port-item takes the item port.mjs next names, or a given one that is free', () => {
    says([/item `node scripts\/port\.mjs next` names/, /a given one that is free/i], 'which item');
  });

  test('Porting AC-29: port-item does not start when the reference run is not green (BR-25)', () => {
    says([/reference run is not green[^\n]*(do not start|does not start)/i, /BR-25/], 'the reference run first');
  });

  test('Porting AC-29: port-item creates the item\'s branch (BR-11)', () => {
    says([/item's branch[^\n]*Pack value \*\*Port branch\*\*/, /BR-11/], 'the branch');
  });

  test('Porting AC-29: port-item reads the stack guidance and follows the testing guideline\'s rules', () => {
    says([/guideline of role `porting`[^\n]*`<!-- guideline: porting -->`[^\n]*when one is installed/, /testing guideline[^\n]*`<!-- guideline: testing -->`/], 'the guidelines');
  });

  test('Porting AC-29: port-item follows BR-4 in its order: green on the original, red on the port, green on the port, the mutation check, the note complete', () => {
    inOrder(skill(), [/`node \.claude\/hooks\/verify\.mjs --reference/, /seen red on the port/i, /`node \.claude\/hooks\/verify\.mjs --slice/, /mutation check/i, /note is complete/i], 'the BR-4 order');
  });

  test('Porting AC-29: port-item puts the mutation evidence in the item\'s folder', () => {
    says([/`_port\/items\/<id>\/mutation-<id>\.md`/], 'the mutation evidence');
  });

  test('Porting AC-29: port-item says BR-5: the same assertion on both, a difference only under an approved deviation, never weakened or skipped', () => {
    says([/asserts? the same on both code bases/i, /approved deviation \(`DEV-<n>`\)/, /never (resolved by )?[^\n]*weaken[^\n]*skip/i, /BR-5/], 'BR-5');
  });

  test('Porting AC-29: port-item never changes the original', () => {
    says([/never changes? anything (in|of) the original/i], 'the read-only original');
  });

  test('Porting AC-29: port-item names the port note\'s sections', () => {
    for (const section of ['Item', 'Source paths', 'Target paths', 'Behaviour', 'Flows', 'Deviations', 'Proof', 'Review', 'Questions', 'Cost', 'Lessons for the pack']) {
      assert.match(skill(), new RegExp(`\\*\\*${section}\\*\\*`), `the skill does not name the note's section ${section}`);
    }
  });

  test('Porting AC-29: port-item writes the item\'s flows into the note, or the reason it has none (BR-28)', () => {
    says([/writes? the item's flows into the note/i, /`W-<n>`/, /None line[^\n]*why/i, /BR-28/], 'the flows');
  });

  test('Porting AC-29: port-item does not walk the flows itself as proof', () => {
    says([/(do not|never) walk (them|the flows) yourself as proof/i], 'that it does not walk the flows');
  });

  test('Porting AC-29: port-item sets the state from the proof, never beyond ported by itself', () => {
    says([/state from the proof/i, /never beyond `ported`/i, /never ahead of its proof/i], 'the state');
  });

  // Slice 12: the reviewer exists; the review and the walk-through wait only when it cannot be started or answers NOT WALKED (AC-31).
  test('Porting AC-29: port-item names the parity review and the walk-through as waiting', () => {
    says([/parity review and the walk-through[^\n]*wait/i], 'what waits');
  });

  test('Porting AC-29: port-item reopens an accepted item with a parity test first', () => {
    says([/accepted[^\n]*back to `in progress`[^\n]*parity test[^\n]*first/i], 'the reopened item');
  });

  test('Porting AC-29: in a job port-item puts no question in the conversation and names the waiting ids in its final answer (BR-8)', () => {
    says([/recommended answer first/i, /`ZYGGY_JOB`[^\n]*no question in the conversation/i, /final answer names the ids/i, /BR-8/], 'BR-8');
  });

  test('Porting AC-29: port-item records the cost: start, end, elapsed, agent cost and owner time pending (BR-9)', () => {
    says([/start time/i, /end time/i, /Elapsed/, /agent cost `pending`/i, /owner time `pending`/i, /BR-9/], 'the cost');
  });

  test('Porting AC-29: port-item checks the note with port.mjs check and shows the cost with port.mjs cost', () => {
    says([/note[^\n]*`node scripts\/port\.mjs check`[^\n]*green/i, /`node scripts\/port\.mjs cost`[^\n]*pending/i], 'the checks');
  });

  test('Porting AC-29: port-item runs the reference gate on the original as the reference run starts it', () => {
    says([/as the reference run starts it \(its Reset and Start commands\)[^\n]*`node \.claude\/hooks\/verify\.mjs --reference/], 'the reference gate on the original');
  });

  test('Porting AC-29: port-item ends with the record: each behaviour with its test, each flow, both gate lines, the score line, what waits for the owner', () => {
    const record = sectionOf(skill(), '## 7. The record');
    for (const term of [/each behaviour with its parity test/i, /each flow/i, /reference gate's last line/i, /item gate's last line/i, /score line/i, /what waits for the owner/i]) {
      assert.match(record, term, `the record does not hold ${term}`);
    }
  });

  test('Porting AC-29: no text of port-item names a stack or a browser tool', () => {
    assert.ok(skill(), 'no port-item skill');
    assert.deepEqual(stackHits(skill()), []);
  });
});

describe('Porting slice 11: the item procedure moves from the rule to port-item (AC-29)', () => {
  const rule = () => textOf('packs/porting/rules/porting.md');

  test('Porting AC-29: the rule no longer carries the hand procedure and names port-item for phase 4', () => {
    assert.doesNotMatch(rule(), /^## Porting an item by hand/m, 'the rule still carries the hand procedure');
    const row = rule().split(/\r?\n/).find((line) => line.startsWith('| 4. Port an item |'));
    assert.match(row.split('|')[3], /`port-item`/, 'phase 4 does not name its skill');
    assert.doesNotMatch(row, /until it exists/, 'phase 4 still waits for its skill');
    assert.doesNotMatch(rule(), /by hand from this rule/, 'the rule still ports an item by hand');
  });

  test('Porting AC-29: the rule keeps BR-4', () => {
    assert.match(rule(), /^\| BR-4 \| An item is `ported` when: its parity tests were green on the original \(reference gate\)/m);
  });
});

describe('Porting slice 11: the testing guideline names a roadmap item next to a slice (AC-29)', () => {
  const guideline = () => textOf(TESTING_GUIDELINE);
  const lineOf = (pattern) => guideline().split(/\r?\n/).find((line) => pattern.test(line)) ?? '';

  test('Porting AC-29: the guideline says the unit of work is a slice or a roadmap item, and the build\'s skill build-slice or the port\'s', () => {
    assert.match(guideline(), /unit of work is a slice of a spec or, in a port, a roadmap item/);
    assert.match(guideline(), /`build-slice` or the port's `port-item`/);
  });

  test('Porting AC-29: the guideline\'s opening names the builder of a roadmap item next to the builder of a slice', () => {
    assert.match(lineOf(/^Applies whenever an AI agent/), /the builder of a slice or of a roadmap item/);
  });

  test('Porting AC-29: the order\'s first step names the item\'s parity tests next to the slice test', () => {
    assert.match(lineOf(/^1\. \*\*The slice test first/), /roadmap item[^\n]*parity tests/i);
  });

  test('Porting AC-29: T-10 names the item gate next to the slice gate', () => {
    assert.match(lineOf(/^\| T-10 \|/), /for a roadmap item, the item gate/i);
  });

  test('Porting AC-29: T-11 names the item\'s record and its mutation evidence next to the slice\'s', () => {
    assert.match(lineOf(/^\| T-11 \|/), /roadmap item[^\n]*`_port\/items\/<id>\/mutation-<id>\.md`/);
  });

  test('Porting AC-29: T-13 names the roadmap item next to the slice', () => {
    assert.match(lineOf(/^\| T-13 \|/), /per slice or roadmap item/i);
  });

  test('Porting AC-29: the guideline still holds T-1 to T-13 and R-1 to R-7, each once', () => {
    for (const id of [...Array.from({ length: 13 }, (_, i) => `T-${i + 1}`), ...Array.from({ length: 7 }, (_, i) => `R-${i + 1}`)]) {
      assert.equal(guideline().split(/\r?\n/).filter((line) => line.startsWith(`| ${id} |`)).length, 1, `${id} is not stated exactly once`);
    }
  });
});

// Porting slice 12 ⚠️: the parity reviewer (kit 3.2.0). Integration: the installed guard fed the reviewer's tool calls
// (AC-30); the installed `scripts/port.mjs check` and `next` on the note of a reviewed item, tests/fixtures/port-target/
// review/reviewed/, and on one planted fault each (AC-32). Unit: the agent's and port-item's texts, as the kit tests its
// other review agents (AC-31), and the kit's version texts (AC-32).
const REVIEWER = 'packs/porting/agents/parity-reviewer.md';
const REVIEWER_TARGET = '.claude/agents/parity-reviewer.md';
const REVIEWER_REPORT = 'artifacts/P-001-parity-report.md';
// Slice 13 moves the kit to 3.3.0 (AC-35), the fix pass to 3.3.1, the correction pass to 3.3.2, slice 17 to 3.4.0, slice 18 to 3.5.0, its correction pass to 3.5.1, slice 19 to 3.6.0, its correction pass to 3.6.1, round 4 to 3.7.0: the two tests that read the kit's version read the current one; the 3.2.0 entry stays.
const KIT_VERSION = KIT_NOW;
/** Sets the Review line of the given label, or takes it away (null). */
const reviewLine = (label, value) => (t) => t.replace(new RegExp(`^- \\*\\*${label}\\*\\*:.*(\\r?\\n)`, 'm'), value === null ? '' : `- **${label}**: ${value}$1`);
const OWNERS_LINE = '2 flows EQUIVALENT, 2026-12-21, by the owner';

describe('Porting slice 12: the parity reviewer writes only its report (AC-30)', () => {
  let kit;
  let orig;
  let feature;
  let main;
  before(() => {
    kit = kitCopy();
    orig = original();
    feature = guardedProject(kit, { readOnlyDirs: [orig] });
    main = guardedProject(kit, { readOnlyDirs: [orig], branch: 'main' });
  });
  after(cleanup);

  const AGENT = 'parity-reviewer';
  const passes = (run, what) => {
    assert.equal(run.status, 0, `${what} is refused: ${run.stderr}`);
    assert.equal(run.decision, null, `${what} is put to the user: ${run.reason}`);
  };
  const refused = (run, what, message) => {
    assert.equal(run.status, 2, `${what} is not refused: ${run.stdout}${run.stderr}`);
    assert.match(reasonOf(run.stderr), message, `${what}: not the expected refusal: ${run.stderr}`);
  };
  const REPORT_ONLY = /the parity-reviewer agent changes no file: the only file it writes is its report/;

  test('Porting AC-30: the level 2 install with porting puts the parity-reviewer agent in place, recorded, and a second run reports it same', () => {
    assert.ok(readPack(KIT, 'porting').agents.includes('parity-reviewer'), 'porting does not declare parity-reviewer');
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    assert.ok(existsSync(join(dir, REVIEWER_TARGET)), `${REVIEWER_TARGET} is not installed`);
    assert.equal(record(dir).files[REVIEWER_TARGET], sha(read(dir, REVIEWER_TARGET)), `${REVIEWER_TARGET} is not recorded with its hash`);
    const again = install(kit, 'apply', dir);
    assert.equal(again.status, 0, again.output);
    assert.equal(rows(again.stdout)[REVIEWER_TARGET], 'same', `${REVIEWER_TARGET} is not same:\n${again.stdout}`);
  });

  test('Porting AC-30: its report artifacts/P-001-parity-report.md passes on a feature and a protected branch, attended and in a job', () => {
    for (const [branch, dir] of [['feature/x', feature], ['main', main]]) {
      for (const job of [false, true]) {
        for (const tool of ['Write', 'Edit']) passes(guardRun(dir, call(tool, join(dir, REVIEWER_REPORT), AGENT), { job }), `${tool} of its report on ${branch} (job: ${job})`);
        passes(guardRun(dir, call('Write', REVIEWER_REPORT, AGENT), { job }), `its report as a relative path on ${branch} (job: ${job})`);
      }
    }
  });

  test('Porting AC-30: a write to a source file, the roadmap, a port note or another file under artifacts/ is refused, on both branches, attended and in a job', () => {
    for (const [branch, dir] of [['feature/x', feature], ['main', main]]) {
      for (const rel of ['src/Tickets/TicketStore.src', 'tests/Tickets/TicketStoreTests.src', '_port/roadmap.md', '_port/items/P-001/note.md', '_port/deviations.md', 'artifacts/P-001-notes.md', 'artifacts/P-001-parity-report.txt', 'CLAUDE.md']) {
        for (const job of [false, true]) {
          for (const tool of ['Write', 'Edit', 'NotebookEdit']) refused(guardRun(dir, call(tool, join(dir, rel), AGENT), { job }), `${tool} of ${rel} on ${branch} (job: ${job})`, REPORT_ONLY);
        }
      }
    }
  });

  test('Porting AC-30: a write to a file in the original is refused as read-only, its report name included', () => {
    for (const job of [false, true]) {
      for (const path of [join(orig, 'src', 'App.cs'), join(orig, REVIEWER_REPORT)]) refused(guardRun(feature, call('Write', path, AGENT), { job }), `a write in the original: ${path} (job: ${job})`, READ_ONLY);
    }
  });

  test('Porting AC-30: a git command that changes files, history or branches is refused, attended and in a job; a reading one passes', () => {
    for (const command of ['git commit -m x', 'git push', 'git add -A', 'git reset --hard', 'git checkout -- src', 'git switch -c port/x', 'git stash', 'git restore src', 'git clean -fd', 'git merge main', 'git rebase main', 'git rm src/x', 'git tag v1']) {
      for (const job of [false, true]) refused(guardRun(feature, { ...shell(command), agent_type: AGENT }, { job }), `${command} (job: ${job})`, /the parity-reviewer agent reviews and does not run "git /);
    }
    for (const command of ['git diff main', 'git log --oneline', 'git status', 'git show HEAD']) passes(guardRun(feature, { ...shell(command), agent_type: AGENT }), command);
  });

  test('Porting AC-30: the agent type as Claude Code sends it from a plugin (pack:agent) is the reviewer too', () => {
    refused(guardRun(feature, call('Write', join(feature, '_port/roadmap.md'), 'porting:parity-reviewer')), 'a plugin-qualified agent type', REPORT_ONLY);
    passes(guardRun(feature, call('Write', join(feature, REVIEWER_REPORT), 'porting:parity-reviewer')), 'its report from a plugin-qualified agent type');
  });
});

describe('Porting slice 12: a reviewed item needs the reviewer\'s verdict and the walk-through (AC-32)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const reviewed = (state = 'reviewed') => {
    const { dir } = portTarget(kit, { review: 'reviewed' });
    edit(dir, ROADMAP, item('P-001', 'State', state));
    return dir;
  };

  for (const state of ['reviewed', 'accepted']) {
    test(`Porting AC-32: a ${state} item with the Verdict line PARITY and the Walk-through line for its two flows is green`, () => {
      const dir = reviewed(state);
      assert.match(read(dir, NOTE), /^- \*\*Verdict\*\*: PARITY, /m, 'the fixture has no PARITY line');
      checkGreen(dir, `a ${state} item with PARITY and its walk-through`);
    });
  }

  test('Porting AC-32: the ported item of the fixture needs no Verdict line yet', () => {
    const { dir } = portTarget(kit);
    assert.match(sectionOf(read(dir, NOTE), '## Review'), /^\s*$/, 'the ported item\'s Review is not empty');
    checkGreen(dir, 'a ported item with an empty Review section');
  });

  const VERDICT_FAULTS = [
    ['an empty Review section', then(reviewLine('Verdict', null), reviewLine('Walk-through', null))],
    ['a Review section with the Walk-through line only', reviewLine('Verdict', null)],
    ['a Verdict line with DIFFERENCES', reviewLine('Verdict', 'DIFFERENCES (2), 2026-12-20, artifacts/P-001-parity-report.md')],
    ['a Verdict line with PARITY but no date and report', reviewLine('Verdict', 'PARITY')],
    ['a Verdict line that is the template\'s placeholder', reviewLine('Verdict', '<verdict>, <YYYY-MM-DD>, <report path>')],
  ];
  for (const state of ['reviewed', 'accepted']) {
    for (const [what, change] of VERDICT_FAULTS) {
      test(`Porting AC-32: a ${state} item with ${what} is red, naming the fault`, () => {
        const dir = reviewed(state);
        edit(dir, NOTE, change);
        assertRed(dir, NOTE, new RegExp(`state ${state} without a Verdict line that says PARITY`));
      });
    }
  }

  test('Porting AC-32: a reviewed item with a NOT WALKED verdict and no Walk-through line is red with the BR-29 message', () => {
    const dir = reviewed();
    edit(dir, NOTE, then(reviewLine('Verdict', 'NOT WALKED, 2026-12-20, artifacts/P-001-parity-report.md'), reviewLine('Walk-through', null)));
    assertRed(dir, NOTE, /state reviewed on NOT WALKED without the owner's Walk-through line/);
  });

  test('Porting AC-32: a reviewed item with a NOT WALKED verdict and a Walk-through line that is not the owner\'s is red with the BR-29 message', () => {
    const dir = reviewed();
    edit(dir, NOTE, reviewLine('Verdict', 'NOT WALKED, 2026-12-20, artifacts/P-001-parity-report.md'));
    assertRed(dir, NOTE, /state reviewed on NOT WALKED without the owner's Walk-through line/);
  });

  for (const state of ['reviewed', 'accepted']) {
    test(`Porting AC-32: a ${state} item with a NOT WALKED verdict and the owner's Walk-through line is green`, () => {
      const dir = reviewed(state);
      edit(dir, NOTE, then(reviewLine('Verdict', 'NOT WALKED, 2026-12-20, artifacts/P-001-parity-report.md'), reviewLine('Walk-through', OWNERS_LINE)));
      checkGreen(dir, `a ${state} item on NOT WALKED with the owner's line`);
    });
  }

  const WALK_FAULTS = [
    ['no Walk-through line', reviewLine('Walk-through', null), /state reviewed without a Walk-through line that says EQUIVALENT/],
    ['a Walk-through line that does not say EQUIVALENT', reviewLine('Walk-through', '2 flows DIFFERENT, 2026-12-20'), /state reviewed without a Walk-through line that says EQUIVALENT/],
    ['a Walk-through line without its date', reviewLine('Walk-through', '2 flows EQUIVALENT'), /state reviewed without a Walk-through line that says EQUIVALENT/],
    ['a Walk-through line for fewer flows than the note has', reviewLine('Walk-through', '1 flows EQUIVALENT, 2026-12-20'), /Walk-through: 1 flows EQUIVALENT, the note has 2 flows/],
    ['a Walk-through line for more flows than the note has', reviewLine('Walk-through', '3 flows EQUIVALENT, 2026-12-20'), /Walk-through: 3 flows EQUIVALENT, the note has 2 flows/],
    ['the owner\'s Walk-through line for fewer flows than the note has', then(reviewLine('Verdict', 'NOT WALKED, 2026-12-20, artifacts/P-001-parity-report.md'), reviewLine('Walk-through', '1 flows EQUIVALENT, 2026-12-21, by the owner')), /Walk-through: 1 flows EQUIVALENT, the note has 2 flows/],
  ];
  for (const [what, change, fault] of WALK_FAULTS) {
    test(`Porting AC-32: a reviewed item whose note has flows and ${what} is red, naming the fault`, () => {
      const dir = reviewed();
      edit(dir, NOTE, change);
      assertRed(dir, NOTE, fault);
    });
  }

  test('Porting AC-32: a reviewed item whose note has the None line asks for no Walk-through line', () => {
    const dir = reviewed();
    edit(dir, NOTE, then((t) => t.replace(FLOWS_TABLE, NONE_LINE), reviewLine('Walk-through', null)));
    assert.doesNotMatch(read(dir, NOTE), /Walk-through/, 'the Walk-through line is still there');
    checkGreen(dir, 'a reviewed item with the None line and PARITY alone');
  });

  test('Porting AC-32: a reviewed item whose note has the None line is still red without PARITY', () => {
    const dir = reviewed();
    edit(dir, NOTE, then((t) => t.replace(FLOWS_TABLE, NONE_LINE), reviewLine('Walk-through', null), reviewLine('Verdict', 'DIFFERENCES (1), 2026-12-20, artifacts/P-001-parity-report.md')));
    assertRed(dir, NOTE, /state reviewed without a Verdict line that says PARITY/);
  });
});

describe('Porting slice 12: port.mjs next waits for the owner\'s manual validation (AC-32, BR-29)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  /** The fixture with P-002 free (it depends on P-000 only) and P-001 `ported` with the given Review lines. */
  const target = (verdict, walk) => {
    const { dir } = portTarget(kit, { review: 'reviewed' });
    edit(dir, ROADMAP, item('P-002', 'Depends on', 'P-000'));
    edit(dir, NOTE, then(reviewLine('Verdict', verdict), reviewLine('Walk-through', walk)));
    return dir;
  };
  const NOT_WALKED = 'NOT WALKED, 2026-12-20, artifacts/P-001-parity-report.md';

  test('Porting AC-32: with PARITY on the ported item, next names the free item', () => {
    const run = portRun(target('PARITY, 2026-12-20, artifacts/P-001-parity-report.md', '2 flows EQUIVALENT, 2026-12-20'), 'next');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^next: P-002 a user submits a ticket$/m);
  });

  test('Porting AC-32: with a free item and a ported item whose note says NOT WALKED, next exits 3 naming that item\'s manual validation', () => {
    const run = portRun(target(NOT_WALKED, null), 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^waiting: P-001 manual validation of its flows$/m);
    assert.match(run.output, /^- P-001: NOT WALKED: the owner walks its flows in both applications and writes the Walk-through line, by the owner$/m);
    assert.doesNotMatch(run.output, /^next:/m, 'a free item is named while the owner\'s validation waits');
  });

  test('Porting AC-32: a Walk-through line on NOT WALKED that is not the owner\'s does not free the next item', () => {
    const run = portRun(target(NOT_WALKED, '2 flows EQUIVALENT, 2026-12-20'), 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^waiting: P-001 manual validation of its flows$/m);
  });

  test('Porting AC-32: once the owner\'s Walk-through line stands, next names the free item', () => {
    const run = portRun(target(NOT_WALKED, OWNERS_LINE), 'next');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^next: P-002 a user submits a ticket$/m);
  });

  test('Porting AC-32: with no item free, the item that waits for the owner\'s validation stands first in the list', () => {
    const { dir } = portTarget(kit, { review: 'reviewed' });
    edit(dir, NOTE, then(reviewLine('Verdict', NOT_WALKED), reviewLine('Walk-through', null)));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^waiting: P-001 manual validation of its flows, DEV-1, /m);
    // Kit 3.5.0 (AC-64): the open deviation is listed once, with the items it holds back.
    assert.match(run.output, /^- DEV-1: open, holds back P-003$/m);
  });
});

describe('Porting slice 12: the parity reviewer and its hand-off (AC-31)', () => {
  const agent = () => (existsSync(join(KIT, REVIEWER)) ? textOf(REVIEWER) : '');
  const says = (text, terms, what) => { for (const term of terms) assert.match(text, term, `${what}: ${term}`); };
  const walk = () => sectionOf(agent(), '## The walk-through');

  test('Porting AC-31: the agent is named parity-reviewer, says when to use it, and narrows its tools to no list, so it can use Write and the session\'s browser tool', () => {
    assert.match(agent(), /^---\r?\nname: parity-reviewer\r?\ndescription: "[^"\n]*\bUse\b[^"\n]*"\r?\n/);
    assert.notEqual(frontmatterField(agent(), 'name'), null, 'the agent has no frontmatter');
    assert.doesNotMatch(/^---\r?\n([\s\S]*?)\r?\n---/.exec(agent())?.[1] ?? '', /^tools:/m, 'the agent narrows its tools to a list');
    says(agent(), [/\bWrite\b/, /the session's browser tool/i], 'the tools it uses');
  });

  test('Porting AC-31: the agent takes an item id and nothing from the session that ported it (BR-6)', () => {
    says(agent(), [/## Input[\s\S]*the id of a roadmap item/i, /nothing from the session that ported it/i, /BR-6/], 'its input');
  });

  test('Porting AC-31: the agent reads the original before the port', () => {
    const text = agent();
    const original = text.search(/item's source paths in the original/i);
    const port = text.search(/then read the ported code/i);
    assert.ok(original !== -1 && port !== -1 && original < port, 'the original is not read before the port');
    assert.match(text, /before (you read|reading) the port/i);
  });

  test('Porting AC-31: the agent names the seven things it lists', () => {
    const line = agent().split(/\r?\n/).find((l) => /item's source paths in the original/i.test(l)) ?? '';
    for (const thing of ['inputs', 'outputs', 'state', 'side effects', 'validation', 'authorization', 'error paths']) assert.match(line, new RegExp(`\\b${thing}\\b`), `the list does not name ${thing}`);
  });

  test('Porting AC-31: the agent checks each behaviour against the port and a parity test, a difference between the code bases only under an approved deviation, weak tests by the testing guideline, and runs both gates', () => {
    says(agent(), [/against the ported code and against a parity test/i, /approved deviation \(`DEV-<n>`\)/, /`<!-- guideline: testing -->`/,
      /`node \.claude\/hooks\/verify\.mjs --reference/, /`node \.claude\/hooks\/verify\.mjs --slice/], 'the comparison with the code');
  });

  test('Porting AC-31: the agent names its report path, its three one-line answers, that the report is not committed, and that it changes no other file', () => {
    says(agent(), [/`artifacts\/<id>-parity-report\.md`/, /one line/i, /`PARITY: <path>`/, /`DIFFERENCES \(<n>\): <path>`/, /`NOT WALKED: <path>`/, /ignored by git|not committed/i, /changes? no (other )?file but (its|your) report/i], 'its report');
  });

  const WALK = {
    'after the gates': [/after the reference gate and the item gate/i],
    'every flow on the original first and then on the port': [/every flow of the note on the original first and then on the port/i],
    'the original started as the reference run says': [/original[^\n]*reference run's Reset and Start/],
    'the port started as the Project settings say': [/port[^\n]*Project settings' \*\*Human check\*\*/],
    'the browser tool of the Project settings': [/\*\*Browser tool\*\*/],
    'both stopped afterwards': [/stop both applications/i],
    'the same steps compared': [/the same steps can be taken/i],
    'the same data shown compared': [/the same data is shown/i],
    'the same validation compared': [/the same validation refuses the same input/i],
    'the same navigation compared': [/the same navigation follows/i],
    'the same state left compared': [/the same state is left behind/i],
    'never the pixels, layout, styling or markup': [/never (compare )?(the )?pixels/i, /layout, styling, markup/i],
    'a behaviour a user sees without a flow is a difference': [/behaviour a user sees that no flow of the note covers is a difference/i],
    'a flow that cannot be walked: each step through both code bases': [/cannot be walked/i, /follow each step of the flow through the original's code and through the port's/i],
    'a flow that cannot be walked: its parity tests checked': [/check that a parity test at the entry point pins each step/i],
    'a difference found that way is one': [/difference found that way is a difference/i],
    'otherwise NOT WALKED, never PARITY': [/NOT WALKED, never PARITY/],
    'what only a browser can show, per flow': [/per flow[^\n]*what only a browser can show/i],
    'an approved deviation is no difference': [/carries an approved deviation is none/i],
  };
  for (const [what, terms] of Object.entries(WALK)) {
    test(`Porting AC-31: the agent's walk-through (BR-28): ${what}`, () => says(walk(), terms, what));
  }

  test('Porting AC-31: the report holds, per flow, what was done and seen on each application', () => {
    says(sectionOf(agent(), '## Report'), [/per flow/i, /done and seen on (each|the original and on the port)/i], 'the report');
  });

  const portItem = () => textOf(PORT_ITEM);
  const review = () => sectionOf(portItem(), '## 5. The state');
  const HAND_OFF = {
    'starts the reviewer with the item id only': [/start the `parity-reviewer` agent with the item id only/i],
    'reads the report file': [/read the report file/i],
    'writes the Verdict line': [/write the Verdict line/i, /- \*\*Verdict\*\*: <verdict>, <date>, <report path>/],
    'writes the reviewer\'s Walk-through line': [/the reviewer's Walk-through line/i, /- \*\*Walk-through\*\*: <n> flows EQUIVALENT, <date>/],
    'sets reviewed only on PARITY': [/PARITY[^\n]*`reviewed`/],
    'goes back on DIFFERENCES with a parity test first': [/DIFFERENCES[^\n]*parity test[^\n]*first/i],
    'leaves the item ported when the reviewer cannot be started': [/cannot be started[^\n]*stays `ported`/i],
    'leaves the item ported on NOT WALKED': [/NOT WALKED[^\n]*stays `ported`/i],
    'on NOT WALKED stops and asks the owner for the manual validation': [/NOT WALKED[\s\S]*stop and ask the owner for the manual validation/i],
    'on NOT WALKED starts no further item': [/starts? no further item/i],
    'never writes the owner\'s Walk-through line itself': [/never write the owner's Walk-through line/i],
  };
  for (const [what, terms] of Object.entries(HAND_OFF)) {
    test(`Porting AC-31: port-item ${what}`, () => says(review(), terms, `port-item ${what}`));
  }

  test('Porting AC-31: port-item no longer leaves the review to the owner, and its record holds the verdict', () => {
    assert.doesNotMatch(portItem(), /until the parity reviewer exists/i, 'port-item still waits for the reviewer');
    assert.doesNotMatch(portItem(), /never by this skill/i, 'port-item still leaves the Review section as the template has it');
    assert.match(sectionOf(portItem(), '## 7. The record'), /the verdict/i);
  });

  test('Porting AC-31: the porting rule no longer leaves the flows to the owner: the reviewer walks them, the owner only on NOT WALKED', () => {
    const section = sectionOf(textOf('packs/porting/rules/porting.md'), '## Porting an item');
    assert.match(section, /`parity-reviewer`[^\n]*walks the item's flows/);
    assert.match(section, /owner walks them only[^\n]*NOT WALKED/);
  });

  test('Porting AC-31: no text of the agent names a stack or a browser tool', () => {
    assert.ok(agent(), 'no parity-reviewer agent');
    assert.deepEqual(stackHits(agent()), []);
  });
});

describe('Porting slice 12: the kit is 3.2.0 (AC-32)', () => {
  const text = (rel) => readFileSync(join(KIT, rel), 'utf8');

  test('Porting AC-32: the rules file and the plugin manifest carry the kit\'s version (3.2.0, now 3.7.0)', () => {
    assert.equal(text('.claude/rules/spec-driven.md').split(/\r?\n/)[0], `<!-- spec-driven-kit ${KIT_VERSION} -->`);
    assert.equal(JSON.parse(text('.claude-plugin/plugin.json')).version, KIT_VERSION);
  });

  test('Porting AC-32: a fresh install with porting records the kit\'s version (3.2.0, now 3.7.0)', () => {
    const kit = kitCopy();
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    assert.equal(record(dir).kitVersion, KIT_VERSION);
    cleanup();
  });

  test('Porting AC-32: CHANGELOG has a 3.2.0 entry above 3.1.0 covering slices 8 to 12 with 14 to 16, with upgrade notes', () => {
    const changelog = text('CHANGELOG.md');
    const at = changelog.indexOf('## 3.2.0 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.1.0 ('), 'no 3.2.0 entry above 3.1.0');
    const entry = changelog.slice(at, changelog.indexOf('## 3.1.0 ('));
    for (const term of [/`porting-dotnet`/, /reference gate/i, /`--reference/, /`--evidence/, /port note/i, /`node scripts\/port\.mjs cost`/, /reference run/i, /`run-reference`/,
      /\*\*Flows\*\*|flows/, /walk-through/i, /`port-item`/, /`parity-reviewer`/, /NOT WALKED/, /### Upgrade notes/]) {
      assert.match(entry, term, `the 3.2.0 entry does not say ${term}`);
    }
  });

  test('Porting AC-32: the README names port-item for phase 4 and parity-reviewer for phase 5, with nothing left for later', () => {
    const readme = sectionOf(text('README.md'), '#### The porting process (porting)');
    const phase = (n) => readme.split(/\r?\n/).find((line) => line.startsWith(`| ${n}. `)) ?? '';
    assert.match(phase(4).split('|')[2], /`port-item`/);
    assert.match(phase(5).split('|')[2], /`parity-reviewer`/);
    assert.doesNotMatch(readme, /by hand from the rule|for now|Until the reviewer exists/i, 'the README still describes the hand procedure');
    assert.match(readme, /Kit 3\.2\.0/);
  });

  test('Porting AC-32: the README names the parity reviewer in "What is enforced" and among the agents that hand back through a file', () => {
    const readme = text('README.md');
    const enforced = readme.slice(readme.indexOf('## What is enforced'), readme.indexOf('## Unattended jobs'));
    assert.match(enforced, /`parity-reviewer`/);
    const unattended = readme.slice(readme.indexOf('## Unattended jobs'), readme.indexOf('## Why the workflow'));
    assert.match(unattended, /`parity-reviewer`/);
  });
});
// Porting slice 13: close the port after its security review, then level 3 (kit 3.3.0). Integration: the installed
// `scripts/port.mjs check --close` on the closed fixture (tests/fixtures/port-target/close/closed) and its planted faults
// (AC-33, AC-36); the installer taking a level 2 port to level 3 with manual skills (AC-34). Unit: the kit's texts (AC-35)
// and the porting rule's close (AC-36).
// The fix pass after the final review moves the kit to 3.3.1, the correction pass to 3.3.2, slice 17 to 3.4.0, slice 18 to 3.5.0, its correction pass to 3.5.1, slice 19 to 3.6.0, its correction pass to 3.6.1, round 4 to 3.7.0: the two tests that read the kit's version read the current one; the 3.3.0 entry stays.
const CLOSED_VERSION = KIT_NOW;
const COST_COLUMNS = ['Phase', 'Start', 'End', 'Agent cost', 'Elapsed', 'Owner time'];
const phaseCost = setCell(COST_COLUMNS);
const question = setCell(['Id', 'Question', 'Recommended answer', 'Answer', 'Date']);
const SECURITY_LINE = /^- \*\*Security review\*\*:.*(\r?\n)/m;
const securityLine = (value) => (t) => t.replace(SECURITY_LINE, value === null ? '' : `- **Security review**: ${value}$1`);
const closeRun = (dir) => portRun(dir, 'check', '--close');
/** Asserts that check --close is red with a roadmap line that holds the fault. */
function assertCloseRed(dir, fault) {
  const run = closeRun(dir);
  assert.equal(run.status, 1, `check --close is not red:\n${run.output}`);
  assert.match(run.output, new RegExp(`^port check: _port/roadmap\\.md: ${fault.source}$`, 'm'), `no fault line:\n${run.output}`);
}
const closeGreen = (dir, what) => {
  const run = closeRun(dir);
  assert.equal(run.status, 0, `${what}:\n${run.output}`);
  assert.match(run.output, /^port check: green$/m);
};

describe('Porting slice 13: port.mjs check --close (AC-33)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const closed = () => portTarget(kit, { review: 'reviewed', close: 'closed' }).dir;

  test('Porting AC-33: check --close is green on the closed fixture: every item accepted or dropped, every deviation and question decided, no cost pending', () => {
    const dir = closed();
    closeGreen(dir, 'the closed fixture');
    checkGreen(dir, 'the closed fixture without --close');
  });

  for (const state of ['todo', 'in progress', 'ported', 'reviewed']) {
    test(`Porting AC-33: an item ${state} is red at the close, naming the item`, () => {
      const dir = closed();
      edit(dir, ROADMAP, item('P-002', 'State', state));
      assertCloseRed(dir, new RegExp(`P-002 is ${state}, not accepted or dropped`));
    });
  }

  test('Porting AC-33: an open deviation is red at the close, naming the deviation', () => {
    const dir = closed();
    edit(dir, DEVIATIONS, then(deviation('DEV-1', 'Decision', 'open'), deviation('DEV-1', 'Date', '')));
    assertCloseRed(dir, /DEV-1 is open, not decided/);
  });

  test('Porting AC-33: a rejected deviation is decided and keeps the close green', () => {
    const dir = closed();
    edit(dir, DEVIATIONS, deviation('DEV-1', 'Decision', 'rejected'));
    edit(dir, ROADMAP, then(item('P-003', 'Class', 'Port'), item('P-003', 'Deviations', '')));
    closeGreen(dir, 'a rejected deviation');
  });

  test('Porting AC-33: an undecided question is red at the close, naming the question', () => {
    const dir = closed();
    edit(dir, ROADMAP, then(question('Q-2', 'Answer', ''), question('Q-2', 'Date', '')));
    assertCloseRed(dir, /Q-2 is not answered/);
  });

  for (const [what, change, fault] of [
    ['an item\'s agent cost pending', item('P-001', 'Agent cost', 'pending'), /P-001 Agent cost is pending/],
    ['the close\'s owner time pending', phaseCost('close', 'Owner time', 'pending'), /close Owner time is pending/],
    ['the close\'s agent cost empty', phaseCost('close', 'Agent cost', ''), /close Agent cost is empty/],
  ]) {
    test(`Porting AC-33: ${what} is red at the close, naming the row`, () => {
      const dir = closed();
      edit(dir, ROADMAP, change);
      assertCloseRed(dir, fault);
    });
  }

  test('Porting AC-33: what the close needs does not make check without --close red', () => {
    const dir = closed();
    edit(dir, ROADMAP, then(item('P-002', 'State', 'reviewed'), question('Q-2', 'Answer', ''), question('Q-2', 'Date', ''),
      item('P-001', 'Agent cost', 'pending'), securityLine(null)));
    checkGreen(dir, 'an open roadmap without --close');
  });

  test('Porting AC-33: check --close is red on every fault check is red on', () => {
    const dir = closed();
    edit(dir, ROADMAP, item('P-002', 'Class', 'Copy'));
    assertCloseRed(dir, /P-002: class Copy is not Port, Redesign, Replace or Drop/);
  });

  test('Porting AC-33: an option check does not know is a usage error', () => {
    const dir = closed();
    const run = portRun(dir, 'check', '--clsoe');
    assert.equal(run.status, 2, run.output);
    assert.match(run.output, /usage: node scripts\/port\.mjs check \[--close\]\|next\|cost/);
  });
});

describe('Porting slice 13: the security review of the ⚠️ items at the close (AC-36)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const closed = () => portTarget(kit, { review: 'reviewed', close: 'closed' }).dir;

  test('Porting AC-36: the closed fixture has a ⚠️ item and the Security review line, and is green at the close', () => {
    const dir = closed();
    assert.match(read(dir, ROADMAP), /^\| P-004 \|.*\| ⚠️ \|/m, 'the closed fixture has no ⚠️ item');
    assert.match(read(dir, ROADMAP), SECURITY_LINE, 'the closed fixture has no Security review line');
    closeGreen(dir, 'a ⚠️ item with the Security review line');
  });

  test('Porting AC-36: a ⚠️ item without the Security review line is red at the close with the BR-22 message naming the item', () => {
    const dir = closed();
    edit(dir, ROADMAP, securityLine(null));
    assertCloseRed(dir, /security review of P-004 not recorded/);
  });

  test('Porting AC-36: the message names every ⚠️ item', () => {
    const dir = closed();
    edit(dir, ROADMAP, then(securityLine(null), item('P-002', 'Risk', '⚠️')));
    assertCloseRed(dir, /security review of P-002, P-004 not recorded/);
  });

  for (const [what, value] of [['without its date', 'no finding'], ['with the template\'s placeholder', '<YYYY-MM-DD>, <outcome or report path>'], ['without an outcome', '2026-12-22,']]) {
    test(`Porting AC-36: a Security review line ${what} is not recorded`, () => {
      const dir = closed();
      edit(dir, ROADMAP, securityLine(value));
      assertCloseRed(dir, /security review of P-004 not recorded/);
    });
  }

  test('Porting AC-36: a Security review line outside the Status is not recorded', () => {
    const dir = closed();
    edit(dir, ROADMAP, (t) => securityLine(null)(t).replace(/(## Questions for the owner)/, '- **Security review**: 2026-12-22, no finding\n\n$1'));
    assertCloseRed(dir, /security review of P-004 not recorded/);
  });

  test('Porting AC-36: a closed roadmap without a ⚠️ item is green without the line', () => {
    const dir = closed();
    edit(dir, ROADMAP, then(securityLine(null), item('P-004', 'Risk', '')));
    closeGreen(dir, 'no ⚠️ item and no Security review line');
  });

  test('Porting AC-36: the roadmap template\'s Status holds the place of the Security review line, without a placeholder that would stay', () => {
    const template = sectionOf(textOf('packs/porting/templates/port-roadmap-template.md'), '## Status');
    assert.match(template, /Security review/);
    assert.match(template, /BR-22/);
    assert.match(template, /⚠️/);
    assert.doesNotMatch(template, /^- \*\*Security review\*\*:/m, 'the template holds a Security review line a roadmap would keep');
    const place = template.split(/\r?\n/).find((line) => /Security review/.test(line));
    assert.doesNotMatch(place, /<[^<>]+>/, 'the place of the Security review line holds a placeholder');
  });

  const rule = () => textOf('packs/porting/rules/porting.md');
  const br22 = () => rule().split(/\r?\n/).find((line) => line.startsWith('| BR-22 |')) ?? '';

  test('Porting AC-36: the porting rule states BR-22: once, at the close, over the target paths of every ⚠️ item, never per item', () => {
    assert.ok(br22(), 'the rule has no BR-22');
    for (const term of [/once, at the close/i, /never per item/i, /`security-review`/, /target paths of every ⚠️ item/i, /port notes?/i, /BR-12 holds per item/i]) {
      assert.match(br22(), term, `BR-22 does not say ${term}`);
    }
  });

  test('Porting AC-36: BR-22 repairs a finding as a reopened item, a parity test first, or lists it for the owner, its outcome one line in the Status', () => {
    for (const term of [/reopened item/i, /parity test first/i, /listed for the owner/i, /one line in the roadmap's Status/i, /`node scripts\/port\.mjs check --close`/]) {
      assert.match(br22(), term, `BR-22 does not say ${term}`);
    }
  });

  test('Porting AC-36: the rule\'s close runs the security review, then check --close, and says what applies afterwards', () => {
    const close = sectionOf(rule(), '## The close');
    assert.ok(close.indexOf('security-review') !== -1 && close.indexOf('security-review') < close.indexOf('check --close'), 'the close does not run the security review before check --close');
    for (const term of [/BR-22/, /`node scripts\/port\.mjs check --close`/, /level 3/i, /manual skills/i, /`\/setup`/, /history/i, /`\/new-feature`/, /reopen/i]) {
      assert.match(close, term, `the close does not say ${term}`);
    }
  });

  test('Porting AC-36: the rule\'s phase 7 names the security review and check --close', () => {
    const phase = rule().split(/\r?\n/).find((line) => line.startsWith('| 7. Close')) ?? '';
    assert.match(phase, /BR-22/);
    assert.match(phase, /`security-review`/);
    assert.match(phase, /`port\.mjs check --close`/);
  });
});

describe('Porting slice 13: a level 2 port goes to level 3 with manual skills (AC-34)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-34: level 3 with --manual-skills on a level 2 port keeps the pack and the process, adds the workflow files and marks new-feature and bugfix manual', () => {
    const dir = project();
    const first = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting');
    assert.equal(first.status, 0, first.output);
    const rule = read(dir, RULE);
    const run = install(kit, 'apply', dir, '--level', '3', '--manual-skills');
    assert.equal(run.status, 0, run.output);
    const rec = record(dir);
    assert.equal(rec.level, 3);
    assert.equal(rec.manualSkills, true);
    assert.deepEqual(rec.packs, ['porting']);
    assert.deepEqual(rec.process, PROCESS);
    for (const rel of [...PACK_FILES, PORT]) assert.ok(existsSync(join(dir, rel)), `${rel} is gone`);
    assert.equal(read(dir, RULE), rule, 'the porting rule changed');
    for (const rel of ['.claude/rules/spec-driven.md', '.claude/skills/new-feature/SKILL.md', '.claude/skills/bugfix/SKILL.md', '.claude/skills/build-slice/SKILL.md', '.claude/templates/spec-template.md']) {
      assert.ok(existsSync(join(dir, rel)), `${rel} is not installed`);
    }
    for (const rel of ['.claude/skills/new-feature/SKILL.md', '.claude/skills/bugfix/SKILL.md']) {
      assert.match(read(dir, rel), /^disable-model-invocation: true$/m, `${rel} does not carry the manual marker`);
    }
    assert.match(run.output, /porting/, 'the output does not name the process');
  });

  test('Porting AC-34: level 3 without --manual-skills on a level 2 port is refused, and nothing changes', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const before = tree(dir);
    const run = install(kit, 'apply', dir, '--level', '3');
    assert.notEqual(run.status, 0, run.output);
    assert.deepEqual(tree(dir), before, 'the installer changed the project');
  });
});

describe('Porting slice 13: after the port the spec-driven workflow applies outside the process\'s scope (AC-35)', () => {
  const text = (rel) => readFileSync(join(KIT, rel), 'utf8');

  test('Porting AC-35: the spec-driven rules file says that a process named as leading in the Project settings leads within the scope named there', () => {
    const precedence = text('.claude/rules/spec-driven.md').split(/\r?\n/).find((line) => line.startsWith('**Precedence.**')) ?? '';
    assert.match(precedence, /process.*Project settings.*lead.*within the scope named there/i, 'Precedence does not yield to a process within its scope');
    assert.match(precedence, /outranks any plugin or user-level skill/, 'Precedence lost what it outranks');
  });

  test('Porting AC-35: the settings template says how the scope line reads after a port', () => {
    const lines = text('.claude/templates/project-settings.md').split(/\r?\n/);
    const after = lines.find((line) => /after (a|the) port/i.test(line) && /scope/i.test(line)) ?? '';
    assert.ok(after, 'the template has no scope line for after a port');
    assert.match(after, /porting/);
    assert.match(after, /spec-driven workflow/i);
    assert.match(after, /`\/new-feature`/);
  });

  test('Porting AC-35: the setup skill updates a ported project to level 3 with manual skills and writes the scope line', () => {
    const setup = text('.claude/skills/setup/SKILL.md');
    assert.match(setup, /after (a|the) port[^\n]*level 3[^\n]*manual skills|level 3[^\n]*manual skills[^\n]*after (a|the) port/i, 'setup does not take a closed port to level 3 with manual skills');
    assert.match(setup, /port\.mjs check --close/, 'setup does not ask for the closed roadmap first');
    assert.match(setup, /after a port[^\n]*scope|scope[^\n]*after a port/i, 'setup does not write the scope line after a port');
    assert.match(setup, /keeps? the pack/i, 'setup does not keep the pack');
  });

  test('Porting AC-35: the rules file and the plugin manifest carry the kit\'s version (3.3.0, now 3.7.0)', () => {
    assert.equal(text('.claude/rules/spec-driven.md').split(/\r?\n/)[0], `<!-- spec-driven-kit ${CLOSED_VERSION} -->`);
    assert.equal(JSON.parse(text('.claude-plugin/plugin.json')).version, CLOSED_VERSION);
  });

  test('Porting AC-35: a fresh install with porting records the kit\'s version (3.3.0, now 3.7.0)', () => {
    const kit = kitCopy();
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    assert.equal(record(dir).kitVersion, CLOSED_VERSION);
    cleanup();
  });

  test('Porting AC-35: CHANGELOG has a 3.3.0 entry above 3.2.0 on the close, the security review and level 3 afterwards, with upgrade notes', () => {
    const changelog = text('CHANGELOG.md');
    const at = changelog.indexOf('## 3.3.0 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.2.0 ('), 'no 3.3.0 entry above 3.2.0');
    const entry = changelog.slice(at, changelog.indexOf('## 3.2.0 ('));
    for (const term of [/`node scripts\/port\.mjs check --close`/, /`security-review`/, /⚠️/, /Security review/, /level 3/i, /manual skills/i, /within the scope/i, /### Upgrade notes/]) {
      assert.match(entry, term, `the 3.3.0 entry does not say ${term}`);
    }
  });

  test('Porting AC-35: the README describes the close, check --close and level 3 after the port, for 3.3.0', () => {
    const readme = sectionOf(text('README.md'), '#### The porting process (porting)');
    const close = readme.split(/\r?\n/).find((line) => line.startsWith('| 7. Close')) ?? '';
    assert.match(close, /`port\.mjs check --close`/);
    assert.match(readme, /`node scripts\/port\.mjs check --close`/);
    assert.match(readme, /Kit 3\.3\.0/);
    const levels = sectionOf(text('README.md'), '### The kit goes in by level');
    assert.match(levels, /[Aa]fter the port[^\n]*level 3[^\n]*manual skills/);
  });
});

// Fix pass after the final review, group A (BR-14 ⚠️). Integration: the installed guard fed tool calls the way Claude
// Code does, and the installed `scripts/port.mjs check`. A Windows path in its MSYS form (/c/..., /cygdrive/c/...,
// /mnt/c/...) is the same path; git inside a subshell, braces, a command substitution or after a shell keyword is seen;
// --output into the original and -c core.* on it are refused; the parity reviewer keeps its limits whatever
// reviewAgents lists.
const WINDOWS = process.platform === 'win32';
/** A path in its MSYS form on Windows (the prefix '', '/cygdrive' or '/mnt'); elsewhere the path under /c, another folder. */
const msysForm = (path, prefix = '') => (WINDOWS ? slash(path).replace(/^([A-Za-z]):/, (_, letter) => `${prefix}/${letter.toLowerCase()}`) : `${prefix}/c${slash(path)}`);

describe('Porting fix pass: a Windows path in its MSYS form is the same path (AC-11, AC-12, AC-38)', () => {
  let kit;
  let orig;
  let dir;
  before(() => {
    kit = kitCopy();
    orig = original();
    dir = guardedProject(kit, { readOnlyDirs: [orig] });
  });
  after(cleanup);

  /** Refused as read-only on Windows; elsewhere the path is another folder and is not refused as read-only. */
  const asOnPlatform = (run, what) => {
    if (WINDOWS) {
      assert.equal(run.status, 2, `${what} is not refused: ${run.stdout}${run.stderr}`);
      assert.match(run.stderr, READ_ONLY, `${what}: not the read-only message: ${run.stderr}`);
    } else {
      assert.doesNotMatch(run.stderr, READ_ONLY, `${what} is refused as read-only elsewhere`);
    }
  };

  test('Porting AC-11: Write and Edit of a file in the folder written in its MSYS form are refused on Windows, attended and in a job', () => {
    for (const prefix of ['', '/cygdrive', '/mnt']) {
      for (const tool of ['Write', 'Edit']) {
        for (const job of [false, true]) asOnPlatform(guardRun(dir, call(tool, msysForm(join(orig, 'src', 'App.cs'), prefix)), { job }), `${tool} of ${prefix}/<drive>/... (job: ${job})`);
      }
    }
  });

  test('Porting AC-12: git -C, --git-dir=, --work-tree and cd into the folder in its MSYS form are refused on Windows, attended and in a job', () => {
    const m = msysForm(orig);
    for (const command of [`git -C ${m} commit -m x`, `git --git-dir=${m}/.git reset --hard`, `git --work-tree ${m} checkout -- x`, `cd ${m} && git commit -m x`]) {
      for (const job of [false, true]) asOnPlatform(guardRun(dir, shell(command), { job }), `${command} (job: ${job})`);
    }
  });

  test('Porting AC-38: an owner\'s place in its MSYS form that lies inside the project is seen as inside on Windows', () => {
    const { dir: target } = portTarget(kit);
    edit(target, REFERENCE_RUN, need('N-3', 'Where', `\`${msysForm(join(target, 'CLAUDE.md'))}\``));
    const run = portRun(target, 'check');
    const inside = /^port check: _port\/reference-run\.md: N-3: the owner's place `.+` lies inside the project$/m;
    if (WINDOWS) assert.match(run.output, inside, `the place in its MSYS form is not seen as inside:\n${run.output}`);
    else assert.doesNotMatch(run.output, inside);
  });
});

describe('Porting fix pass: git in a subshell, braces, a command substitution or after a shell keyword is seen (AC-12)', () => {
  let kit;
  let orig;
  let dir;
  before(() => {
    kit = kitCopy();
    orig = original();
    dir = guardedProject(kit, { readOnlyDirs: [orig] });
  });
  after(cleanup);

  test('Porting AC-12: each form that reaches the folder and changes something is refused, attended and in a job', () => {
    const o = slash(orig);
    const commands = [
      `(cd ${o} && git commit -m x)`, `( cd ${o} && git commit -m x )`, `(git -C ${o} reset --hard)`, `{ cd ${o}; git commit -m x; }`,
      `{ cd ${o} && git reset --hard; }`, `echo $(git -C ${o} reset --hard)`, `echo \`git -C ${o} reset --hard\``,
      `if true; then cd ${o}; git reset --hard; fi`, `for x in 1; do cd ${o}; git reset --hard; done`,
    ];
    for (const command of commands) {
      for (const job of [false, true]) {
        const run = guardRun(dir, shell(command), { job });
        assert.equal(run.status, 2, `not refused (job: ${job}): ${command}: ${run.stdout}`);
        assert.match(run.stderr, READ_ONLY, `${command}: not the read-only message: ${run.stderr}`);
      }
    }
  });

  test('Porting AC-12: a reading git command in a subshell passes, and a git commit in a subshell in the project is judged as before', () => {
    const o = slash(orig);
    for (const command of [`(cd ${o} && git log)`, `{ git -C ${o} status; }`]) {
      const run = guardRun(dir, shell(command));
      assert.equal(run.status, 0, `${command}: ${run.stderr}`);
      assert.equal(run.stdout.trim(), '', `${command} is put to the user`);
    }
    assert.equal(guardRun(dir, shell('(git commit -m x)')).decision, 'ask', 'a commit in a subshell in the project is not put to the user');
  });
});

describe('Porting fix pass: --output into the folder and -c core.* on it are refused (AC-12)', () => {
  let kit;
  let orig;
  let dir;
  before(() => {
    kit = kitCopy();
    orig = original();
    dir = guardedProject(kit, { readOnlyDirs: [orig] });
  });
  after(cleanup);

  const refusedAll = (commands) => {
    for (const command of commands) {
      for (const job of [false, true]) {
        const run = guardRun(dir, shell(command), { job });
        assert.equal(run.status, 2, `not refused (job: ${job}): ${command}: ${run.stdout}`);
        assert.match(run.stderr, READ_ONLY, `${command}: not the read-only message: ${run.stderr}`);
      }
    }
  };

  test('Porting AC-12: a reading subcommand that writes its output into the folder is refused, attended and in a job', () => {
    const o = slash(orig);
    refusedAll([`git -C ${o} diff --output=src/x.cs`, `git -C ${o} diff --output src/x.cs`, `git diff --output=${o}/src/x.cs`, `git -C ${o} log --output=src/x.cs`, `git -C ${o} show --output=${o}/x`]);
  });

  test('Porting AC-12: a core setting given to git on the folder is refused, attended and in a job', () => {
    const o = slash(orig);
    refusedAll([`git -c core.fsmonitor=evil -C ${o} status`, `git -C ${o} -c core.pager=evil log`, `git -c Core.HooksPath=x -C ${o} status`, `git --config-env=core.pager=X -C ${o} log`, `git --config-env core.pager=X -C ${o} log`]);
  });

  test('Porting AC-12: --output outside the folder and a setting that is not core pass on a reading subcommand, and core outside the folder too', () => {
    const o = slash(orig);
    for (const command of [`git -C ${o} diff --output=${slash(join(dir, 'artifacts', 'x.diff'))}`, `git -c color.ui=never -C ${o} log`, 'git -c core.pager=less log']) {
      const run = guardRun(dir, shell(command));
      assert.equal(run.status, 0, `${command}: ${run.stderr}`);
      assert.equal(run.stdout.trim(), '', `${command} is put to the user`);
    }
  });
});

// Correction pass on the fix pass (BR-14 ⚠️). Integration: the installed guard fed tool calls the way Claude Code does.
// The PowerShell tool's command is read by PowerShell's rules (a backslash is a plain character, the backtick escapes);
// git.exe in any letter case is git; Push-Location and the aliases of Set-Location change the folder; a protected-branch
// check reads a path in its MSYS form as that path; a setting that names a program, grep -O and format-patch -o are seen.
const powershell = (command) => ({ tool_name: 'PowerShell', tool_input: { command } });

describe('Porting correction pass: the read-only folder through PowerShell, git.exe and git options that run a program (AC-12)', () => {
  let kit;
  let orig;
  let dir;
  before(() => {
    kit = kitCopy();
    orig = original();
    dir = guardedProject(kit, { readOnlyDirs: [orig] });
  });
  after(cleanup);

  const refusedAll = (inputs) => {
    for (const input of inputs) {
      for (const job of [false, true]) {
        const run = guardRun(dir, input, { job });
        assert.equal(run.status, 2, `not refused (${input.tool_name}, job: ${job}): ${input.tool_input.command}: ${run.stdout}`);
        assert.match(run.stderr, READ_ONLY, `${input.tool_input.command}: not the read-only message: ${run.stderr}`);
      }
    }
  };
  const passAll = (inputs) => {
    for (const input of inputs) {
      const run = guardRun(dir, input);
      assert.equal(run.status, 0, `${input.tool_name}: ${input.tool_input.command}: ${run.stderr}`);
      assert.equal(run.stdout.trim(), '', `${input.tool_input.command} is put to the user`);
    }
  };

  test('Porting AC-12: in the PowerShell tool a path with backslashes reaches the folder by -C, --git-dir=, --work-tree and cd, attended and in a job', () => {
    const o = orig; // the native form: backslashes on Windows
    refusedAll([
      `git -C ${o} reset --hard`, `git --git-dir=${o}\\.git reset --hard`, `git --work-tree ${o} checkout -- x`, `cd ${o}; git commit -m x`,
      `git -C '${o}' reset --hard`, `git -C "${o}" clean -fd`, `git -C ${o.replace(/ticketdesk$/, 'ticket`desk')} reset --hard`,
    ].map(powershell));
  });

  test('Porting AC-12: in the PowerShell tool a reading command on the folder with backslashes passes, and a commit in the project is still put to the user', () => {
    passAll([`git -C ${orig} log`, `cd ${orig}; git status`].map(powershell));
    assert.equal(guardRun(dir, powershell('git commit -m "a \\ backslash"')).decision, 'ask');
  });

  test('Porting AC-12: in Bash an unquoted backslash is an escape, as Bash reads it; quoted the path reaches the folder', () => {
    if (WINDOWS) {
      // Bash runs git -C with C:Users...ticketdesk, a relative folder that is not the original: not refused as read-only.
      const run = guardRun(dir, shell(`git -C ${orig} reset --hard`));
      assert.doesNotMatch(run.stderr, READ_ONLY, `the unquoted backslash path is read as the original: ${run.stderr}`);
    }
    refusedAll([`git -C '${orig}' reset --hard`, `git -C "${orig}" reset --hard`, `cd '${orig}' && git commit -m x`].map(shell));
  });

  test('Porting AC-12: git.exe in any letter case is git, in Bash and in PowerShell, attended and in a job', () => {
    const o = slash(orig);
    const commands = [`git.exe -C ${o} reset --hard`, `GIT.EXE -C ${o} reset --hard`, `Git.exe --work-tree ${o} checkout -- x`, `cd ${o} && git.exe commit -m x`];
    refusedAll([...commands.map(shell), ...commands.map((command) => powershell(command.replace('&&', ';')))]);
    passAll([shell(`git.exe -C ${o} log`), powershell(`git.exe -C ${o} status`)]);
  });

  test('Porting AC-12: Push-Location, pushd and the aliases of Set-Location into the folder, then a git command that changes it, are refused in PowerShell', () => {
    const o = orig;
    refusedAll([
      `Push-Location ${o}; git commit -m x`, `push-location -Path '${o}'; git reset --hard`, `pushd ${o}; git clean -fd`,
      `Set-Location -LiteralPath ${o}; git reset --hard`, `sl ${o}; git commit -m x`, `chdir ${o}; git reset --hard`, `cd ${o}; git.exe reset --hard`,
    ].map(powershell));
    passAll([`Push-Location ${o}; git log; Pop-Location`].map(powershell));
  });

  test('Porting AC-12: a git setting that names a program to run, on a command that reaches the folder, is refused, attended and in a job', () => {
    const o = slash(orig);
    refusedAll([
      `git -C ${o} -c diff.external=evil diff`, `git -c diff.external=evil -C ${o} diff`, `git -C ${o} -c diff.x.textconv=evil log -p`,
      `git -C ${o} -c diff.x.command=evil diff`, `git -C ${o} -c pager.log=evil log`, `git -C ${o} -c gpg.program=evil log --show-signature`,
      `git -C ${o} -c gpg.ssh.program=evil show`, `git -C ${o} -c filter.x.clean=evil status`, `git -C ${o} -c filter.x.process=evil diff`,
      `git -C ${o} -c include.path=/tmp/x status`, `git -C ${o} -c includeIf.gitdir:/.path=/tmp/x status`, `git -C ${o} -c alias.st=!evil status`,
      `git -C ${o} -c Diff.External=evil diff`, `git --config-env=diff.external=X -C ${o} diff`, `git --config-env pager.diff=X -C ${o} diff`,
      `git -C ${o} -c credential.helper=evil status`, `git -C ${o} -c difftool.x.cmd=evil diff`, `git -C ${o} -c uploadpack.packObjectsHook=evil log`,
    ].map(shell));
  });

  test('Porting AC-12: git grep -O and --open-files-in-pager on the folder are refused, attended and in a job', () => {
    const o = slash(orig);
    refusedAll([`git -C ${o} grep -Oevil x`, `git -C ${o} grep -O x`, `git -C ${o} grep -nO x`, `git -C ${o} grep --open-files-in-pager=evil x`, `git -C ${o} grep --open-files-in-pager x`, `cd ${o} && git grep -Oevil x`].map(shell));
  });

  test('Porting AC-12: format-patch and archive writing their output into the folder are refused, attended and in a job', () => {
    const o = slash(orig);
    refusedAll([
      `git format-patch -o ${o}/patches HEAD~1`, `git format-patch -o${o}/patches HEAD~1`, `git format-patch --output-directory=${o}/patches HEAD~1`,
      `git format-patch --output-directory ${o}/patches HEAD~1`, `git archive -o ${o}/x.zip HEAD`,
    ].map(shell));
  });

  test('Porting AC-12: control: plain reading commands on the folder, a setting that runs nothing, grep without -O and format-patch outside the folder pass', () => {
    const o = slash(orig);
    passAll([
      `git -C ${o} log`, `git -C ${o} diff HEAD`, `git -C ${o} grep -n foo`, `git -C ${o} grep -e Oops`, `git -C ${o} show HEAD`, `git -c color.ui=never -C ${o} diff`,
      `git -c diff.external=x diff`, `git format-patch -o ${slash(join(dir, 'artifacts'))} HEAD~1`,
    ].map(shell));
  });
});

describe('Porting correction pass: git.exe on a protected branch, and a path in its MSYS form on a protected branch (AC-11, AC-12)', () => {
  let kit;
  let main;
  before(() => {
    kit = kitCopy();
    main = guardedProject(kit, { branch: 'main' });
  });
  after(cleanup);

  test('Porting AC-12: git.exe commit and push on a protected branch are refused like git commit, in Bash and in PowerShell, attended and in a job', () => {
    for (const command of ['git.exe commit -m x', 'GIT.exe commit -m x', 'Git push', 'git.EXE push origin HEAD']) {
      for (const input of [shell(command), powershell(command)]) {
        for (const job of [false, true]) {
          const run = guardRun(main, input, { job });
          assert.equal(run.status, 2, `${input.tool_name}: ${command} on main not refused (job: ${job}): ${run.stdout}`);
          assert.match(run.stderr, /protected branch/);
        }
      }
    }
  });

  test('Porting AC-12: git.exe add in a review agent is refused like git add', () => {
    const run = guardRun(main, { ...shell('git.exe add .'), agent_type: 'spec-reviewer' });
    assert.equal(run.status, 2, run.stdout);
    assert.match(run.stderr, /the spec-reviewer agent reviews/);
  });

  test('Porting AC-11: Write, Edit and NotebookEdit of a project file written in its MSYS form are judged as the native path on Windows', () => {
    for (const prefix of ['', '/cygdrive', '/mnt']) {
      for (const tool of ['Write', 'Edit', 'NotebookEdit']) {
        for (const job of [false, true]) {
          const source = guardRun(main, call(tool, msysForm(join(main, 'src', 'App.cs'), prefix)), { job });
          const spec = guardRun(main, call(tool, msysForm(join(main, '_specs', 'X', 'spec.md'), prefix)), { job });
          if (WINDOWS) {
            assert.equal(source.status, 2, `${tool} of ${prefix}/<drive>/.../src/App.cs on main not refused (job: ${job})`);
            assert.match(source.stderr, /protected branch and src\/App\.cs is not one of Claude's own files/);
            assert.equal(spec.status, 2, `${tool} of a spec in its MSYS form on main not refused (job: ${job})`);
            assert.match(spec.stderr, /protected branch/);
          } else {
            assert.doesNotMatch(source.stderr, /protected branch/, 'elsewhere the MSYS form names another folder');
          }
          const own = guardRun(main, call(tool, msysForm(join(main, 'CLAUDE.md'), prefix)), { job });
          assert.equal(own.status, 0, `${tool} of CLAUDE.md in its MSYS form refused: ${own.stderr}`);
        }
      }
    }
  });

  test('Porting AC-11: control: the verdicts for native paths are unchanged', () => {
    const source = guardRun(main, call('Write', join(main, 'src', 'App.cs')));
    assert.equal(source.status, 2);
    assert.match(source.stderr, /protected branch and src\/App\.cs is not one of Claude's own files/);
    assert.equal(guardRun(main, call('Write', join(main, 'CLAUDE.md'))).status, 0);
    assert.equal(guardRun(main, call('Write', 'CLAUDE.md')).status, 0);
    assert.equal(guardRun(main, call('Write', join(main, '_port', 'roadmap.md'))).status, 0);
  });
});

describe('Porting fix pass: the parity reviewer keeps its limits whatever reviewAgents lists (AC-30)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const AGENT = 'parity-reviewer';

  test('Porting AC-30: with reviewAgents in the config that does not list parity-reviewer, its git refusal holds and its report passes', () => {
    const dir = guardedProject(kit);
    const configFile = join(dir, '.claude/spec-driven.json');
    writeFileSync(configFile, JSON.stringify({ ...JSON.parse(readFileSync(configFile, 'utf8')), reviewAgents: ['spec-critic', 'spec-reviewer'] }, null, 2));
    for (const job of [false, true]) {
      const run = guardRun(dir, { ...shell('git checkout -- src'), agent_type: AGENT }, { job });
      assert.equal(run.status, 2, `git checkout is not refused (job: ${job}): ${run.stdout}`);
      assert.match(reasonOf(run.stderr), /the parity-reviewer agent reviews and does not run "git checkout"/);
      const report = guardRun(dir, call('Write', join(dir, REVIEWER_REPORT), AGENT), { job });
      assert.equal(report.status, 0, `its report is refused (job: ${job}): ${report.stderr}`);
    }
  });
});

// Fix pass after the final review, group B. Integration: the installed guard fed tool calls (AC-30) and the installed
// `scripts/port.mjs next` and `check --close` on the fixtures (AC-17, AC-32, AC-33, AC-36, AC-40). Unit: the texts of
// port-item, the porting rule and the note template (AC-31, AC-32).
describe('Porting fix pass: the parity reviewer writes only its own report (AC-30)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const AGENT = 'parity-reviewer';

  test('Porting AC-30: the reviewer writing another agent\'s report, or a report that is not an item\'s parity report, is refused', () => {
    const dir = guardedProject(kit);
    for (const rel of ['artifacts/PortingPack-reviewer-report.md', 'artifacts/PortingPack-critic-report.md', 'artifacts/P-1-parity-report.md', 'artifacts/P-001-report.md']) {
      for (const job of [false, true]) {
        const run = guardRun(dir, call('Write', join(dir, rel), AGENT), { job });
        assert.equal(run.status, 2, `${rel} is not refused (job: ${job}): ${run.stdout}`);
        assert.match(reasonOf(run.stderr), /the parity-reviewer agent changes no file: the only file it writes is its report, artifacts\/P-<nnn>-parity-report\.md/, `${rel}: ${run.stderr}`);
      }
    }
    for (const [agent, rel] of [['spec-reviewer', 'artifacts/PortingPack-reviewer-report.md'], ['spec-critic', 'artifacts/PortingPack-critic-report.md']]) {
      assert.equal(guardRun(dir, call('Write', join(dir, rel), agent)).status, 0, `${agent} can no longer write its report`);
    }
  });
});

describe('Porting fix pass: port-item checks that the reviewer changed nothing, and sets reviewed after the owner\'s validation (AC-31, AC-32)', () => {
  const review = () => sectionOf(textOf(PORT_ITEM), '## 5. The state');
  const says = (text, terms, what) => { for (const term of terms) assert.match(text, term, `${what}: ${term}`); };

  test('Porting AC-31: port-item records git status before the reviewer starts and after it answers, and discards the verdict when a path outside artifacts/ changed, naming the paths', () => {
    says(review(), [/record `git status --porcelain`/i, /run it again/i, /outside `artifacts\/`[^\n]*discard (its|the) verdict/i, /names? the paths that changed/i], 'port-item § 5');
  });

  test('Porting AC-32: once the owner\'s Walk-through line stands, the next port-item run on that item sets it reviewed; the owner does not set the state', () => {
    says(review(), [/owner's Walk-through line stands[^\n]*the next run of this skill on that item sets it `reviewed`/i, /the owner does not set the state/i], 'port-item § 5');
    says(sectionOf(textOf(PORT_ITEM), '## 1. Start'), [/`ported` item whose note holds NOT WALKED and the owner's Walk-through line/], 'port-item § 1');
    const rule = textOf('packs/porting/rules/porting.md');
    const br28 = rule.split(/\r?\n/).find((line) => line.startsWith('| BR-28 |')) ?? '';
    assert.match(br28, /the next `port-item` run on that item sets it `reviewed`; the owner does not set the state/, 'the rule\'s BR-28');
    assert.doesNotMatch(br28, /from then the item is `reviewed`/, 'the rule\'s BR-28 still leaves open who sets reviewed');
    assert.match(textOf('packs/porting/templates/port-note-template.md'), /by the owner", and the next port-item run on the item sets it reviewed/, 'the note template');
  });
});

describe('Porting fix pass: next and check --close (AC-17, AC-32, AC-33, AC-36, AC-40)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const NOT_WALKED = 'NOT WALKED, 2026-12-20, artifacts/P-001-parity-report.md';
  const closed = () => portTarget(kit, { review: 'reviewed', close: 'closed' }).dir;
  /** No item todo; P-001 ported, its note on NOT WALKED with the given Walk-through line (null: none). */
  const nothingTodo = (walk) => {
    const { dir } = portTarget(kit, { review: 'reviewed', roadmaps: 'nothing-left' });
    edit(dir, ROADMAP, item('P-001', 'State', 'ported'));
    edit(dir, NOTE, then(reviewLine('Verdict', NOT_WALKED), reviewLine('Walk-through', walk)));
    return dir;
  };

  test('Porting AC-32: with no item todo and an item waiting for the owner\'s manual validation, next exits 3 naming it (BR-29)', () => {
    const run = portRun(nothingTodo(null), 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^waiting: P-001 manual validation of its flows$/m);
    assert.match(run.output, /^- P-001: NOT WALKED: the owner walks its flows in both applications and writes the Walk-through line, by the owner$/m);
    assert.doesNotMatch(run.output, /nothing left to port/);
  });

  test('Porting AC-32: with no item todo and the owner\'s Walk-through line in place, next exits 4', () => {
    const run = portRun(nothingTodo(OWNERS_LINE), 'next');
    assert.equal(run.status, 4, run.output);
    assert.match(run.output, /^nothing left to port$/m);
  });

  test('Porting AC-33: an undecided question of the reference run is red at the close, naming it; check without --close stays green', () => {
    const dir = closed();
    edit(dir, REFERENCE_RUN, undecidedQuestion);
    const run = closeRun(dir);
    assert.equal(run.status, 1, `check --close is not red:\n${run.output}`);
    assert.match(run.output, /^port check: _port\/reference-run\.md: Q-2 is not answered$/m);
    checkGreen(dir, 'an undecided question of the reference run without --close');
  });

  test('Porting AC-36: a dropped item marked ⚠️ needs no Security review line; an accepted one still does', () => {
    const dir = closed();
    edit(dir, ROADMAP, then(item('P-004', 'Risk', ''), item('P-005', 'Risk', '⚠️'), securityLine(null)));
    closeGreen(dir, 'only a dropped item marked ⚠️ and no Security review line');
    edit(dir, ROADMAP, item('P-004', 'Risk', '⚠️'));
    assertCloseRed(dir, /security review of P-004 not recorded/);
  });

  test('Porting AC-17: deviation list: a wrong header is red, naming the expected header', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, (t) => t.replace('| Recommendation |', '| Advice |'));
    assertRed(dir, DEVIATIONS, /the table's header is not \| Id \| Item \| Kind \| What the original does \| What the port does instead \| Why \| Recommendation \| Decision \| Date \|/);
  });

  test('Porting AC-17: deviation list: a DEV id used twice is red, naming the id', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, deviation('DEV-2', 'Id', 'DEV-1'));
    assertRed(dir, DEVIATIONS, /id DEV-1 is used twice/);
  });

  test('Porting AC-40: a free item behind a waiting one while the reference run is not green: only the reference run\'s ids are listed', () => {
    const { dir, supply } = portTarget(kit, { roadmaps: 'skip-waiting' });
    edit(dir, REFERENCE_RUN, waitingRun(`${slash(supply)}.not-there-yet`));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^waiting: reference run, N-3$/m);
    assert.doesNotMatch(run.output, /DEV-1|P-001|^next:/m, 'the waiting item\'s reasons are listed while an item is free');
  });
});

// Fix pass after the final review, group C (texts). Unit: the kit's texts, one assertion per statement.
describe('Porting fix pass: the texts a user reads (AC-32, AC-36, AC-37, AC-45)', () => {
  const rule = () => textOf('packs/porting/rules/porting.md');
  const row = (id) => rule().split(/\r?\n/).find((line) => line.startsWith(`| ${id} |`)) ?? '';
  const NO_SECRET = /an env value of the reference gate \(`verify\.reference\.env`\) holds no secret; it names where the secret stands/i;

  test('Porting AC-37: BR-24 in the rule and the porting-dotnet harness section say an env value of the reference gate holds no secret', () => {
    assert.match(row('BR-24'), NO_SECRET, 'the rule\'s BR-24');
    assert.match(sectionOf(textOf(DOTNET_RULE), '## The parity harness'), NO_SECRET, 'the porting-dotnet harness section');
  });

  test('Porting AC-36: the rule\'s BR-22 asks no security review line for a dropped item', () => {
    assert.match(row('BR-22'), /red while an item that is not `dropped` is ⚠️ and that line is missing/);
  });

  test('Porting AC-32: the rule states BR-29 and BR-20, which the rule, port-item and the reviewer cite', () => {
    assert.match(row('BR-29'), /names no item while an item's note holds the verdict NOT WALKED without the owner's Walk-through line[^\n]*also when no item is `todo`/);
    assert.match(row('BR-20'), /`node scripts\/port\.mjs check --close` is red while[^\n]*a question \(the roadmap's or the reference run's\) is undecided/);
  });

  test('Porting AC-36: the close says what both full gates green are', () => {
    assert.match(sectionOf(rule(), '## The close'), /Both full gates green: the feature gate on the port and the reference gate over every parity test, run by the owner at the close/);
  });

  test('Porting AC-45: the note template no longer leaves the flows to the owner until the reviewer exists', () => {
    assert.doesNotMatch(textOf('packs/porting/templates/port-note-template.md'), /until the reviewer exists/i);
  });

  test('Porting AC-35: the README and the CHANGELOG say what holds for levels 1 and 2 without a process, and --evidence is dated 3.2.0', () => {
    assert.doesNotMatch(textOf('README.md').split(/\r?\n/)[4], /Version 3\.0\.0 keeps the workflow of 2\.1\.0/, 'README line 5 is stale');
    const changelog = textOf('CHANGELOG.md');
    const entry310 = changelog.slice(changelog.indexOf('## 3.1.0 ('), changelog.indexOf('## 3.0.1 ('));
    assert.doesNotMatch(entry310, /the guard and the runner keep their texts without a process\./, 'the 3.1.0 entry still says the texts are kept');
    assert.match(entry310, /at levels 1 and 2[^\n]*cite no rules file/i, 'the 3.1.0 entry does not say what changes at levels 1 and 2');
    assert.match(textOf('packs/dotnet-shared/scripts/mutation-check.mjs'), /--evidence <folder> \(kit 3\.2\.0,/);
  });

  test('Porting AC-35: CHANGELOG has a 3.3.1 entry above 3.3.0 for the fix pass after the final review, with upgrade notes', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf('## 3.3.1 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.3.0 ('), 'no 3.3.1 entry above 3.3.0');
    const entry = changelog.slice(at, changelog.indexOf('## 3.3.0 ('));
    for (const term of [/final review/i, /MSYS/, /subshell/i, /--output/, /parity-report/, /`next`/, /`check --close`/, /### Upgrade notes/]) assert.match(entry, term, `the 3.3.1 entry does not say ${term}`);
  });

  test('Porting AC-12: CHANGELOG has a 3.3.2 entry above 3.3.1 for the correction pass, with upgrade notes', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf('## 3.3.2 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.3.1 ('), 'no 3.3.2 entry above 3.3.1');
    const entry = changelog.slice(at, changelog.indexOf('## 3.3.1 ('));
    for (const term of [/PowerShell/, /git\.exe/, /Push-Location/, /MSYS/, /diff\.external/, /-O/, /format-patch/, /### Upgrade notes/]) assert.match(entry, term, `the 3.3.2 entry does not say ${term}`);
  });
});

// Porting slice 17: the lessons of the Deskizr port, the first real port (kit 3.4.0, AC-46 to AC-54). Integration: the
// installer's update mode on installed fixtures of an older kit (AC-47), the installed guard on an unborn protected
// branch (AC-48), the installed `scripts/port.mjs` on the fixtures (AC-51, AC-52). Unit: the texts.
const NEW_VERSION = '3.4.0';
const SKILL_OF = (name) => `packs/porting/skills/${name}/SKILL.md`;
const ruleRow = (id) => {
  const found = textOf('packs/porting/rules/porting.md').split(/\r?\n/).filter((line) => line.startsWith(`| ${id} |`));
  assert.equal(found.length, 1, `the rule has ${found.length} rows for ${id}`);
  return found[0];
};
const mustSay = (text, terms, what) => { for (const term of terms) assert.match(text, term, `${what} does not say ${term}`); };
/** The text of run-reference before its first numbered section. */
const runReferenceTop = () => textOf(SKILL_OF('run-reference')).split(/^## 1\. /m)[0];
const NETWORK_TOOLS = new RegExp(`\\b${['cu', 'rl'].join('')}\\b|Invoke-WebRequest`);

describe('Porting slice 17: the security review is Claude Code\'s built-in command (AC-46)', () => {
  const BUILT_IN = [/`security-review` command built into Claude Code \(`\/security-review`\)/, /not installed by the kit/i];
  const NEEDS = [/git remote set-head origin -a/, /against (that|the remote's default) branch/i];
  const BY_HAND = [/cannot run/i, /by hand/i, /owner decides/i, /same[^\n]*Security review[^\n]*line|Security review line[^\n]*same/i];

  test('Porting AC-46: BR-22 names the built-in command, what it needs and what to do when it cannot run', () => {
    mustSay(ruleRow('BR-22'), [...BUILT_IN, ...NEEDS, ...BY_HAND], 'BR-22');
  });

  test('Porting AC-46: the close step and phase 7 name the built-in command', () => {
    const close = sectionOf(textOf('packs/porting/rules/porting.md'), '## The close');
    mustSay(close, [...BUILT_IN, /git remote set-head origin -a/, /by hand/i], 'the close');
    mustSay(ruleRow('7. Close'), [/`\/security-review`/, /built in/i], 'phase 7');
  });

  test('Porting AC-46: no text of the porting pack calls it a skill', () => {
    for (const source of packSources(KIT, 'porting')) assert.doesNotMatch(source.text, /`security-review` skill|security-review skill/, `${source.rel} calls the security review a skill`);
  });

  test('Porting AC-46: the README names the built-in command, what it needs and the review by hand', () => {
    const readme = textOf('README.md');
    const port = readme.slice(readme.indexOf('#### The porting process'), readme.indexOf('#### The mutation check'));
    mustSay(port, [...BUILT_IN, /git remote set-head origin -a/, /by hand/i], 'the README\'s porting process');
    assert.doesNotMatch(port, /`security-review` skill/);
  });
});

describe('Porting slice 17: the installer updates a project in place (AC-47)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  /** A kit copy that plays an older kit: version 3.3.2, without the run-reference skill and with an older port.mjs. */
  function olderKit() {
    const old = kitCopy();
    const rules = join(old, '.claude/rules/spec-driven.md');
    writeFileSync(rules, readFileSync(rules, 'utf8').replace(/spec-driven-kit \d+\.\d+\.\d+/, 'spec-driven-kit 3.3.2'));
    const packJson = join(old, 'packs/porting/pack.json');
    const pack = JSON.parse(readFileSync(packJson, 'utf8'));
    pack.skills = pack.skills.filter((name) => name !== 'run-reference');
    writeFileSync(packJson, JSON.stringify(pack, null, 2));
    rmSync(join(old, 'packs/porting/skills/run-reference'), { recursive: true, force: true });
    const script = join(old, 'packs/porting/scripts/port.mjs');
    writeFileSync(script, `${readFileSync(script, 'utf8')}\n// an older port.mjs\n`);
    return old;
  }
  const PORT_PACKS = 'porting,porting-dotnet,dotnet-shared';
  const checklist = (stdout) => {
    const at = stdout.indexOf('To do by hand');
    assert.notEqual(at, -1, `no checklist:\n${stdout}`);
    return stdout.slice(at);
  };
  const escapeDots = (version) => version.replace(/\./g, '\\.');

  test('Porting AC-47: update on a port installed by an older kit keeps the level and the packs, adds what is new, updates what changed, records the version', () => {
    const dir = project();
    const first = install(olderKit(), 'apply', dir, '--level', '2', '--packs', PORT_PACKS);
    assert.equal(first.status, 0, first.output);
    assert.equal(record(dir).kitVersion, '3.3.2', 'the fixture is not an older install');
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    const rec = record(dir);
    assert.equal(rec.level, 2);
    assert.deepEqual(rec.packs, PORT_PACKS.split(','));
    assert.equal(rec.kitVersion, KIT_NOW); // the kit's current version (3.4.0, then 3.5.0, 3.5.1, 3.6.0, 3.6.1, now 3.7.0)
    assert.equal(rows(run.stdout)['.claude/skills/run-reference/SKILL.md'], 'add', run.stdout);
    assert.equal(rows(run.stdout)['scripts/port.mjs'], 'update', run.stdout);
  });

  test('Porting AC-47: update ends with a checklist of what is left by hand: the upgrade notes since the recorded version, the missing Pack values, a kept file, a new session', () => {
    const dir = project();
    assert.equal(install(olderKit(), 'apply', dir, '--level', '2', '--packs', PORT_PACKS).status, 0);
    writeFileSync(join(dir, 'CLAUDE.md'), '# Deskizr\n\n## Project settings\n\n### Pack values\n\n- **Reference source**: `C:/x/orig @ 0123456789012345678901234567890123456789`\n');
    const kept = '.claude/templates/port-roadmap-template.md';
    writeFileSync(join(dir, kept), `${read(dir, kept)}\nThe project's own line.\n`);
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    const list = checklist(run.stdout);
    assert.match(list, new RegExp(`^To do by hand \\(kit ${escapeDots(KIT_NOW)}, from 3\\.3\\.2\\):$`, 'm'));
    assert.match(list, new RegExp(`^- \\[ \\] ${escapeDots(NEW_VERSION)}: `, 'm'), 'the upgrade notes of the new version are not listed');
    assert.doesNotMatch(list, /^- \[ \] 3\.3\.[0-2]: /m, 'an upgrade note of the recorded version or older is listed');
    for (const label of ['Port folder', 'Port branch', 'Stacks', 'Reference run folder', 'Test projects', 'Mutation threshold']) {
      assert.match(list, new RegExp(`^- \\[ \\] CLAUDE\\.md § Project settings: write the Pack value \\*\\*${label}\\*\\*`, 'm'), `the missing Pack value ${label} is not listed`);
    }
    assert.doesNotMatch(list, /Pack value \*\*Reference source\*\*/, 'a Pack value already written is listed');
    assert.match(list, new RegExp(`^- \\[ \\] ${escapeDots(kept)}: `, 'm'), 'the kept file is not listed');
    assert.match(list, /^- \[ \] start a new Claude Code session in the project/m);
    assert.match(list, /^- \[ \] run `node \.claude\/hooks\/verify\.mjs`/m);
  });

  test('Porting AC-47: the checklist lists the Pack values of installed packs only', () => {
    const dir = project();
    assert.equal(install(olderKit(), 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    const list = checklist(run.stdout);
    assert.match(list, /Pack value \*\*Port folder\*\* of pack porting/, 'a missing Pack value of the installed pack is not listed');
    for (const label of ['Test projects', 'Mutation threshold']) assert.doesNotMatch(list, new RegExp(`Pack value \\*\\*${label}\\*\\*`), `${label}, of a pack not installed, is listed`);
  });

  test('Porting correction: the checklist leaves out the upgrade note that says to run the update, just run', () => {
    const dir = project();
    assert.equal(install(olderKit(), 'apply', dir, '--level', '2', '--packs', PORT_PACKS).status, 0);
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    const list = checklist(run.stdout);
    // PortLessons BR-17 (3.21.0): left out only when running the update is all the note says; a note that goes on with a
    // step by hand is listed whole (AC-14), so the checklist may name the command inside such a note.
    const onlyTheUpdate = list.split(/\r?\n/).filter((line) => line.startsWith('- [ ] ') && line.replace(/ \(the same note in [\d., ]+\)$/, '')
      .split(/(?<=;)\s+|(?<=\.)\s+(?=[A-Z`*])/).every((clause) => /node tools\/install\.mjs update/.test(clause)));
    assert.deepEqual(onlyTheUpdate, [], 'the checklist tells the person only to run the update just run');
    assert.match(list, new RegExp(`^- \\[ \\] ${escapeDots(NEW_VERSION)}: `, 'm'), 'the other upgrade notes of 3.4.0 are gone too');
  });

  test('Porting AC-47: update on the installed 2.1.0 fixture keeps level 3 without packs and lists the upgrade notes of every later version', () => {
    const dir = project('project-2.1.0');
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    assert.equal(record(dir).level, 3);
    assert.deepEqual(record(dir).packs, []);
    const list = checklist(run.stdout);
    for (const version of ['2.4.0', '3.3.2', NEW_VERSION]) assert.match(list, new RegExp(`^- \\[ \\] ${escapeDots(version)}: `, 'm'), `the upgrade notes of ${version} are not listed`);
    assert.doesNotMatch(list, /^- \[ \] 2\.1\.0: /m);
  });

  test('Porting AC-47: update without a recorded install, or with --level, --packs or --manual-skills, is refused and writes nothing', () => {
    const empty = project();
    const none = install(kit, 'update', empty);
    assert.equal(none.status, 1, none.output);
    assert.match(none.output, /nothing of the kit is recorded in .+: run \/setup/);
    assert.deepEqual(readdirSync(empty), []);
    const dir = project('project-2.1.0');
    const before = tree(dir);
    for (const options of [['--level', '2'], ['--packs', 'dotnet-shared'], ['--manual-skills']]) {
      const run = install(kit, 'update', dir, ...options);
      assert.equal(run.status, 1, run.output);
      assert.match(run.output, /update keeps the recorded level, options and packs: use apply to change them/);
    }
    assert.deepEqual(tree(dir), before, 'a refused update wrote');
  });

  test('Porting AC-47: the setup skill and the README name the update mode and its checklist', () => {
    mustSay(textOf('.claude/skills/setup/SKILL.md'), [/`node tools\/install\.mjs update <project>`/, /checklist/i], 'the setup skill');
    mustSay(textOf('README.md'), [/`node tools\/install\.mjs update \.\.\/my-project`/, /checklist/i], 'the README');
  });
});

describe('Porting slice 17: the first commit on an unborn protected branch (AC-48)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-48: on main without a commit the guard lets the first commit pass (asked attended, silent in a job); with a commit it refuses', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    writeFileSync(join(dir, '.claude/spec-driven.json'), JSON.stringify({ specsDir: '_specs', protectedBranches: ['main'], process: PROCESS, readOnlyDirs: [], verify: { commands: [] } }));
    gitIn(dir, ['init', '-q', '-b', 'main']);
    const attended = guardRun(dir, shell('git commit -m "the set-up"'));
    assert.equal(attended.status, 0, attended.stderr);
    assert.equal(attended.decision, 'ask', 'the first commit is not put to the user');
    const job = guardRun(dir, shell('git commit -m "the set-up"'), { job: true });
    assert.equal(job.status, 0, job.stderr);
    assert.equal(job.stdout.trim(), '', 'the first commit is not passed in a job');
    gitIn(dir, ['commit', '-q', '--allow-empty', '-m', 'the set-up']);
    assert.equal(guardRun(dir, shell('git commit -m x'), { job: true }).status, 2, 'the second commit on main is not refused');
  });

  test('Porting AC-48: the setup skill, the spec-driven rules and the porting rule say the first commit on an unborn protected branch passes, as intended', () => {
    const FIRST = [/unborn/i, /first commit[^\n]*passes|passes[^\n]*first commit/i, /set-?up commit of an empty project/i];
    mustSay(sectionOf(textOf('.claude/skills/setup/SKILL.md'), '## 10. Report and hand back'), FIRST, 'the setup skill\'s report');
    assert.doesNotMatch(textOf('.claude/skills/setup/SKILL.md'), /Claude does not commit on the protected branch\)/, 'the setup skill still says Claude does not commit there, without the first commit');
    mustSay(sectionOf(textOf('.claude/rules/spec-driven.md'), '## Commit and push'), FIRST, 'the spec-driven rules\' Commit and push');
    mustSay(textOf('packs/porting/rules/porting.md'), FIRST, 'the porting rule');
  });
});

describe('Porting slice 17: phases 1 to 3 share the branch port/reference-run (AC-49)', () => {
  test('Porting AC-49: BR-11 names the branch of the reference run, the analysis and the roadmap', () => {
    mustSay(ruleRow('BR-11'), [/the reference run, the analysis and the roadmap share one branch, `port\/reference-run`/], 'BR-11');
  });

  for (const name of ['run-reference', 'analyse-source', 'plan-roadmap']) {
    test(`Porting AC-49: ${name} works on the branch port/reference-run`, () => {
      const branch = textOf(SKILL_OF(name)).split(/\r?\n/).find((line) => /Branch \(BR-11\)/.test(line));
      assert.ok(branch, `${name} has no Branch step`);
      assert.match(branch, /`port\/reference-run`/, `${name} does not name the branch`);
    });
  }

  test('Porting AC-49: the Project settings template and the setup skill name it next to the item pattern', () => {
    const line = textOf('.claude/templates/project-settings.md').split(/\r?\n/).find((l) => l.startsWith('- **Port branch**:'));
    assert.match(line, /`port\/reference-run`/);
    const port = sectionOf(textOf('.claude/skills/setup/SKILL.md'), '## 5. Ask').split(/\r?\n/).find((l) => l.trimStart().startsWith('- `porting`'));
    assert.match(port, /\*\*Port branch\*\*[^\n]*`port\/reference-run`/);
  });
});

describe('Porting slice 17: run-reference unattended, and a smoke check without a network tool (AC-50)', () => {
  test('Porting AC-50: at its top run-reference says what an unattended run does and that build, start and smoke check are run attended', () => {
    mustSay(runReferenceTop(), [/`ZYGGY_JOB`/, /outside the project/i, /local network/i, /reads?[^\n]*writes? the scripts and the needs[^\n]*records? the questions[^\n]*stops?/i,
      /build, start and smoke check[^\n]*attended/i], 'the top of run-reference');
  });

  test('Porting AC-50: the porting-dotnet guideline names a Node fetch script for the smoke check, no network command line tool', () => {
    const guideline = textOf('packs/porting-dotnet/rules/porting-dotnet-framework.md');
    const smoke = guideline.split(/\r?\n/).find((line) => line.startsWith('The Smoke check'));
    assert.ok(smoke, 'no Smoke check line');
    mustSay(smoke, [/`node _port\/reference\/smoke\.mjs`/, /`fetch`/], 'the Smoke check line');
    assert.doesNotMatch(guideline, NETWORK_TOOLS, 'the guideline still names a network command line tool');
  });
});

describe('Porting slice 17: the states scripted and off in the original (AC-51)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const SCRIPT = '_port/reference/reset.mjs';
  const putScript = (dir) => { mkdirSync(join(dir, '_port/reference'), { recursive: true }); writeFileSync(join(dir, SCRIPT), '// reset\n'); };
  const scripted = then(need('N-2', 'Where', `\`${SCRIPT}\` makes it from the original's own schema`), need('N-2', 'State', 'scripted'));
  const allTodo = then(...['P-000', 'P-001', 'P-004'].map((id) => item(id, 'State', 'todo')), item('P-005', 'Depends on', ''));
  const notRun = then(...['Build', 'Reset', 'Start', 'Smoke check', 'Stop'].map((label) => runLine(label, NOT_YET)), noProof);
  const scriptsNotRun = (line) => (t) => t.replace('## Proof', `## Scripts not run yet\n\n${line}\n\n## Proof`);

  test('Porting AC-51: a need scripted with its script under the port folder is no fault while every item is todo; it keeps items from starting and next names it', () => {
    const { dir } = portTarget(kit);
    putScript(dir);
    edit(dir, REFERENCE_RUN, then(scripted, notRun));
    assertRed(dir, ROADMAP, /P-001 is ported and the reference run is not green: .*N-2 is scripted and has not run.*/);
    edit(dir, ROADMAP, allTodo);
    checkGreen(dir, 'a scripted need while every item is todo');
    const next = portTarget(kit, { roadmaps: 'first-free' });
    putScript(next.dir);
    edit(next.dir, REFERENCE_RUN, then(scripted, notRun));
    const run = portRun(next.dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^waiting: reference run, N-2$/m);
    assert.match(run.output, /^- reference run: N-2 is scripted and has not run$/m);
  });

  const FAULTS = [
    ['a smoke check result while a need is scripted', (dir) => { putScript(dir); return scripted; }, /Proof: a smoke check result while N-2 is scripted/],
    ['scripted without its script', () => then(need('N-2', 'Where', 'a reset script'), need('N-2', 'State', 'scripted')), /N-2: scripted without its script under _port\/reference\/ in Where/],
    ['scripted with a script that does not exist', () => scripted, /N-2: the script `_port\/reference\/reset\.mjs` does not exist/],
    ['off in the original with a state other than provided', () => then(need('N-1', 'Where', 'off in the original: the key is empty'), need('N-1', 'State', 'stubbed')), /N-1: off in the original is provided, not stubbed/],
    ['off in the original supplied by the owner', () => need('N-3', 'Where', 'off in the original: the key is empty'), /N-3: off in the original is supplied by Claude, not owner/],
    ['a script not run yet whose command is recorded', () => scriptsNotRun('- **Build**: `node _port/reference/build.mjs`'), /Scripts not run yet: Build stands under Commands too; a command stands there only once it ran/],
    ['a script not run yet without a known label', () => scriptsNotRun('- **Deploy**: `node _port/reference/deploy.mjs`'), /Scripts not run yet: Deploy is not Build, Reset, Start, Smoke check or Stop/],
    ['a script not run yet without its command in backticks', () => then(runLine('Stop', NOT_YET), noProof, scriptsNotRun('- **Stop**: the stop script')), /Scripts not run yet: Stop is not a command in backticks/],
  ];
  for (const [what, change, fault] of FAULTS) {
    test(`Porting AC-51: ${what} is red, naming the fault`, () => {
      const target = portTarget(kit);
      edit(target.dir, REFERENCE_RUN, change(target.dir));
      assertRed(target.dir, REFERENCE_RUN, fault);
    });
  }

  test('Porting AC-51: off in the original, provided by Claude, is green; a script not run yet whose command is not established is green while every item is todo', () => {
    const { dir } = portTarget(kit);
    edit(dir, REFERENCE_RUN, need('N-1', 'Where', 'off in the original: the telemetry key is empty in `Web/Startup.src`'));
    checkGreen(dir, 'a need off in the original');
    edit(dir, ROADMAP, allTodo);
    edit(dir, REFERENCE_RUN, then(runLine('Smoke check', NOT_YET), noProof, scriptsNotRun('- **Smoke check**: `node _port/reference/smoke.mjs`')));
    checkGreen(dir, 'a script not run yet');
  });

  test('Porting AC-51: the template, the skill and the rule name scripted, off in the original and the scripts not run yet', () => {
    const template = textOf('packs/porting/templates/port-reference-run-template.md');
    mustSay(template, [/scripted/, /off in the original/, /^## Scripts not run yet$/m], 'the template');
    assert.ok(template.indexOf('## Scripts not run yet') > template.indexOf('## Commands') && template.indexOf('## Scripts not run yet') < template.indexOf('## Proof'), 'Scripts not run yet does not stand between Commands and Proof');
    mustSay(textOf(SKILL_OF('run-reference')), [/`scripted`/, /off in the original/, /Scripts not run yet/], 'run-reference');
    mustSay(ruleRow('BR-25'), [/`scripted`/, /off in the original[^\n]*`provided`/], 'BR-25');
  });
});

describe('Porting slice 17: a green check is about form (AC-52)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-52: check green with a reference run that is not green prints one more line with the waits, and still exits 0', () => {
    const { dir, supply } = portTarget(kit);
    edit(dir, ROADMAP, then(...['P-000', 'P-001', 'P-004'].map((id) => item(id, 'State', 'todo')), item('P-005', 'Depends on', '')));
    edit(dir, REFERENCE_RUN, waitingRun(`${slash(supply)}.not-there-yet`));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
    assert.match(run.output, /^port check: the reference run is not green, waiting: reference run, N-3$/m);
    rmSync(join(dir, REFERENCE_RUN));
    assert.match(portRun(dir, 'check').output, /^port check: the reference run is not green, waiting: reference run$/m);
  });

  test('Porting AC-52: with a green reference run check prints no such line', () => {
    const { dir } = portTarget(kit);
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
    assert.doesNotMatch(run.output, /reference run is not green/);
  });

  test('Porting AC-52: next without a roadmap exits 1 and also names what the reference run waits for', () => {
    const { dir, supply } = portTarget(kit);
    rmSync(join(dir, ROADMAP));
    const green = portRun(dir, 'next');
    assert.equal(green.status, 1, green.output);
    assert.doesNotMatch(green.output, /^waiting:/m);
    edit(dir, REFERENCE_RUN, waitingRun(`${slash(supply)}.not-there-yet`));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /^port next: no roadmap at _port\/roadmap\.md: plan-roadmap writes it$/m);
    assert.match(run.output, /^waiting: reference run, N-3$/m);
    assert.match(run.output, /^- reference run: N-3 is waiting$/m);
  });

  test('Porting AC-52: run-reference says a green check is about form, and names the line', () => {
    mustSay(textOf(SKILL_OF('run-reference')), [/green check is about (the )?form/i, /the reference run is not green, waiting:/], 'run-reference');
  });
});

describe('Porting slice 17: where a generated test password stands (AC-53)', () => {
  const PASSWORD = [/test password/i, /Reference run folder/, /outside the project/i, /never in an artefact/i, /names? (the|its) place/i];
  test('Porting AC-53: BR-24 says where a generated test password stands', () => mustSay(ruleRow('BR-24'), PASSWORD, 'BR-24'));
  test('Porting AC-53: run-reference says where a generated test password stands', () => mustSay(textOf(SKILL_OF('run-reference')), PASSWORD, 'run-reference'));
});

describe('Porting slice 17: who fills each cost figure, and when (AC-54)', () => {
  const WHO = [/Start, End and Elapsed[^\n]*the skill/i, /agent cost[^\n]*job runner or the owner[^\n]*after/i, /owner time[^\n]*the owner[^\n]*green/i, /`check --close`|BR-20/];
  test('Porting AC-54: BR-9 says who fills each figure and when', () => mustSay(ruleRow('BR-9'), WHO, 'BR-9'));
  test('Porting AC-54: run-reference says who fills each figure of its cost and when', () => mustSay(sectionOf(textOf(SKILL_OF('run-reference')), '## 7. End'), WHO, 'run-reference\'s End'));
});

describe('Porting slice 17: the version and the changelog (AC-46 to AC-54)', () => {
  test('Porting AC-46 to AC-54: CHANGELOG has a 3.4.0 entry above 3.3.2 naming the nine lessons, with upgrade notes', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf(`## ${NEW_VERSION} (`);
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.3.2 ('), `no ${NEW_VERSION} entry above 3.3.2`);
    const entry = changelog.slice(at, changelog.indexOf('## 3.3.2 ('));
    for (const term of [/Deskizr/, /`\/security-review`/, /`node tools\/install\.mjs update/, /unborn/i, /`port\/reference-run`/, /`scripted`/, /off in the original/, /about form/i, /test password/i, /owner time/i, /### Upgrade notes/]) {
      assert.match(entry, term, `the ${NEW_VERSION} entry does not say ${term}`);
    }
  });

  test('Porting AC-46 to AC-54: the rules file and the plugin manifest carry 3.4.0, now 3.7.0', () => {
    // Slice 18 moves the kit to 3.5.0, the correction pass to 3.5.1, slice 19 to 3.6.0, its correction pass to 3.6.1, round 4 to 3.7.0: this test reads the kit's current version; the 3.4.0 changelog entry above stays.
    assert.match(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], new RegExp(`spec-driven-kit ${KIT_NOW.replace(/\./g, '\\.')}`));
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

// Porting slice 18: the lessons of the Deskizr port, round 2 (kit 3.5.0, AC-55 to AC-68), from its analyse-source and
// plan-roadmap runs. Integration: the installed `scripts/port.mjs` on the fixtures (AC-56 to AC-64, AC-66) and the
// installed guard on an unborn protected branch (AC-68). Unit: the texts.
const ROUND_2_VERSION = '3.5.0';
const PORTING_SKILLS = ['run-reference', 'analyse-source', 'plan-roadmap', 'port-item'];
const DOTNET_GUIDELINE = () => textOf('packs/porting-dotnet/rules/porting-dotnet-framework.md');
const INVENTORY_TEMPLATE_SRC = 'packs/porting/templates/port-inventory-template.md';
const ROADMAP_TEMPLATE_SRC = 'packs/porting/templates/port-roadmap-template.md';
const DEVIATIONS_TEMPLATE_SRC = 'packs/porting/templates/port-deviations-template.md';
const REFERENCE_RUN_TEMPLATE_SRC = 'packs/porting/templates/port-reference-run-template.md';
const PROJECT_COLUMNS = ['Id', 'Project', 'Kind', 'Size', 'Risk', 'Source'];
const FEATURE_COLUMNS = ['Id', 'Feature', 'What the user or the system can do', 'Size', 'Risk', 'Source'];
const inventoryProject = setCell(PROJECT_COLUMNS);
const feature = setCell(FEATURE_COLUMNS);
const allItemsTodo = then(...['P-000', 'P-001', 'P-004'].map((id) => item(id, 'State', 'todo')), item('P-005', 'Depends on', ''));
const referenceLine = (label, value) => (t) => t.replace(new RegExp(`^- \\*\\*${label}\\*\\*:.*$`, 'm'), `- **${label}**: ${value}`);
const seededLine = (value) => (t) => t.replace(/^(- \*\*Smoke check\*\*: 200 OK.*)$/m, `$1\n- **Seeded data**: ${value}`);
const inventoryCost = (label, value) => (t) => t.replace(new RegExp(`(## Cost[\\s\\S]*?^- \\*\\*${label}\\*\\*:).*$`, 'm'), `$1 ${value}`);

describe('Porting slice 18: the skills commit when the owner asks, in the session or in the job (AC-55)', () => {
  for (const name of PORTING_SKILLS) {
    test(`Porting AC-55: ${name} never commits on its own, and commits when the owner asks, in the session or in the text of the job`, () => {
      const text = textOf(SKILL_OF(name));
      mustSay(text, [/never commits on its own/i, /commits when the owner asks, in the session or in the text of the job the owner sent/i], name);
      assert.doesNotMatch(text, /Commit only when the owner asks/, `${name} keeps the old sentence`);
      assert.doesNotMatch(text, /after the owner's commit/, `${name} names the next skill after the owner's commit`);
    });
  }
  test('Porting AC-55: BR-11 says the same', () => mustSay(ruleRow('BR-11'), [/in the session or in the text of the job the owner sent/i], 'BR-11'));
});

describe('Porting slice 18: a source reference\'s lines exist in its file (AC-56)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-56: lines within the file, up to its last line, are green', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace('`Domain/Ticket.src:210`', '`Domain/Ticket.src:1-250`').replace('`Domain/Ticket.src:12`', '`Domain/Ticket.src:250`'));
    checkGreen(dir, 'references within the file');
  });

  const FAULTS = [
    ['inventory: an end beyond the file', INVENTORY, (t) => t.replace('`Domain/Ticket.src:210`', '`Domain/Ticket.src:200-251`'), /F-2: source path `Domain\/Ticket\.src:200-251` names line 251, and the file has 250 lines/],
    ['inventory: a single line beyond the file', INVENTORY, (t) => t.replace('`Domain/Ticket.src:12`', '`Domain/Ticket.src:999`'), /D-1: source path `Domain\/Ticket\.src:999` names line 999, and the file has 250 lines/],
    ['inventory: an end before the start', INVENTORY, (t) => t.replace('| `Jobs/Mailer.src` |', '| `Web/Controllers/TicketController.src:88-40` |'), /EP-2: source path `Web\/Controllers\/TicketController\.src:88-40` is no line range: it starts at line 1 or later and does not end before it starts/],
    ['inventory: line 0', INVENTORY, (t) => t.replace('`Domain/Ticket.src:12`', '`Domain/Ticket.src:0`'), /D-1: source path `Domain\/Ticket\.src:0` is no line range: it starts at line 1 or later and does not end before it starts/],
    ['inventory: lines of a folder', INVENTORY, (t) => t.replace('`Domain/Model/`', '`Domain/Model/:3`'), /D-1: source path `Domain\/Model\/:3` names lines of a folder/],
    ['reference run: a need\'s source', REFERENCE_RUN, (t) => t.replace('`Domain/Ticket.src:12`', '`Domain/Ticket.src:12-400`'), /N-2: source path `Domain\/Ticket\.src:12-400` names line 400, and the file has 250 lines/],
    ['port note: a behaviour\'s source', NOTE, (t) => t.replace('`Domain/Ticket.src:12-40`', '`Domain/Ticket.src:12-400`'), /Behaviour: row 1: `Domain\/Ticket\.src:12-400` names line 400, and the file has 250 lines/],
    ['port note: a source path', NOTE, (t) => t.replace('`Domain/Ticket.src`, `Domain/Model/`', '`Domain/Ticket.src:300`, `Domain/Model/`'), /Source paths: `Domain\/Ticket\.src:300` names line 300, and the file has 250 lines/],
    ['deviation list: what the original does', DEVIATIONS, (t) => t.replace('`Domain/Ticket.src:210`', '`Domain/Ticket.src:260`'), /DEV-1: source path `Domain\/Ticket\.src:260` names line 260, and the file has 250 lines/],
    ['deviation list: a file that does not exist', DEVIATIONS, (t) => t.replace('`Domain/Ticket.src:210`', '`Domain/Gone.src:210`'), /DEV-1: source path `Domain\/Gone\.src` does not exist in the original/],
  ];
  for (const [what, file, change, fault] of FAULTS) {
    test(`Porting AC-56: ${what} is red, naming the reference`, () => {
      const { dir } = portTarget(kit);
      edit(dir, file, change);
      assertRed(dir, file, fault);
    });
  }

  test('Porting AC-56: one fault line per bad reference', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace('`Domain/Ticket.src:210`', '`Domain/Ticket.src:300`').replace('`Domain/Ticket.src:12`', '`Domain/Ticket.src:301`'));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 1, run.output);
    assert.equal(run.output.split(/\r?\n/).filter((line) => /names line/.test(line)).length, 2, run.output);
  });
});

describe('Porting slice 18: angle brackets in code are no placeholder (AC-57)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-57: a placeholder\'s text inside a code span or a code block is no fault', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace('a ticket with its state and its comments', 'a ticket with its state, read as `IEnumerable<name>`')
      .replace('## Features', '```\nvar names = new List<name>();\n```\n\n## Features'));
    checkGreen(dir, 'angle brackets in code');
  });

  test('Porting AC-57: a placeholder outside code, and the template\'s own code span left as it is, are still red', () => {
    const outside = portTarget(kit);
    edit(outside.dir, INVENTORY, (t) => t.replace('| Submit a ticket |', '| <name> |'));
    assertRed(outside.dir, INVENTORY, /placeholder <name> still stands/);
    const kept = portTarget(kit);
    edit(kept.dir, INVENTORY, referenceLine('Commit', '`<the full commit>`'));
    assertRed(kept.dir, INVENTORY, /placeholder <the full commit> still stands/);
  });

  test('Porting AC-57: the skills that write artefacts, and the inventory template, say code is written in backticks', () => {
    for (const name of PORTING_SKILLS) mustSay(textOf(SKILL_OF(name)), [/code[^\n]*in backticks/i, /angle brackets[^\n]*no placeholder/i], name);
    // Kit 3.5.1: within one sentence, so that "read from its code ... in backticks" of another sentence does not stand in for it.
    mustSay(textOf(INVENTORY_TEMPLATE_SRC), [/\bcode\b[^.\n]*\bis written in backticks/i], 'the inventory template');
  });
});

describe('Porting slice 18: an id that is named must exist where it is defined (AC-58)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const FAULTS = [
    ['the inventory names a question it does not have', INVENTORY, (t) => t.replace('| Yes: port it as EP-2 |', '| Yes: port it as EP-2 (Q-18) |'), /Q-18 is named here and is not in _port\/inventory\.md: no artefact of the port holds a question Q-18: add it to the questions of _port\/inventory\.md, or correct the id/],
    ['the inventory names a feature it does not have', INVENTORY, (t) => t.replace('cookie sign-in on every page', 'cookie sign-in on every page, as F-9 needs'), /F-9 is named here and is not in _port\/inventory\.md/],
    ['the roadmap names a need the reference run does not have', ROADMAP, item('P-002', 'Why', 'the form and its validation, translated, once N-9 is there'), /N-9 is named here and is not in _port\/reference-run\.md/],
    ['the roadmap names a deviation the list does not have', ROADMAP, (t) => t.replace('DEV-1 waits for the owner.', 'DEV-1 and DEV-9 wait for the owner.'), /DEV-9 is named here and is not in _port\/deviations\.md/],
    ['the roadmap names a question it does not have', ROADMAP, item('P-002', 'Why', 'the form and its validation, translated (Q-7)'), /Q-7 is named here and is not in _port\/roadmap\.md: no artefact of the port holds a question Q-7: add it to the questions of _port\/roadmap\.md, or correct the id/],
    ['the roadmap names an inventory id the inventory does not have', ROADMAP, item('P-002', 'Why', 'the form, as X-4 does it'), /X-4 is named here and is not in _port\/inventory\.md/],
    ['the deviation list names a question the roadmap does not have', DEVIATIONS, deviation('DEV-3', 'Why', 'nobody reads the mail (Q-9)'), /Q-9 is named here and is not in _port\/roadmap\.md: no artefact of the port holds a question Q-9: add it to the questions of _port\/roadmap\.md, or correct the id/],
    ['the deviation list names an item the roadmap does not have', DEVIATIONS, deviation('DEV-2', 'Why', 'maintained by the platform, as P-009 shows'), /P-009 is named here and is not in _port\/roadmap\.md/],
    ['the reference run names a question it does not have', REFERENCE_RUN, need('N-1', 'Need', 'the build tools of the source stack (Q-5)'), /Q-5 is named here and is not in _port\/reference-run\.md: no artefact of the port holds a question Q-5: add it to the questions of _port\/reference-run\.md, or correct the id/],
    ['a port note names an item the roadmap does not have', NOTE, (t) => t.replace('## Lessons for the pack', '## Lessons for the pack\n\nP-042 will need the same store.\n'), /P-042 is named here and is not in _port\/roadmap\.md/],
  ];
  for (const [what, file, change, fault] of FAULTS) {
    test(`Porting AC-58: ${what} is red, naming the id`, () => {
      const { dir } = portTarget(kit);
      edit(dir, file, change);
      assertRed(dir, file, fault);
    });
  }

  test('Porting AC-58: an id that exists is green, and an id-like text in backticks is not read as an id', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace('cookie sign-in on every page', 'cookie sign-in on every page, with an `X-509` certificate (F-1, Q-1)'));
    edit(dir, DEVIATIONS, deviation('DEV-2', 'Why', 'maintained by the platform (P-004, Q-2)'));
    checkGreen(dir, 'ids that exist');
    edit(dir, INVENTORY, (t) => t.replace('an `X-509` certificate', 'an X-509 certificate'));
    assertRed(dir, INVENTORY, /X-509 is named here and is not in _port\/inventory\.md/);
  });

  test('Porting AC-58: BR-18 says an id that is named must exist, and an id-like text that is no id is written in backticks', () => {
    mustSay(textOf('packs/porting/rules/porting.md'), [/named[^\n]*not in the artefact that defines it|exists? in the artefact that defines it/i, /id-like|looks like an id/i], 'the porting rule');
  });
});

describe('Porting slice 18: the inventory\'s size and security flag (AC-59)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-59: the template\'s Projects and Features have Size and Risk, and the fixture with them is green', () => {
    const template = textOf(INVENTORY_TEMPLATE_SRC);
    assert.match(template, new RegExp(`^\\| ${PROJECT_COLUMNS.join(' \\| ')} \\|\\r?$`, 'm'), 'Projects has no Size and Risk');
    assert.match(template, new RegExp(`^\\| ${FEATURE_COLUMNS.join(' \\| ')} \\|\\r?$`, 'm'), 'Features has no Size and Risk');
    mustSay(template, [/\bS\b[^\n]*\bM\b[^\n]*\bL\b/, /⚠️[^\n]*risk area/i], 'the inventory template');
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, feature('F-1', 'Risk', '⚠️'));
    edit(dir, ROADMAP, item('P-002', 'Risk', '⚠️'));
    checkGreen(dir, 'a ⚠️ feature covered by a ⚠️ item');
  });

  const FAULTS = [
    ['a feature\'s size that is not S, M or L', feature('F-1', 'Size', 'XL'), /F-1: size XL is not S, M or L/],
    ['a project without a size', inventoryProject('PRJ-2', 'Size', ''), /PRJ-2: size {2}is not S, M or L/],
    ['a feature\'s risk that is not ⚠️ or empty', feature('F-2', 'Risk', 'yes'), /F-2: risk yes is not ⚠️ or empty/],
    ['the old Features table without Size and Risk', (t) => t.replace('| Id | Feature | What the user or the system can do | Size | Risk | Source |', '| Id | Feature | What the user or the system can do | Source |'), /Features: the table's header is not \| Id \| Feature \| What the user or the system can do \| Size \| Risk \| Source \|/],
  ];
  for (const [what, change, fault] of FAULTS) {
    test(`Porting AC-59: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      edit(dir, INVENTORY, change);
      assertRed(dir, INVENTORY, fault);
    });
  }

  test('Porting AC-59: an item that covers a ⚠️ row of the inventory and is not ⚠️ is red', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, feature('F-1', 'Risk', '⚠️'));
    assertRed(dir, ROADMAP, /P-002: covers F-1, which is ⚠️ in the inventory, and is not ⚠️/);
  });

  test('Porting AC-59: analyse-source writes the size and the risk, and plan-roadmap takes them from the inventory', () => {
    mustSay(textOf(SKILL_OF('analyse-source')), [/\bSize\b/, /\bRisk\b[^\n]*⚠️|⚠️[^\n]*\bRisk\b/], 'analyse-source');
    mustSay(textOf(SKILL_OF('plan-roadmap')), [/Size[^\n]*from the inventory|from the inventory[^\n]*Size/i, /⚠️[^\n]*row of the inventory|inventory[^\n]*⚠️/i], 'plan-roadmap');
  });
});

describe('Porting slice 18: the roadmap\'s Size column (AC-60)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-60: the template has a Size column after Class, with its meaning', () => {
    const template = textOf(ROADMAP_TEMPLATE_SRC);
    assert.match(template, new RegExp(`^\\| ${ITEM_COLUMNS.join(' \\| ')} \\|\\r?$`, 'm'), 'the Items header has no Size after Class');
    mustSay(template, [/\*\*S\*\*[^\n]*one session/i, /\*\*M\*\*/, /\*\*L\*\*/, /`-`[^\n]*Drop/], 'the roadmap template');
    mustSay(textOf(SKILL_OF('plan-roadmap')), [/\bSize\b[^\n]*S, M, L/], 'plan-roadmap');
  });

  const FAULTS = [
    ['a size that is not S, M, L or -', item('P-002', 'Size', 'XL'), /P-002: size XL is not S, M, L or -/],
    ['an empty size', item('P-002', 'Size', ''), /P-002: size {2}is not S, M, L or -/],
    ['a Drop with a size', item('P-005', 'Size', 'S'), /P-005: a Drop has size -, not S/],
    ['- for an item that is not a Drop', item('P-002', 'Size', '-'), /P-002: size - is for a Drop, the class is Port/],
    ['the old Items table without Size', (t) => t.replace('| Class | Size | Why |', '| Class | Why |'), /Items: the table's header is not \| # \| Item \| Covers \| Depends on \| Class \| Size \| Why \|.*/],
  ];
  for (const [what, change, fault] of FAULTS) {
    test(`Porting AC-60: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      edit(dir, ROADMAP, change);
      assertRed(dir, ROADMAP, fault);
    });
  }
});

describe('Porting slice 18: a deviation that spans items, or the whole port (AC-61)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const portWide = (decision, date = '') => (t) => `${t.trimEnd()}\n| DEV-4 | all | Change | accepts a form post without a token (\`Web/Startup.src\`) | every state change is protected against request forgery | the platform does it by default | approve: safer, and no user sees it | ${decision} | ${date} |\n`;
  const twoItems = (t) => `${t.trimEnd()}\n| DEV-4 | P-002, P-003 | Change | shows the ticket number as typed (\`Domain/Ticket.src:12\`) | shows it with its prefix | one format | approve: the owner asked for it | open | |\n`;

  test('Porting AC-61: a row naming two items, listed by both, is green; next lists it once with both items', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, twoItems);
    edit(dir, ROADMAP, then(item('P-002', 'Deviations', 'DEV-4'), item('P-003', 'Deviations', 'DEV-1, DEV-4')));
    checkGreen(dir, 'a deviation of two items');
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^- DEV-4: open, holds back P-002, P-003$/m);
    assert.equal(run.output.split(/\r?\n/).filter((line) => line.includes('DEV-4: open')).length, 1, run.output);
  });

  test('Porting AC-61: an open port-wide deviation holds back every item; approved, next names the first free item', () => {
    const checked = portTarget(kit);
    edit(checked.dir, DEVIATIONS, portWide('open'));
    edit(checked.dir, ROADMAP, allItemsTodo);
    checkGreen(checked.dir, 'an open port-wide deviation while every item is todo');
    const { dir } = portTarget(kit, { roadmaps: 'first-free' });
    edit(dir, DEVIATIONS, portWide('open'));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^waiting: DEV-4$/m);
    assert.match(run.output, /^- DEV-4: open, holds back every item$/m);
    edit(dir, DEVIATIONS, then(deviation('DEV-4', 'Decision', 'approved'), deviation('DEV-4', 'Date', '2026-12-06')));
    const free = portRun(dir, 'next');
    assert.equal(free.status, 0, free.output);
    assert.match(free.output, /^next: P-000 /m);
  });

  test('Porting AC-61: an item beyond todo while a port-wide deviation is open is red; a rejected one is history', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, portWide('open'));
    assertRed(dir, ROADMAP, /P-001: state ported with deviation DEV-4 not approved/);
    edit(dir, DEVIATIONS, then(deviation('DEV-4', 'Decision', 'rejected'), deviation('DEV-4', 'Date', '2026-12-06')));
    checkGreen(dir, 'a rejected port-wide deviation');
  });

  const FAULTS = [
    ['a named item that does not list it', ROADMAP, twoItems, item('P-003', 'Deviations', 'DEV-1, DEV-4'), /P-002: deviation DEV-4 names it and is not in its Deviations/],
    ['an item that lists a deviation that does not name it', ROADMAP, (t) => t, item('P-002', 'Deviations', 'DEV-2'), /P-002: deviation DEV-2 does not name it: add P-002 to the Item cell of DEV-2, or take DEV-2 out of the Deviations cell of P-002/],
    ['an unknown item in the list', DEVIATIONS, deviation('DEV-2', 'Item', 'P-004, P-099'), (t) => t, /DEV-2: item P-099 is no roadmap item/],
  ];
  for (const [what, faultFile, devChange, roadmapChange, fault] of FAULTS) {
    test(`Porting AC-61: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      edit(dir, DEVIATIONS, devChange);
      edit(dir, ROADMAP, roadmapChange);
      assertRed(dir, faultFile, fault);
    });
  }

  test('Porting AC-61: the template, the rule and plan-roadmap say how a row names several items or all of them', () => {
    const ITEMS = [/several[^\n]*comma/i, /`all`/, /port-wide|whole port/i];
    mustSay(textOf(DEVIATIONS_TEMPLATE_SRC), ITEMS, 'the deviation template');
    mustSay(ruleRow('BR-3'), [...ITEMS, /decided once/i, /waits for each open deviation that names it/i], 'BR-3');
    mustSay(textOf(SKILL_OF('plan-roadmap')), [...ITEMS, /Deviations cell/], 'plan-roadmap');
  });
});

describe('Porting slice 18: what an item covers is in the inventory (AC-62)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-62: a Drop of a whole project covers its PRJ id, and is green', () => {
    // Kit 3.5.1: PRJ-2 (Domain/) was covered here, a project D-1 and F-2 refer to, which Data does not allow; the
    // project is now Setup/, which no other row of the inventory refers to.
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, setupProject);
    edit(dir, ROADMAP, item('P-005', 'Covers', 'EP-2, PRJ-3'));
    checkGreen(dir, 'a Drop covering a project');
  });

  const FAULTS = [
    ['a project id the inventory does not have', item('P-005', 'Covers', 'EP-2, PRJ-9'), /P-005: covers PRJ-9, which is not in the inventory/],
    ['a feature id the inventory does not have', item('P-002', 'Covers', 'F-1, EP-1, F-9'), /P-002: covers F-9, which is not in the inventory/],
    ['harness on an item other than the first', item('P-002', 'Covers', 'F-1, EP-1, harness'), /P-002: covers harness, which only the first item covers/],
  ];
  for (const [what, change, fault] of FAULTS) {
    test(`Porting AC-62: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      edit(dir, ROADMAP, change);
      assertRed(dir, ROADMAP, fault);
    });
  }

  test('Porting AC-62: plan-roadmap and the template say what a Drop of a whole project covers', () => {
    const WHOLE = [/Drop[^\n]*whole project[^\n]*`PRJ-`|`PRJ-`[^\n]*whole project/i];
    mustSay(textOf(SKILL_OF('plan-roadmap')), WHOLE, 'plan-roadmap');
    mustSay(textOf(ROADMAP_TEMPLATE_SRC), WHOLE, 'the roadmap template');
  });
});

describe('Porting slice 18: the analysis cost stands in the inventory (AC-63)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-63: the template has a Cost section, and the inventory without it is red', () => {
    mustSay(sectionOf(textOf(INVENTORY_TEMPLATE_SRC), '## Cost'), [/^- \*\*Start\*\*:/m, /^- \*\*End\*\*:/m, /^- \*\*Elapsed\*\*:/m, /^- \*\*Agent cost\*\*: pending\r?$/m, /^- \*\*Owner time\*\*: pending\r?$/m], 'the inventory template\'s Cost');
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace(/## Cost[\s\S]*$/, ''));
    assertRed(dir, INVENTORY, /section ## Cost is missing/);
  });

  test('Porting AC-63: a figure of the inventory\'s Cost in the wrong form is red', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, inventoryCost('Elapsed', '70 minutes'));
    assertRed(dir, INVENTORY, /Cost: Elapsed `70 minutes` is not hours and minutes, pending or not recorded/);
  });

  test('Porting AC-63: cost and check --close read the analysis figures from the inventory', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, then(phaseCost('analyse', 'Agent cost', 'pending'), phaseCost('analyse', 'Owner time', '')));
    const run = portRun(dir, 'cost');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^analyse: agent cost 2\.40 USD, elapsed 1h 10m, owner time 0h 15m$/m);
    assert.doesNotMatch(run.output, /^- analyse /m);
    edit(dir, INVENTORY, inventoryCost('Agent cost', 'pending'));
    assert.match(portRun(dir, 'cost').output, /^- analyse Agent cost: pending$/m);
    const closed = portTarget(kit, { review: 'reviewed', close: 'closed' }).dir;
    edit(closed, ROADMAP, phaseCost('analyse', 'Agent cost', 'pending'));
    closeGreen(closed, 'the analysis figure in the inventory');
    edit(closed, INVENTORY, inventoryCost('Agent cost', 'pending'));
    assertCloseRed(closed, /analyse Agent cost is pending/);
  });

  test('Porting AC-63: analyse-source writes its cost into the inventory, and plan-roadmap reads it from there', () => {
    mustSay(textOf(SKILL_OF('analyse-source')), [/Cost section of the inventory|inventory's Cost/i], 'analyse-source');
    mustSay(textOf(SKILL_OF('plan-roadmap')), [/`analyse`[^\n]*from the Cost section of `_port\/inventory\.md`/], 'plan-roadmap');
    assert.doesNotMatch(textOf(SKILL_OF('plan-roadmap')), /from `analyse-source`'s final answer/, 'plan-roadmap still reads the final answer');
  });
});

describe('Porting slice 18: next says what the owner must decide, then the first item in line (AC-64)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-64: each open deviation and question once, then the first item in line and what it waits for', () => {
    const { dir } = portTarget(kit, { roadmaps: 'none-free' });
    edit(dir, ROADMAP, item('P-004', 'Why', 'the same cookie code, translated, once Q-2 is answered'));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.deepEqual(run.output.split(/\r?\n/).filter(Boolean), [
      'waiting: DEV-1, P-001, Q-2',
      'to decide by the owner:',
      '- DEV-1: open, holds back P-003',
      '- Q-2: undecided, holds back P-004',
      'first in line: P-002 a user submits a ticket',
      '- P-002: dependency P-001 is ported',
    ]);
  });

  test('Porting AC-64: an item whose row names an undecided question waits for it', () => {
    const { dir } = portTarget(kit, { roadmaps: 'first-free' });
    edit(dir, ROADMAP, then((t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-2 | Keep the old ticket numbers? | Yes | | |\n'), item('P-000', 'Why', 'the harness every later item needs (Q-2)')));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^- Q-2: undecided, holds back P-000$/m);
    assert.match(run.output, /^first in line: P-000 /m);
    assert.match(run.output, /^- P-000: question Q-2 is undecided$/m);
  });

  test('Porting AC-64: the porting rule says what the waiting output holds', () => {
    mustSay(textOf('packs/porting/rules/porting.md'), [/to decide by the owner/, /first in line/, /undecided question of the roadmap that its row names/i], 'the porting rule');
  });
});

describe('Porting slice 18: parity tests against a target without form posts (AC-65)', () => {
  const MEANS = [/plain HTTP[^\n]*reads?[^\n]*redirects?[^\n]*JSON/i, /headless browser[^\n]*same steps[^\n]*both/i, /one selector map per application/i, /state left behind[^\n]*read the same way on both/i];
  test('Porting AC-65: the porting-dotnet guideline states the two means and leaves the choice to the owner', () => {
    mustSay(DOTNET_GUIDELINE(), [...MEANS, /Blazor Server/, /question for the owner/i], 'the porting-dotnet guideline');
  });
  test('Porting AC-65: plan-roadmap raises the choice as a question when the target\'s UI does not post forms', () => {
    mustSay(textOf(SKILL_OF('plan-roadmap')), [...MEANS, /does not post forms/i, /Questions for the owner/, /does not decide/i], 'plan-roadmap');
  });
});

describe('Porting slice 18: the seeded data of the parity tests is proven (AC-66)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const withData = referenceLine('Parity data', 'the demo tickets of the reset script (`_port/reference/reset.mjs`)');

  test('Porting AC-66: a data set with its Seeded data line is green; without a result the reference run waits', () => {
    const { dir } = portTarget(kit);
    edit(dir, REFERENCE_RUN, then(withData, seededLine('ticket "Printer on fire" read from /tickets/1, 2026-12-05')));
    checkGreen(dir, 'a proven data set');
    edit(dir, REFERENCE_RUN, (t) => t.replace(/^- \*\*Seeded data\*\*:.*$/m, '- **Seeded data**: not established yet'));
    assertRed(dir, ROADMAP, /P-001 is ported and the reference run is not green: .*the seeded data is not proven after Reset and Start.*/);
    edit(dir, ROADMAP, allItemsTodo);
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: the reference run is not green, waiting: reference run$/m);
  });

  const FAULTS = [
    ['no Parity data line', (t) => t.replace(/^- \*\*Parity data\*\*:.*\r?\n/m, ''), literal('Reference: no Parity data line: add `- **Parity data**: none`, or `- **Parity data**: <the data set and what seeds it>`, after Date read')],
    ['a data set without a Seeded data line', withData, /Proof: no Seeded data line while Parity data names a data set/],
    ['a Seeded data line without its date', then(withData, seededLine('ticket "Printer on fire" read')), /Proof: the Seeded data line is neither a result with its date nor not established yet/],
  ];
  for (const [what, change, fault] of FAULTS) {
    test(`Porting AC-66: ${what} is red, naming the fault`, () => {
      const { dir } = portTarget(kit);
      edit(dir, REFERENCE_RUN, change);
      assertRed(dir, REFERENCE_RUN, fault);
    });
  }

  test('Porting AC-66: the template, run-reference and BR-25 require the proof of the seeded data', () => {
    mustSay(textOf(REFERENCE_RUN_TEMPLATE_SRC), [/^- \*\*Parity data\*\*:/m, /^- \*\*Seeded data\*\*:/m], 'the template');
    const SEEDED = [/Seeded data/, /after Reset and Start/i, /only the seeded data/i];
    mustSay(textOf(SKILL_OF('run-reference')), SEEDED, 'run-reference');
    mustSay(ruleRow('BR-25'), SEEDED, 'BR-25');
  });
});

describe('Porting slice 18: port-item in an unattended run (AC-67)', () => {
  test('Porting AC-67: port-item says before its first step what a sandboxed job lacks and where an unattended run stops', () => {
    const top = textOf(SKILL_OF('port-item')).split(/^## 1\. /m)[0];
    mustSay(top, [/Unattended/, /`ZYGGY_JOB`/, /Reference run folder[^\n]*processes|processes[^\n]*Reference run folder/i, /package feed/i, /browser[^\n]*walk-through/i, /subagent[^\n]*parity reviewer|parity reviewer[^\n]*subagent/i,
      /NOT WALKED/, /BR-29/, /manual validation/i, /`in progress`/, /ahead of its proof/i], 'port-item\'s top');
  });
});

describe('Porting slice 18: the security review in the spec-driven texts, and edits on an unborn branch (AC-68)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const BUILT_IN = [/Claude Code's built-in `\/security-review`/, /not a kit skill/i, /`git remote set-head origin -a`/, /cannot run[^\n]*by hand/i];

  test('Porting AC-68: the spec-driven rules\' Review phase and the README\'s Review row name the built-in command, what it needs, and what to do when it cannot run', () => {
    mustSay(textOf('.claude/rules/spec-driven.md').split(/\r?\n/).find((line) => line.startsWith('| 6. Review')), BUILT_IN, 'the rules\' Review phase');
    mustSay(textOf('README.md').split(/\r?\n/).find((line) => line.startsWith('| Review | The final review')), BUILT_IN, 'the README\'s Review row');
  });

  test('Porting AC-68: on main without a commit the guard lets an edit of a source file pass; with a commit it refuses it', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    writeFileSync(join(dir, '.claude/spec-driven.json'), JSON.stringify({ specsDir: '_specs', protectedBranches: ['main'], process: PROCESS, readOnlyDirs: [], verify: { commands: [] } }));
    gitIn(dir, ['init', '-q', '-b', 'main']);
    const unborn = guardRun(dir, call('Write', join(dir, 'src/App.cs')), { job: true });
    assert.equal(unborn.status, 0, unborn.stderr);
    gitIn(dir, ['commit', '-q', '--allow-empty', '-m', 'the set-up']);
    assert.equal(guardRun(dir, call('Write', join(dir, 'src/App.cs')), { job: true }).status, 2, 'an edit on main with a commit is not refused');
  });

  test('Porting AC-68: where the first commit on an unborn branch is documented, edits passing there are documented too', () => {
    const EDITS = [/unborn[^\n]*edits? [^\n]*pass|edits? [^\n]*pass[^\n]*unborn/i];
    mustSay(sectionOf(textOf('.claude/skills/setup/SKILL.md'), '## 10. Report and hand back'), EDITS, 'the setup skill\'s report');
    mustSay(sectionOf(textOf('.claude/rules/spec-driven.md'), '## Commit and push'), EDITS, 'the spec-driven rules\' Commit and push');
    mustSay(ruleRow('BR-11'), EDITS, 'BR-11');
  });
});

describe('Porting slice 18: the version and the changelog (AC-55 to AC-68)', () => {
  test('Porting AC-55 to AC-68: CHANGELOG has a 3.5.0 entry above 3.4.0 naming the lessons, with upgrade notes', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf(`## ${ROUND_2_VERSION} (`);
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.4.0 ('), `no ${ROUND_2_VERSION} entry above 3.4.0`);
    const entry = changelog.slice(at, changelog.indexOf('## 3.4.0 ('));
    for (const term of [/Deskizr/, /in the text of the job/i, /line range/i, /backticks/i, /Q-18/, /\bSize\b/, /\bRisk\b/, /`all`/, /`PRJ-/, /## Cost/, /to decide by the owner/, /headless browser/i, /Seeded data/, /unattended/i, /`\/security-review`/, /unborn/i, /### Upgrade notes/]) {
      assert.match(entry, term, `the ${ROUND_2_VERSION} entry does not say ${term}`);
    }
  });
});

// Correction pass on slices 17 and 18 (kit 3.5.1), after an independent verify of 3.5.0. Integration: the installed
// `scripts/port.mjs` on the fixtures (an unreadable table, what a PRJ- id may be covered by, a port-wide Drop) and the
// installer's update (its checklist, in the AC-47 block). Unit: the porting rule and the CHANGELOG.
const CORRECTION_VERSION = '3.5.1';
const RUN_CHECK = 'run node scripts/port.mjs check';
/** The inventory with a third project, Setup/, that no other row of the inventory refers to. */
const setupProject = (t) => t.replace(/^(\| PRJ-2 \|.*)$/m, '$1\n| PRJ-3 | Setup | the installer | S | | `Setup/` |');
const oldItemsHeader = (t) => t.replace('| Class | Size | Why |', '| Class | Why |');

describe('Porting correction: a table that cannot be read is refused, never taken as empty', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const NEXT_CASES = [
    ['the Items table without Size (a roadmap of kit 3.3.2)', ROADMAP, oldItemsHeader, 'Items'],
    ['the Questions for the owner table', ROADMAP, (t) => t.replace('| Id | Question | Recommended answer | Answer | Date |', '| Id | Question | Answer | Date |'), 'Questions for the owner'],
    ['the deviation table', DEVIATIONS, (t) => t.replace('| Recommendation |', '| Advice |'), 'deviation'],
    ['the reference run\'s Needs table', REFERENCE_RUN, (t) => t.replace('| Supplied by |', '| Supplier |'), 'Needs'],
  ];
  for (const [what, file, change, name] of NEXT_CASES) {
    test(`Porting correction: next refuses ${what} with exit 1, naming the file and check`, () => {
      const { dir } = portTarget(kit, { roadmaps: 'first-free' });
      edit(dir, file, change);
      const run = portRun(dir, 'next');
      assert.equal(run.status, 1, run.output);
      assert.match(run.output, new RegExp(`^port next: ${literal(file).source}: the ${name} table cannot be read: ${RUN_CHECK}$`, 'm'));
      assert.doesNotMatch(run.output, /nothing left to port|^next:|^waiting:/m);
    });
  }

  for (const [what, change, name] of [['the Items table without Size', oldItemsHeader, 'Items'], ['the Costs table', (t) => t.replace('| Phase | Start |', '| Stage | Start |'), 'Costs']]) {
    test(`Porting correction: cost refuses ${what} with exit 1, naming the file and check`, () => {
      const { dir } = portTarget(kit);
      edit(dir, ROADMAP, change);
      const run = portRun(dir, 'cost');
      assert.equal(run.status, 1, run.output);
      assert.match(run.output, new RegExp(`^port cost: ${literal(ROADMAP).source}: the ${name} table cannot be read: ${RUN_CHECK}$`, 'm'));
      assert.doesNotMatch(run.output, /^total /m);
    });
  }

  test('Porting correction: check names the missing column of an old Items table, and no fault that only follows from it', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, oldItemsHeader);
    assertRed(dir, ROADMAP, /Items: the table's header is not \| # \| Item \| Covers \| Depends on \| Class \| Size \| Why \|.*/);
    assertRed(dir, ROADMAP, literal('Items: missing column Size; the values of Size are defined in .claude/templates/port-roadmap-template.md, under ## Items'));
    const run = portRun(dir, 'check');
    assert.doesNotMatch(run.output, /is covered by no item|is no roadmap item/, run.output);
  });

  test('Porting correction: check names an unexpected column next to the missing one', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, (t) => t.replace('| Class | Size | Why |', '| Class | Effort | Why |'));
    assertRed(dir, ROADMAP, literal('Items: missing column Size; unexpected column Effort; the values of Size are defined in .claude/templates/port-roadmap-template.md, under ## Items'));
  });

  test('Porting correction: check names the missing columns of the old Features table, and of the deviation table', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace('| Id | Feature | What the user or the system can do | Size | Risk | Source |', '| Id | Feature | What the user or the system can do | Source |'));
    assertRed(dir, INVENTORY, literal('Features: missing columns Size, Risk; the values of Size and Risk are defined in .claude/templates/port-inventory-template.md, under ## Projects'));
    edit(dir, DEVIATIONS, (t) => t.replace('| Recommendation |', '| Advice |'));
    assertRed(dir, DEVIATIONS, /missing column Recommendation; unexpected column Advice/);
  });

  test('Porting correction: an inventory without ## Cost is told the five lines it must hold', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace(/## Cost[\s\S]*$/, ''));
    assertRed(dir, INVENTORY, /section ## Cost is missing/);
    assertRed(dir, INVENTORY, /section ## Cost holds five lines: `- \*\*Start\*\*:`, `- \*\*End\*\*:`, `- \*\*Elapsed\*\*:`, `- \*\*Agent cost\*\*:`, `- \*\*Owner time\*\*:`/);
  });
});

describe('Porting correction: only a Drop covers a PRJ- id, of a project no other row refers to', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting correction: a Drop covering a project that no other row of the inventory refers to is green', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, setupProject);
    edit(dir, ROADMAP, item('P-005', 'Covers', 'EP-2, PRJ-3'));
    checkGreen(dir, 'a Drop of a whole project');
  });

  test('Porting correction: an item that is no Drop and covers a PRJ- id is red', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, setupProject);
    edit(dir, ROADMAP, item('P-002', 'Covers', 'F-1, EP-1, PRJ-3'));
    assertRed(dir, ROADMAP, /P-002: covers PRJ-3, a project, and is no Drop: only a Drop of a whole project covers its PRJ- id/);
  });

  test('Porting correction: a Drop covering a project that other rows of the inventory refer to is red, naming them', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, item('P-005', 'Covers', 'EP-2, PRJ-2'));
    assertRed(dir, ROADMAP, /P-005: covers PRJ-2, which D-1, F-2 refer to: a Drop covers a project's PRJ- id only when no other row of the inventory refers to it; cover D-1, F-2 instead of PRJ-2/);
  });

  test('Porting correction: a deviation of kind Drop with Item all is red: a drop names its items', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, (t) => `${t.trimEnd()}\n| DEV-4 | all | Drop | mails open tickets every night (\`Jobs/Mailer.src\`) | nothing | nobody reads it | approve | open | |\n`);
    assertRed(dir, DEVIATIONS, /DEV-4: a Drop names its items, not all/);
  });
});

describe('Porting correction: the installed texts agree with the spec and the script', () => {
  test('Porting correction: the rule\'s BR-9 and BR-20 say the analysis\'s cost stands in the inventory\'s Cost, read by cost and check --close', () => {
    mustSay(ruleRow('BR-9'), [/analysis keeps its cost row in the inventory's Cost/i, /port\.mjs cost` and `check --close` read the `analyse` figures/], 'BR-9');
    mustSay(ruleRow('BR-20'), [/Costs row `analyse` takes each figure the inventory's Cost holds/], 'BR-20');
  });

  test('Porting correction: the rule\'s sentence on code spans keeps the template\'s own code span a placeholder', () => {
    mustSay(textOf('packs/porting/rules/porting.md'), [/angle brackets in backticks are code, no placeholder, unless the code span is the template's own, left as it is/], 'the porting rule');
  });

  test('Porting correction: the 3.5.0 upgrade notes hold for a port coming from any earlier version', () => {
    const changelog = textOf('CHANGELOG.md');
    const entry = changelog.slice(changelog.indexOf('## 3.5.0 ('), changelog.indexOf('## 3.4.0 ('));
    const notes = entry.slice(entry.indexOf('### Upgrade notes'));
    assert.doesNotMatch(notes, /A port on 3\.4\.0/, 'the notes still speak of a port on 3.4.0 only');
    assert.match(notes, /any earlier version/);
  });

  test('Porting correction: the CHANGELOG has the 3.5.1 entry above 3.5.0, with upgrade notes, and the kit carries its current version (3.5.1, now 3.7.0)', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf(`## ${CORRECTION_VERSION} (`);
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.5.0 ('), `no ${CORRECTION_VERSION} entry above 3.5.0`);
    const entry = changelog.slice(at, changelog.indexOf('## 3.5.0 ('));
    for (const term of [/cannot be read/, /`PRJ-/, /`all`/, /checklist/i, /### Upgrade notes/]) assert.match(entry, term, `the ${CORRECTION_VERSION} entry does not say ${term}`);
    assert.match(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], new RegExp(`spec-driven-kit ${KIT_NOW.replace(/\./g, '\\.')}`));
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

// Round 3 of the lessons of the first port (kit 3.6.0, slice 19, AC-69 to AC-78), from updating Deskizr from 3.3.2 to
// 3.5.1 and migrating its artefacts. Integration: the installed `scripts/port.mjs` on the fixtures, and the installer's
// update (its checklist). Unit: the porting rule, the templates, the skills, the README and the CHANGELOG.
const ROUND_3_VERSION = '3.6.0';
/** Plants a text in each artefact that names ids: one place per artefact, where prose stands. */
const PLANT = {
  [INVENTORY]: (text) => (t) => t.replace('cookie sign-in on every page', `cookie sign-in on every page (${text})`),
  [REFERENCE_RUN]: (text) => need('N-1', 'Need', `the build tools of the source stack (${text})`),
  [ROADMAP]: (text) => item('P-002', 'Why', `the form and its validation, translated (${text})`),
  [DEVIATIONS]: (text) => deviation('DEV-2', 'Why', `maintained by the platform (${text})`),
  [NOTE]: (text) => (t) => t.replace('## Lessons for the pack', `## Lessons for the pack\n\nAs ${text} says.\n`),
};
/** The qualified reference of each artefact that holds questions, and the file it names. */
const QUALIFIERS = [['inventory', INVENTORY], ['reference run', REFERENCE_RUN], ['roadmap', ROADMAP]];
const lineIndex = (output, pattern) => output.split(/\r?\n/).findIndex((line) => pattern.test(line));

describe('Porting slice 19: a question of another artefact is named with that artefact (AC-69)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  for (const [file, plant] of Object.entries(PLANT)) {
    for (const [qualifier, home] of QUALIFIERS) {
      test(`Porting AC-69: ${file} naming "${qualifier} Q-<n>" resolves it in ${home}: green when it is there, red naming it when not`, () => {
        const { dir } = portTarget(kit);
        edit(dir, file, plant(`${qualifier} Q-1`));
        checkGreen(dir, `${qualifier} Q-1 named in ${file}`);
        edit(dir, file, (t) => t.split(`${qualifier} Q-1`).join(`${qualifier} Q-9`));
        assertRed(dir, file, literal(`${qualifier} Q-9 is named here and is not in ${home}`));
      });
    }
  }

  test('Porting AC-69: a qualified id is never read as the artefact\'s own question of the same number', () => {
    const { dir } = portTarget(kit);
    // The roadmap holds Q-2; the reference run does not.
    edit(dir, ROADMAP, PLANT[ROADMAP]('reference run Q-2'));
    assertRed(dir, ROADMAP, literal('reference run Q-2 is named here and is not in _port/reference-run.md'));
  });

  test('Porting AC-69: the deviation list cites the inventory, and the roadmap the reference run, as on the first port', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-12 | Is the import still used? | No |\n'));
    edit(dir, REFERENCE_RUN, (t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-5 | Is the grid licence needed? | Yes | Yes | 2026-12-05 |\n'));
    edit(dir, DEVIATIONS, PLANT[DEVIATIONS]('inventory Q-12'));
    edit(dir, ROADMAP, PLANT[ROADMAP]('reference run Q-5'));
    checkGreen(dir, 'cross-artefact questions');
  });

  // Kit 3.7.0 (AC-83): the hint names only the artefacts that hold a question of that number, so the question now
  // stands in the inventory and the reference run; the case where none holds it has a test of its own under AC-83.
  test('Porting AC-69: an unresolved unqualified question says how to qualify it', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-12 | Is the import still used? | No |\n'));
    edit(dir, REFERENCE_RUN, (t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-12 | Is the grid licence needed? | Yes | Yes | 2026-12-05 |\n'));
    edit(dir, DEVIATIONS, PLANT[DEVIATIONS]('Q-12'));
    assertRed(dir, DEVIATIONS, literal('Q-12 is named here and is not in _port/roadmap.md: a question of another artefact is named with that artefact before it: inventory Q-12 or reference run Q-12'));
  });

  test('Porting AC-69: an item whose row names another artefact\'s question does not wait for the roadmap\'s question of that number', () => {
    const { dir } = portTarget(kit, { roadmaps: 'first-free' });
    edit(dir, ROADMAP, then((t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-2 | Keep the old ticket numbers? | Yes | | |\n'), item('P-000', 'Why', 'the harness every later item needs (inventory Q-2)')));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^next: P-000 /m);
  });

  test('Porting AC-69: Data\'s written form stands in the rule, the templates and the skills', () => {
    const FORM = /`inventory Q-12`|inventory Q-<n>/;
    mustSay(textOf('packs/porting/rules/porting.md'), [FORM, /reference run Q-/, /roadmap Q-/], 'the porting rule');
    for (const rel of [INVENTORY_TEMPLATE_SRC, ROADMAP_TEMPLATE_SRC, DEVIATIONS_TEMPLATE_SRC, REFERENCE_RUN_TEMPLATE_SRC, 'packs/porting/templates/port-note-template.md']) mustSay(textOf(rel), [/another artefact/i, FORM], rel);
    for (const name of PORTING_SKILLS) mustSay(textOf(SKILL_OF(name)), [/another artefact/i, FORM], name);
  });
});

describe('Porting slice 19: one size scale (AC-70)', () => {
  // The roadmap template writes the sizes in bold (AC-60); the wording is the same.
  const SCALE = /(\*\*)?S(\*\*)? fits in one session, (\*\*)?M(\*\*)? takes two or three, (\*\*)?L(\*\*)? more than three/;
  const FROM_LINES = /about 300 lines of the original[^\n]*about 1,000/;
  const FOR_AN_ITEM = /largest Size of the (Projects and Features )?rows it covers/;

  test('Porting AC-70: the inventory template and analyse-source state the scale and derive a size from the lines of the original', () => {
    for (const rel of [INVENTORY_TEMPLATE_SRC, SKILL_OF('analyse-source')]) {
      mustSay(textOf(rel), [SCALE, FROM_LINES], rel);
      assert.doesNotMatch(textOf(rel), /L more(?! than three)/, `${rel} keeps another wording of L`);
    }
  });

  test('Porting AC-70: the roadmap template and plan-roadmap state the same scale and derive an item\'s size from the inventory', () => {
    for (const rel of [ROADMAP_TEMPLATE_SRC, SKILL_OF('plan-roadmap')]) mustSay(textOf(rel), [SCALE, FOR_AN_ITEM], rel);
  });

  test('Porting AC-70: the porting rule names the scale once, in the inventory\'s and the roadmap\'s contents', () => {
    mustSay(textOf('packs/porting/rules/porting.md'), [SCALE], 'the porting rule');
  });
});

describe('Porting slice 19: a dropped item keeps its risk and needs no security review (AC-71)', () => {
  const DROP_TOO = /a Drop too|also (on|for) a Drop/i;
  const NO_REVIEW = /no Security review line/i;
  test('Porting AC-71: the roadmap template, plan-roadmap and BR-22 say a Drop covering a ⚠️ row is ⚠️ and needs no Security review line', () => {
    mustSay(textOf(ROADMAP_TEMPLATE_SRC), [DROP_TOO, NO_REVIEW], 'the roadmap template');
    mustSay(textOf(SKILL_OF('plan-roadmap')), [DROP_TOO, NO_REVIEW], 'plan-roadmap');
    mustSay(ruleRow('BR-22'), [DROP_TOO, /stays ⚠️|is ⚠️/], 'BR-22');
  });
});

describe('Porting slice 19: one grammar for cost figures, and totals that say what is pending (AC-72)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-72: not recorded is green in the inventory\'s Cost and in an item\'s figures, as in the roadmap\'s Costs', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, then(inventoryCost('Start', 'not recorded'), inventoryCost('Owner time', 'not recorded')));
    edit(dir, ROADMAP, then(phaseCost('roadmap', 'Start', 'not recorded'), item('P-000', 'Owner time', 'not recorded')));
    checkGreen(dir, 'figures not recorded');
  });

  test('Porting AC-72: a Costs row of the roadmap in the wrong form is red, as the inventory\'s Cost is', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, then(phaseCost('roadmap', 'Start', 'yesterday'), phaseCost('roadmap', 'Elapsed', '30 minutes')));
    assertRed(dir, ROADMAP, literal('Costs: roadmap Start `yesterday` is not a date and a time or not recorded'));
    assertRed(dir, ROADMAP, literal('Costs: roadmap Elapsed `30 minutes` is not hours and minutes, pending or not recorded'));
  });

  test('Porting AC-72: a figure not recorded is decided: the close is green with it', () => {
    const closed = portTarget(kit, { review: 'reviewed', close: 'closed' }).dir;
    edit(closed, ROADMAP, item('P-000', 'Owner time', 'not recorded'));
    closeGreen(closed, 'an owner time not recorded');
  });

  test('Porting AC-72: a total over pending or empty figures says so, with the count, for each of the three totals', () => {
    const { dir } = portTarget(kit, { cost: 'pending' });
    const pendingAll = (t) => t.split('\n').map((line) => {
      const cells = line.split('|');
      if (/^ (P-\d{3}) $/.test(cells[1] ?? '')) cells[ITEM_COLUMNS.indexOf('Owner time') + 1] = ' pending ';
      else if (/^ (analyse|roadmap|close|reference run) $/.test(cells[1] ?? '')) cells[COST_COLUMNS.indexOf('Owner time') + 1] = ' pending ';
      return cells.join('|');
    }).join('\n');
    edit(dir, ROADMAP, pendingAll);
    edit(dir, INVENTORY, inventoryCost('Owner time', 'pending'));
    const run = portRun(dir, 'cost');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^total owner time: pending, 9 of 9 figures pending or empty$/m);
    assert.doesNotMatch(run.output, /^total owner time: 0h 00m/m);
    assert.match(run.output, /^total elapsed: 5h 40m so far, 3 of 9 figures pending or empty$/m);
    assert.match(run.output, /^total agent cost: 5\.50 USD, 0\.15 EUR so far, 6 of 9 figures pending or empty$/m);
  });

  test('Porting AC-72: a figure not recorded is left out of the total and counted', () => {
    const { dir } = portTarget(kit, { cost: 'none-pending' });
    edit(dir, ROADMAP, item('P-000', 'Elapsed', 'not recorded'));
    const run = portRun(dir, 'cost');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^total elapsed: \d+h \d{2}m, 1 of \d+ figures not recorded$/m);
    assert.match(run.output, /^pending figures: none$/m);
  });

  test('Porting AC-72: Data\'s grammar stands in the templates, the rule\'s BR-9 and the README', () => {
    for (const rel of [INVENTORY_TEMPLATE_SRC, ROADMAP_TEMPLATE_SRC]) mustSay(textOf(rel), [/`not recorded`/], rel);
    mustSay(ruleRow('BR-9'), [/`not recorded`/], 'BR-9');
    mustSay(textOf('README.md'), [/not recorded/, /so far/], 'the README');
  });
});

describe('Porting slice 19: the security review\'s base branch is checked first (AC-73)', () => {
  const CHECK_FIRST = [/git ls-remote --symref origin HEAD/, /protected base branch/i, /owner changes the default branch on the host/i];
  test('Porting AC-73: BR-22, the close step and the README\'s porting process check the remote\'s default branch before set-head', () => {
    mustSay(ruleRow('BR-22'), CHECK_FIRST, 'BR-22');
    mustSay(sectionOf(textOf('packs/porting/rules/porting.md'), '## The close'), CHECK_FIRST, 'the close');
    const readme = textOf('README.md');
    mustSay(readme.slice(readme.indexOf('`node scripts/port.mjs check --close`')), CHECK_FIRST, 'the README\'s porting process');
  });

  test('Porting AC-73: the 3.4.0 upgrade note on set-head checks the default branch first', () => {
    const changelog = textOf('CHANGELOG.md');
    const entry = changelog.slice(changelog.indexOf('## 3.4.0 ('), changelog.indexOf('## 3.3.2 ('));
    const note = entry.split(/\r?\n/).find((line) => line.includes('set-head') && line.startsWith('- A port before its close'));
    mustSay(note ?? '', CHECK_FIRST, 'the 3.4.0 upgrade note');
  });
});

describe('Porting slice 19: the update checklist (AC-74)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  /** A kit copy that plays an older kit of the given version. */
  function kitAt(version) {
    const old = kitCopy();
    const rules = join(old, '.claude/rules/spec-driven.md');
    writeFileSync(rules, readFileSync(rules, 'utf8').replace(/spec-driven-kit \d+\.\d+\.\d+/, `spec-driven-kit ${version}`));
    return old;
  }
  const checklistOf = (stdout) => stdout.slice(stdout.indexOf('To do by hand')).split(/\r?\n/).filter((line) => line.startsWith('- [ ] '));

  test('Porting AC-74: a port whose verify.commands is empty is told what verify.mjs says until its harness item sets them', () => {
    const dir = project();
    assert.equal(install(kitAt('3.3.0'), 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    const line = checklistOf(run.stdout).find((l) => l.includes('verify.mjs'));
    assert.ok(line, run.stdout);
    assert.match(line, /^- \[ \] run `node \.claude\/hooks\/verify\.mjs` in the project:/);
    assert.match(line, /`verify\.commands` is empty/);
    assert.match(line, /No commands under "verify\.commands"/);
    assert.match(line, /harness item/);
    assert.doesNotMatch(line, /must still be green/);
  });

  test('Porting AC-74: a project with Verification Commands is still told verify.mjs must stay green', () => {
    const dir = project();
    assert.equal(install(kitAt('3.3.0'), 'apply', dir, '--level', '2').status, 0);
    // The setup writes the config from its template; the test does the same, with one Verification Command.
    const config = join(dir, '.claude/spec-driven.json');
    const json = JSON.parse(readFileSync(join(dir, '.claude/templates/spec-driven.json'), 'utf8'));
    json.verify.commands = ['node -e 0'];
    writeFileSync(config, JSON.stringify(json, null, 2));
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    assert.match(checklistOf(run.stdout).find((l) => l.includes('verify.mjs')) ?? '', /must still be green/);
  });

  test('Porting AC-74: each distinct item stands once, under the last version that has it, naming the others', () => {
    const dir = project();
    assert.equal(install(kitAt('3.3.0'), 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    const list = checklistOf(run.stdout);
    const texts = list.map((line) => line.replace(/^- \[ \] \d+\.\d+\.\d+: /, '').replace(/ \(the same note in [\d., ]+\)$/, ''));
    assert.deepEqual(texts.filter((text, i) => texts.indexOf(text) !== i), [], 'an item stands twice');
    assert.ok(list.some((line) => /^- \[ \] 3\.3\.2: Every project: run `\/setup <project>`.* \(the same note in 3\.3\.1\)$/.test(line)), run.stdout);
    assert.ok(!list.some((line) => line.startsWith('- [ ] 3.3.1: Every project')), run.stdout);
    assert.equal(list.filter((line) => /is kept, listed in the checklist, and compared by hand/.test(line)).length, 1, run.stdout);
  });

  test('Porting AC-74: the 3.5.0 artefact migration steps name the source of their values', () => {
    const changelog = textOf('CHANGELOG.md');
    const entry = changelog.slice(changelog.indexOf('## 3.5.0 ('), changelog.indexOf('## 3.4.0 ('));
    const bullets = entry.slice(entry.indexOf('### Upgrade notes')).split(/\r?\n/).filter((line) => line.startsWith('- '));
    const step = (what) => bullets.find((line) => line.includes(what)) ?? '';
    mustSay(step('with an inventory'), [/lines of the original/, /from the roadmap's Costs row `analyse`/], 'the inventory step');
    mustSay(step('with a roadmap'), [/from the start of Why/, /largest Size/], 'the roadmap step');
    mustSay(step('with a reference run'), [/`- \*\*Parity data\*\*: none`/, /`- \*\*Parity data\*\*: <the data set and what seeds it>`/], 'the reference run step');
  });
});

describe('Porting slice 19: fault lines that name the repair (AC-75)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-75: an item listing a deviation that does not name it is told both repairs', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, item('P-002', 'Deviations', 'DEV-2'));
    assertRed(dir, ROADMAP, literal('P-002: deviation DEV-2 does not name it: add P-002 to the Item cell of DEV-2, or take DEV-2 out of the Deviations cell of P-002'));
  });

  test('Porting AC-75: a reference run without the Parity data line is told its two forms', () => {
    const { dir } = portTarget(kit);
    edit(dir, REFERENCE_RUN, (t) => t.replace(/^- \*\*Parity data\*\*:.*\r?\n/m, ''));
    assertRed(dir, REFERENCE_RUN, literal('Reference: no Parity data line: add `- **Parity data**: none`, or `- **Parity data**: <the data set and what seeds it>`, after Date read'));
  });

  test('Porting AC-75: ## Cost is missing and the line that names its five lines stand together', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, then((t) => t.replace(/## Cost[\s\S]*$/, ''), (t) => t.replace('| M | | `Domain/` |', '| XL | | `Domain/` |')));
    const output = portRun(dir, 'check').output;
    const missing = lineIndex(output, /^port check: _port\/inventory\.md: section ## Cost is missing$/);
    assert.notEqual(missing, -1, output);
    assert.match(output.split(/\r?\n/)[missing + 1], /^port check: _port\/inventory\.md: section ## Cost holds five lines: /, output);
  });

  test('Porting AC-75: a missing Size or Risk column says where the template defines the values', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, (t) => t.replace('| Class | Size | Why |', '| Class | Effort | Why |'));
    assertRed(dir, ROADMAP, literal('Items: missing column Size; unexpected column Effort; the values of Size are defined in .claude/templates/port-roadmap-template.md, under ## Items'));
    edit(dir, INVENTORY, (t) => t.replace('| Id | Feature | What the user or the system can do | Size | Risk | Source |', '| Id | Feature | What the user or the system can do | Source |'));
    assertRed(dir, INVENTORY, literal('Features: missing columns Size, Risk; the values of Size and Risk are defined in .claude/templates/port-inventory-template.md, under ## Projects'));
  });
});

describe('Porting slice 19: a project folder with or without its slash, or named by its project file (AC-76)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-76: a folder written without its trailing slash is red, naming the form to write', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, then(setupProject, inventoryProject('PRJ-3', 'Source', '`Setup`')));
    assertRed(dir, INVENTORY, literal('PRJ-3: source path `Setup` is a folder: write it with a trailing /, `Setup/`'));
  });

  test('Porting AC-76: a Drop of a project written without its slash still finds the rows in its folder', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, inventoryProject('PRJ-2', 'Source', '`Domain`'));
    edit(dir, ROADMAP, item('P-005', 'Covers', 'EP-2, PRJ-2'));
    assertRed(dir, ROADMAP, /P-005: covers PRJ-2, which D-1, F-2 refer to: a Drop covers a project's PRJ- id only when no other row of the inventory refers to it; cover D-1, F-2 instead of PRJ-2/);
  });

  test('Porting AC-76: a Drop of a project named by its project file finds the rows in the file\'s folder', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, inventoryProject('PRJ-2', 'Source', '`Domain/Domain.proj`'));
    checkGreen(dir, 'a project named by its project file');
    edit(dir, ROADMAP, item('P-005', 'Covers', 'EP-2, PRJ-2'));
    assertRed(dir, ROADMAP, /P-005: covers PRJ-2, which D-1, F-2 refer to: a Drop covers a project's PRJ- id only when no other row of the inventory refers to it; cover D-1, F-2 instead of PRJ-2/);
  });

  test('Porting AC-76: analyse-source and the inventory template prescribe the trailing slash for a folder', () => {
    for (const rel of [SKILL_OF('analyse-source'), INVENTORY_TEMPLATE_SRC]) mustSay(textOf(rel), [/a folder ending in `\/`/, /project file/], rel);
  });
});

describe('Porting slice 19: no fault that only follows from a table that cannot be read (AC-77)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-77: an unreadable deviation table leaves out the deviation faults of the roadmap and the notes', () => {
    const { dir } = portTarget(kit);
    edit(dir, NOTE, (t) => t.replace(/(## Deviations\r?\n\r?\n)/, '$1DEV-2\n'));
    edit(dir, DEVIATIONS, (t) => t.replace('| Recommendation |', '| Advice |'));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /^port check: _port\/deviations\.md: missing column Recommendation; unexpected column Advice$/m);
    assert.doesNotMatch(run.output, /is not in the deviation list|without an approved Drop|is not approved|names it and is not in its Deviations/, run.output);
  });

  test('Porting AC-77: an unreadable Questions table of the reference run leaves out "left out without an answered question"', () => {
    const { dir } = portTarget(kit);
    edit(dir, REFERENCE_RUN, (t) => t.replace(/\| Id \| Question \| Recommended answer \| Answer \| Date \|/, '| Id | Question | Answer | Date |'));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /^port check: _port\/reference-run\.md: Questions: missing column Recommended answer$/m);
    assert.doesNotMatch(run.output, /left out without an answered question/, run.output);
  });

  test('Porting AC-77: an unreadable Needs table of the reference run leaves out what only follows from it', () => {
    const { dir } = portTarget(kit);
    edit(dir, REFERENCE_RUN, (t) => t.replace('| Supplied by |', '| Supplier |'));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /^port check: _port\/reference-run\.md: Needs: missing column Supplied by; unexpected column Supplier$/m);
    assert.doesNotMatch(run.output, /N-\d+ is named here/, run.output);
  });

  test('Porting AC-77: an unreadable table of the inventory leaves out the roadmap\'s faults that come from it', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, (t) => t.replace('| Id | Entity or table | What it holds | Source |', '| Id | Entity | What it holds | Source |'));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /^port check: _port\/inventory\.md: Data model: missing column Entity or table; unexpected column Entity$/m);
    assert.doesNotMatch(run.output, /^port check: _port\/roadmap\.md: /m, run.output);
  });
});

describe('Porting slice 19: the gaps the last verify named (round 3)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting correction: next refuses the reference run\'s unreadable Questions table with exit 1, naming the file and check', () => {
    const { dir } = portTarget(kit, { roadmaps: 'first-free' });
    edit(dir, REFERENCE_RUN, (t) => t.replace(/\| Id \| Question \| Recommended answer \| Answer \| Date \|/, '| Id | Question | Answer | Date |'));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, new RegExp(`^port next: ${literal(REFERENCE_RUN).source}: the Questions table cannot be read: ${RUN_CHECK}$`, 'm'));
    assert.doesNotMatch(run.output, /nothing left to port|^next:|^waiting:/m);
  });

  test('Porting correction: the same columns in another order are named as such', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, (t) => t.replace('| Id | Item | Kind |', '| Id | Kind | Item |'));
    assertRed(dir, DEVIATIONS, /the columns stand in another order/);
  });

  test('Porting AC-44: a Flows table with other columns names the missing and the unexpected one', () => {
    const { dir } = portTarget(kit);
    edit(dir, NOTE, (t) => t.replace('| # | Flow | Outcome |', '| # | Flow | Result |'));
    assertRed(dir, NOTE, literal('Flows: missing column Outcome; unexpected column Result'));
  });

  // Kit 3.7.0 (AC-79): reversed on the owner's instruction. A row whose folder holds the project's folder from above no
  // longer refers to it (on the first port a solution's folder "referred to" every project); the project inside the
  // other one's folder refers to that one, so the "holds it" pair is still read, in the direction that is a reference.
  test('Porting AC-79: a row whose folder holds the project\'s folder from above does not refer to it; the project inside refers to the one that holds it', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, then(setupProject, (t) => t.replace(/^(\| PRJ-3 \|.*)$/m, '$1\n| PRJ-4 | Tools | the set-up tools | S | | `Setup/Tools/` |')));
    edit(dir, ROADMAP, item('P-005', 'Covers', 'EP-2, PRJ-4'));
    checkGreen(dir, 'a Drop of a project inside another project\'s folder');
    edit(dir, ROADMAP, item('P-005', 'Covers', 'EP-2, PRJ-3'));
    assertRed(dir, ROADMAP, /P-005: covers PRJ-3, which PRJ-4 refers to: a Drop covers a project's PRJ- id only when no other row of the inventory refers to it; cover PRJ-4 instead of PRJ-3/);
  });
});

// Correction pass on slice 19 (kit 3.6.1), after an independent verify of 3.6.0. Integration: the installed
// `scripts/port.mjs` on the fixtures (a left-out need's question, the cost grammar, a ⚠️ Drop) and the installer's update
// (its checklist). Unit: the reference run template, run-reference and the porting rule.
const ROUND_3_CORRECTION_VERSION = '3.6.1';
/** A third feature, ⚠️, that only the Drop P-005 covers. */
const riskyDropped = then(
  (t) => t.replace(/^(\| F-2 \|.*)$/m, '$1\n| F-3 | Mail a digest | the system mails a nightly digest | S | ⚠️ | `Jobs/Mailer.src` |'),
);

describe('Porting correction (round 3): a left-out need names an answered question of the reference run itself', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  for (const qualifier of ['inventory', 'roadmap']) {
    test(`Porting AC-69: a need left out whose Where names "${qualifier} Q-1" is red: another artefact's answered question does not count`, () => {
      const { dir } = portTarget(kit);
      // Q-1 stands answered in the inventory and the roadmap too: the qualified id resolves, so only the left-out rule is red.
      edit(dir, REFERENCE_RUN, need('N-5', 'Where', `${qualifier} Q-1`));
      assertRed(dir, REFERENCE_RUN, LEFT_OUT_FAULT);
    });
  }

  test('Porting AC-69: a need left out whose Where names "reference run Q-1" in the reference run itself is green', () => {
    const { dir } = portTarget(kit);
    edit(dir, REFERENCE_RUN, need('N-5', 'Where', 'reference run Q-1'));
    checkGreen(dir, 'a left-out need naming reference run Q-1');
  });

  test('Porting AC-69: the run\'s own question beside another artefact\'s still counts', () => {
    const { dir } = portTarget(kit);
    edit(dir, REFERENCE_RUN, need('N-5', 'Where', 'inventory Q-1, Q-1'));
    checkGreen(dir, 'a left-out need naming inventory Q-1 and its own Q-1');
  });

  test('Porting AC-69: the template, run-reference and BR-25 say a left-out need names the reference run\'s own question', () => {
    const OWN = /question of (this|the) reference run|reference run's own/i;
    mustSay(textOf(REFERENCE_RUN_TEMPLATE_SRC), [OWN], 'the reference run template');
    mustSay(textOf(SKILL_OF('run-reference')), [OWN], 'run-reference');
    mustSay(ruleRow('BR-25'), [OWN], 'BR-25');
  });
});

describe('Porting correction (round 3): the gaps the verify of 3.6.0 named', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-72: not recorded is green for Agent cost, Elapsed and End, in the inventory\'s Cost, an item\'s figures and the roadmap\'s Costs', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, then(inventoryCost('End', 'not recorded'), inventoryCost('Elapsed', 'not recorded'), inventoryCost('Agent cost', 'not recorded')));
    edit(dir, ROADMAP, then(item('P-000', 'Agent cost', 'not recorded'), item('P-000', 'Elapsed', 'not recorded'),
      phaseCost('roadmap', 'End', 'not recorded'), phaseCost('roadmap', 'Agent cost', 'not recorded'), phaseCost('roadmap', 'Elapsed', 'not recorded')));
    checkGreen(dir, 'Agent cost, Elapsed and End not recorded');
  });

  for (const [label, cell] of [['End', null], ['Elapsed', 'Elapsed'], ['Agent cost', 'Agent cost']]) {
    test(`Porting AC-72: ${label} not recorded is green in the inventory's Cost${cell ? ' and in an item\'s figures' : ''}`, () => {
      const { dir } = portTarget(kit);
      edit(dir, INVENTORY, inventoryCost(label, 'not recorded'));
      if (cell) edit(dir, ROADMAP, item('P-000', cell, 'not recorded'));
      checkGreen(dir, `${label} not recorded`);
    });
  }

  test('Porting AC-71: a Drop covering a ⚠️ row of the inventory and not ⚠️ is red; marked ⚠️ it is green', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, riskyDropped);
    edit(dir, ROADMAP, item('P-005', 'Covers', 'EP-2, F-3'));
    assertRed(dir, ROADMAP, literal('P-005: covers F-3, which is ⚠️ in the inventory, and is not ⚠️'));
    edit(dir, ROADMAP, item('P-005', 'Risk', '⚠️'));
    checkGreen(dir, 'a ⚠️ Drop covering a ⚠️ row');
  });

  test('Porting AC-71: a closed roadmap whose only ⚠️ item is that Drop needs no Security review line', () => {
    const dir = portTarget(kit, { review: 'reviewed', close: 'closed' }).dir;
    edit(dir, INVENTORY, riskyDropped);
    edit(dir, ROADMAP, then(item('P-004', 'Risk', ''), item('P-005', 'Covers', 'EP-2, F-3'), item('P-005', 'Risk', '⚠️'), securityLine(null)));
    closeGreen(dir, 'a ⚠️ Drop as the only ⚠️ item, without a Security review line');
  });
});

describe('Porting correction (round 3): the update checklist names the backticked questions to restore', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-78: updating a port from 3.5.1, restoring the backticked cross-artefact questions is its own checklist item, saying how to find them', () => {
    const old = kitCopy();
    const rules = join(old, '.claude/rules/spec-driven.md');
    writeFileSync(rules, readFileSync(rules, 'utf8').replace(/spec-driven-kit \d+\.\d+\.\d+/, 'spec-driven-kit 3.5.1'));
    const dir = project();
    assert.equal(install(old, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    const list = run.stdout.slice(run.stdout.indexOf('To do by hand')).split(/\r?\n/).filter((line) => line.startsWith('- [ ] '));
    const restore = list.filter((line) => /backtick/i.test(line));
    assert.equal(restore.length, 1, `not one item on the backticked questions:\n${list.join('\n')}`);
    assert.match(restore[0], /^- \[ \] 3\.6\.0: /);
    assert.match(restore[0], /stay unchecked/i);
    assert.match(restore[0], /search each artefact/i);
    assert.match(restore[0], /`` `Q-<n>` ``|backticked `Q-<n>`/);
    const qualify = list.find((line) => /write it with that artefact before its id/.test(line));
    assert.ok(qualify && qualify !== restore[0], `the qualified form and the backticks stand in one item:\n${list.join('\n')}`);
  });
});

describe('Porting slice 19: the version and the changelog (AC-78)', () => {
  test('Porting AC-69 to AC-78: CHANGELOG has a 3.6.0 entry above 3.5.1 naming the lessons, with upgrade notes', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf(`## ${ROUND_3_VERSION} (`);
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.5.1 ('), `no ${ROUND_3_VERSION} entry above 3.5.1`);
    const entry = changelog.slice(at, changelog.indexOf('## 3.5.1 ('));
    for (const term of [/inventory Q-12/, /one session/, /Drop/, /not recorded/, /ls-remote/, /checklist/i, /trailing/, /cannot be read/, /### Upgrade notes/, /backticks/]) {
      assert.match(entry, term, `the ${ROUND_3_VERSION} entry does not say ${term}`);
    }
    const notes = entry.slice(entry.indexOf('### Upgrade notes'));
    mustSay(notes, [/⚠️[^\n]*Drop|Drop[^\n]*⚠️/, /ls-remote/], 'the 3.6.0 upgrade notes');
  });

  test('Porting AC-78: the rules file and the plugin manifest carry 3.6.0, now 3.7.0 (after its correction pass, 3.6.1)', () => {
    assert.match(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], new RegExp(`spec-driven-kit ${KIT_NOW.replace(/\./g, '\\.')}`));
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

describe('Porting correction (round 3): the version and the changelog', () => {
  // Round 4 moves the kit to 3.7.0: the version lines read the kit's current version; the 3.6.1 entry stays. Kit 3.7.0:
  // the dots are escaped in the pattern ('\\.'; a single backslash in a string is no escape, so '.' matched any character).
  test('Porting correction: the CHANGELOG has the 3.6.1 entry above 3.6.0, with upgrade notes, and the kit carries its current version (3.6.1, now 3.7.0)', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf(`## ${ROUND_3_CORRECTION_VERSION} (`);
    assert.ok(at !== -1 && at < changelog.indexOf(`## ${ROUND_3_VERSION} (`), `no ${ROUND_3_CORRECTION_VERSION} entry above ${ROUND_3_VERSION}`);
    const entry = changelog.slice(at, changelog.indexOf(`## ${ROUND_3_VERSION} (`));
    for (const term of [/left out/, /reference run Q-/, /inventory Q-/, /backtick/i, /### Upgrade notes/]) assert.match(entry, term, `the ${ROUND_3_CORRECTION_VERSION} entry does not say ${term}`);
    assert.match(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], new RegExp(`spec-driven-kit ${KIT_NOW.replace(/\./g, '\\.')}`));
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

// Round 4 of the lessons of the first port (kit 3.7.0, slice 20, AC-79 to AC-87), from updating Deskizr to 3.6.1, where
// `port.mjs check` was red on a false fault, and the last two verifies. Integration: the installed `scripts/port.mjs` on
// the fixtures, and the installer's update (its checklist). Unit: the rules, the templates, the skills, the README and
// the CHANGELOG.
const ROUND_4_VERSION = '3.7.0';
/**
 * The shape of the first port's inventory: a solution file at the root of the sources, sibling project folders (each
 * project named by its project file), one of them in no solution and referred to by no row, and a feature inside the
 * other one.
 */
const solutionShape = then(
  (t) => t.replace(/^(\| PRJ-2 \|.*)$/m, [
    '$1',
    '| PRJ-3 | TicketDesk | the solution | S | | `Source TicketDesk/TicketDesk-2.5.sln` |',
    '| PRJ-4 | TicketDesk.Web | the web project | M | | `Source TicketDesk/TicketDesk.Web/TicketDesk.Web.proj` |',
    '| PRJ-5 | TicketDesk.Search | the search index, in no solution | S | | `Source TicketDesk/TicketDesk.Search/TicketDesk.Search.proj` |',
  ].join('\n')),
  (t) => t.replace(/^(\| F-2 \|.*)$/m, '$1\n| F-3 | See the home page | a user sees the home page | S | | `Source TicketDesk/TicketDesk.Web/Home.src` |'),
);
const DROP_FAULT = (covering, referrers) => literal(`P-005: covers ${covering}, which ${referrers} ${referrers.includes(',') ? 'refer' : 'refers'} to: a Drop covers a project's PRJ- id only when no other row of the inventory refers to it; cover ${referrers} instead of ${covering}`);

describe('Porting slice 20: a row refers to a project when its source lies in the project\'s folder (AC-79)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-79: a Drop of the project no row refers to, beside a solution file at the root of the sources, is green', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, solutionShape);
    edit(dir, ROADMAP, then(item('P-002', 'Covers', 'F-1, EP-1, F-3'), item('P-005', 'Covers', 'EP-2, PRJ-5')));
    checkGreen(dir, 'a Drop of an unreferenced project beside a solution file');
  });

  test('Porting AC-79: a Drop of the project a feature lies in is red, naming only that feature, and the repair', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, solutionShape);
    edit(dir, ROADMAP, then(item('P-002', 'Covers', 'F-1, EP-1, F-3'), item('P-005', 'Covers', 'EP-2, PRJ-4')));
    assertRed(dir, ROADMAP, DROP_FAULT('PRJ-4', 'F-3'));
  });

  test('Porting AC-79: a solution file is a file, not its folder: no row in its folder refers to it', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, solutionShape);
    edit(dir, ROADMAP, then(item('P-002', 'Covers', 'F-1, EP-1, F-3'), item('P-005', 'Covers', 'EP-2, PRJ-3')));
    checkGreen(dir, 'a Drop of the solution file');
  });

  test('Porting AC-79: Data\'s rule stands in the porting rule, the roadmap template and plan-roadmap', () => {
    const LIES_IN = /lies in the project's folder/;
    const FROM_ABOVE = /holds the project's folder[^.]*does not refer/;
    const LISTS = /lists (other )?projects/;
    for (const rel of ['packs/porting/rules/porting.md', ROADMAP_TEMPLATE_SRC, SKILL_OF('plan-roadmap')]) mustSay(textOf(rel), [LIES_IN, FROM_ABOVE, LISTS], rel);
  });
});

describe('Porting slice 20: the item size is a starting point (AC-80)', () => {
  test('Porting AC-80: the porting rule, the roadmap template and plan-roadmap say the derived size is a starting point the roadmap raises with its reason in Why', () => {
    for (const rel of ['packs/porting/rules/porting.md', ROADMAP_TEMPLATE_SRC, SKILL_OF('plan-roadmap')]) {
      mustSay(textOf(rel), [/starting point/, /rais[^.]*reason[^.]*Why|reason[^.]*Why[^.]*rais/i, /without a Size/], rel);
    }
  });

  test('Porting AC-80: the 3.7.0 upgrade notes say a roadmap written before keeps its sizes, and the 3.6.0 note on sizes fits a measure stated in the introduction', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf(`## ${ROUND_4_VERSION} (`);
    assert.ok(at !== -1, `no ${ROUND_4_VERSION} entry`);
    const notes = changelog.slice(at, changelog.indexOf('## 3.6.1 (')).split('### Upgrade notes')[1] ?? '';
    mustSay(notes, [/not recomputed/], `the ${ROUND_4_VERSION} upgrade notes`);
    const round3 = changelog.slice(changelog.indexOf('## 3.6.0 ('), changelog.indexOf('## 3.5.1 ('));
    const sizes = round3.split(/\r?\n/).filter((line) => line.startsWith('- ') && /measure/.test(line));
    assert.equal(sizes.length, 1, `not one 3.6.0 note on the sizes' measure:\n${sizes.join('\n')}`);
    mustSay(sizes[0], [/introduction/], 'the 3.6.0 note on sizes');
  });
});

describe('Porting slice 20: the texts agree with the code (AC-81)', () => {
  const NEVER_PENDING = /Start and End[^.]*never `?pending`?/;
  test('Porting AC-81: the roadmap and inventory templates say Start and End are never pending', () => {
    for (const rel of [ROADMAP_TEMPLATE_SRC, INVENTORY_TEMPLATE_SRC]) {
      mustSay(textOf(rel), [NEVER_PENDING], rel);
      assert.doesNotMatch(textOf(rel), /each `pending` until it is written|; `pending` until it is written/, `${rel} still calls every figure pending until written`);
    }
  });

  test('Porting AC-81: the 3.5.0 migration step writes no pending for Start and End', () => {
    const changelog = textOf('CHANGELOG.md');
    const round2 = changelog.slice(changelog.indexOf('## 3.5.0 ('), changelog.indexOf('## 3.4.0 ('));
    const step = round2.slice(round2.indexOf('### Upgrade notes')).split(/\r?\n/).find((line) => line.startsWith('- ') && /## Cost/.test(line));
    assert.ok(step, 'no 3.5.0 migration step for ## Cost');
    // The old form wrote pending for all five cells, Start and End included.
    assert.doesNotMatch(step, /Owner time cells; `pending` where the cell is empty/);
    mustSay(step, [/Start and End[^;]*empty/], 'the 3.5.0 migration step');
  });
});

describe('Porting slice 20: a question in backticks is code, not an id (AC-82)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-82: a need left out whose Where names its answered question in backticks is red, saying to write it without them', () => {
    const { dir } = portTarget(kit);
    edit(dir, REFERENCE_RUN, need('N-5', 'Where', '`Q-1`'));
    assertRed(dir, REFERENCE_RUN, literal('N-5: left out without an answered question: the need names no answered question of the reference run; name it in Where, Q-<n> or reference run Q-<n>; `Q-1` stands in backticks, which is code, not an id: write it without them'));
  });

  test('Porting AC-82: the reference run template and run-reference write the left-out question without backticks', () => {
    mustSay(textOf(REFERENCE_RUN_TEMPLATE_SRC), [/left out[^\n]*without backticks/], 'the reference run template');
    mustSay(textOf(SKILL_OF('run-reference')), [/left out`?[^\n]*without backticks/], 'run-reference');
  });
});

describe('Porting slice 20: the bare question\'s hint names the artefacts that hold it (AC-83)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const PREFIX = 'Q-12 is named here and is not in _port/roadmap.md';
  const inventoryQ12 = (t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-12 | Is the import still used? | No |\n');
  const runQ12 = (t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-12 | Is the grid licence needed? | Yes | Yes | 2026-12-05 |\n');

  test('Porting AC-83: when only the inventory holds Q-12, the hint names inventory Q-12 alone', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, inventoryQ12);
    edit(dir, DEVIATIONS, PLANT[DEVIATIONS]('Q-12'));
    assertRed(dir, DEVIATIONS, literal(`${PREFIX}: a question of another artefact is named with that artefact before it: inventory Q-12`));
  });

  test('Porting AC-83: when the inventory and the reference run hold Q-12, the hint names both', () => {
    const { dir } = portTarget(kit);
    edit(dir, INVENTORY, inventoryQ12);
    edit(dir, REFERENCE_RUN, runQ12);
    edit(dir, DEVIATIONS, PLANT[DEVIATIONS]('Q-12'));
    assertRed(dir, DEVIATIONS, literal(`${PREFIX}: a question of another artefact is named with that artefact before it: inventory Q-12 or reference run Q-12`));
  });

  test('Porting AC-83: when no artefact holds Q-12, the hint says so', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, PLANT[DEVIATIONS]('Q-12'));
    assertRed(dir, DEVIATIONS, literal(`${PREFIX}: no artefact of the port holds a question Q-12: add it to the questions of _port/roadmap.md, or correct the id`));
  });
});

describe('Porting slice 20: the security review\'s base branch in the spec-driven texts (AC-84)', () => {
  test('Porting AC-84: the spec-driven rules\' Review row and the README\'s Review row check the remote\'s default branch first', () => {
    const rulesRow = textOf('.claude/rules/spec-driven.md').split(/\r?\n/).find((line) => line.startsWith('| 6. Review |'));
    const readmeRow = textOf('README.md').split(/\r?\n/).find((line) => line.startsWith('| Review | The final review'));
    for (const [what, row] of [['the rules\' Review row', rulesRow], ['the README\'s Review row', readmeRow]]) {
      assert.ok(row, `${what} is missing`);
      mustSay(row, [/git ls-remote --symref origin HEAD/, /protected base branch/, /changes? the default branch on the host/, /git remote set-head origin -a/], what);
      assert.ok(row.indexOf('ls-remote') < row.indexOf('set-head'), `${what} names set-head before ls-remote`);
    }
  });
});

describe('Porting slice 20: the update checklist as steps (AC-85)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-85: updating a port from 3.5.1, the port\'s steps hold one action each and the check runs once, last', () => {
    const old = kitCopy();
    const rules = join(old, '.claude/rules/spec-driven.md');
    writeFileSync(rules, readFileSync(rules, 'utf8').replace(/spec-driven-kit \d+\.\d+\.\d+/, 'spec-driven-kit 3.5.1'));
    const dir = project();
    assert.equal(install(old, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    const list = run.stdout.slice(run.stdout.indexOf('To do by hand')).split(/\r?\n/).filter((line) => line.startsWith('- [ ] '));
    const checks = list.filter((line) => /run `node scripts\/port\.mjs check`/i.test(line));
    assert.equal(checks.length, 1, `the check is not one step:\n${list.join('\n')}`);
    const restore = list.findIndex((line) => /backtick/i.test(line) && /search each artefact/i.test(line));
    const qualify = list.findIndex((line) => /write it with that artefact before its id/.test(line));
    const check = list.indexOf(checks[0]);
    assert.ok(restore !== -1 && qualify !== -1 && restore < qualify && qualify < check, `the steps are not in order (restore, qualify, check):\n${list.join('\n')}`);
    assert.doesNotMatch(list.join('\n'), /the update takes the new/, 'a step that holds no action');
  });
});

describe('Porting slice 20: the gaps the last verifies named (AC-86)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-86: an item whose row names "roadmap Q-<n>", undecided, waits for it in next', () => {
    const { dir } = portTarget(kit, { roadmaps: 'first-free' });
    edit(dir, ROADMAP, then((t) => t.replace(/(^\| Q-1 \|.*\r?\n)/m, '$1| Q-2 | Keep the old ticket numbers? | Yes | | |\n'), item('P-000', 'Why', 'the harness every later item needs (roadmap Q-2)')));
    const run = portRun(dir, 'next');
    assert.doesNotMatch(run.output, /^next: P-000 /m, run.output);
    assert.match(run.output, /Q-2/, run.output);
  });
});

describe('Porting slice 20: the README, the version and the changelog (AC-87)', () => {
  test('Porting AC-87: the README says a left-out need names an answered question of the reference run itself', () => {
    const line = textOf('README.md').split(/\r?\n/).find((l) => l.startsWith('| 1. Reference run |'));
    mustSay(line ?? '', [/left out[^|]*answered question of the reference run itself/], 'the README\'s reference run row');
  });

  test('Porting AC-87: the CHANGELOG has the 3.7.0 entry above 3.6.1, with upgrade notes, and the kit carries 3.7.0', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf(`## ${ROUND_4_VERSION} (`);
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.6.1 ('), `no ${ROUND_4_VERSION} entry above 3.6.1`);
    const entry = changelog.slice(at, changelog.indexOf('## 3.6.1 ('));
    for (const term of [/solution/, /starting point/, /backticks/, /ls-remote/, /### Upgrade notes/]) assert.match(entry, term, `the ${ROUND_4_VERSION} entry does not say ${term}`);
    assert.match(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], new RegExp(`spec-driven-kit ${KIT_NOW.replace(/\./g, '\\.')}`));
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

// Slice 21 (kit 3.7.1, AC-88): Blazor WebAssembly beside Blazor Server as a target whose UI does not post forms.
// Integration: the installer, a level 2 install with `porting` and `porting-dotnet`. Unit: the texts.
describe('Porting slice 21: Blazor WebAssembly as a target without form posts (AC-88)', () => {
  const MEANS = [/plain HTTP[^\n]*reads?[^\n]*redirects?[^\n]*JSON/i, /headless browser[^\n]*same steps[^\n]*both/i, /one selector map per application/i];
  const noFormPosts = (text) => text.split(/\r?\n/).find((l) => /does not post forms/.test(l)) ?? '';
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-88 (outer test): a level 2 install with porting and porting-dotnet puts the guideline in place naming Blazor WebAssembly and Blazor Server, the two means and the owner\'s choice', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet');
    assert.equal(run.status, 0, run.output);
    const line = noFormPosts(read(dir, DOTNET_RULE_TARGET));
    mustSay(line, [/Blazor Server/, /Blazor WebAssembly/, ...MEANS, /choice between them is the owner's/, /question for the owner/i, /does not decide/], 'the installed guideline\'s line on a UI that does not post forms');
  });

  test('Porting AC-88: the guideline says why one request cannot reach both for Blazor WebAssembly: its pages run in the browser and call the port\'s API over HTTP, whose requests are not the original\'s form posts', () => {
    mustSay(noFormPosts(DOTNET_GUIDELINE()), [/Blazor WebAssembly[^.]*pages run in the browser[^.]*call the port's API over HTTP[^.]*not the original's form posts[^.]*one request cannot be sent to both/], 'the porting-dotnet guideline');
  });

  test('Porting AC-88: plan-roadmap\'s condition covers pages that run in the browser as well as pages driven over a live connection', () => {
    mustSay(noFormPosts(textOf(SKILL_OF('plan-roadmap'))), [/driven over a live connection/, /run in the browser and call the port's API/], 'plan-roadmap\'s condition');
  });

  test('Porting AC-88: the CHANGELOG has the 3.7.1 entry above 3.7.0, with upgrade notes that leave nothing to do by hand, and the kit carries its current version (3.7.1 or later)', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf('## 3.7.1 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.7.0 ('), 'no 3.7.1 entry above 3.7.0');
    const entry = changelog.slice(at, changelog.indexOf('## 3.7.0 ('));
    mustSay(entry, [/Blazor WebAssembly/, /plan-roadmap/, /### Upgrade notes/, /nothing to do by hand/i], 'the 3.7.1 entry');
    assert.equal(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], `<!-- spec-driven-kit ${KIT_NOW} -->`);
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

// Slice 23 (kit 3.8.0, AC-99, AC-100, AC-103): the azure-deploy pack's rule and the kit's texts about the pack. The pack's
// layout and templates are checked in pack-sources.test.mjs (AC-97, AC-101 to AC-103), its install in installer.test.mjs
// (AC-98).
const AZURE_RULE = () => textOf('packs/azure-deploy/rules/deployment-azure.md');
const azureSection = (heading) => sectionOf(AZURE_RULE(), `## ${heading}`);

describe('Porting slice 23: the deployment rule states the deployment (AC-99)', () => {
  test('Porting AC-99: the environments: one resource group, one GitHub environment and one parameter file each, nothing shared, production in another subscription by a variable', () => {
    mustSay(azureSection('Environments'), [/`<prefix>-<env>-rg`/, /one GitHub environment of the same name/, /`infrastructure\/parameters\/<env>\.bicepparam`/,
      /Nothing is shared between environments unless the project's own rules name it/, /another subscription[^\n]*variable of the GitHub environment/], 'Environments');
  });

  test('Porting AC-99: the names: each derived in main.bicep from the prefix and the environment, never typed twice, and a workflow holds none of its own', () => {
    mustSay(azureSection('Names'), [/derived in `main\.bicep` from the prefix and the environment, never typed twice/, /`<prefix>-<env>-plan`/, /`<prefix>-<env>-<app>-api`/, /`-web`/,
      /`<prefix>-<env>-<app>-swa`/, /`<prefix>-<env>-sql`/, /`<prefix>-<env>-db`/, /`<prefix><env>storage`/, /`appi-<prefix>-<env>`/,
      /reads a name from the deployment's outputs or derives it the same way/, /holds no name of its own/], 'Names');
  });

  test('Porting AC-99: the infrastructure as Bicep: one module per kind, each resource with what it sets, and a resource made by hand is a fault', () => {
    mustSay(azureSection('Infrastructure as Bicep'), [/`infrastructure\/main\.bicep`, at resource group scope, calls one module per kind of resource, once per application/,
      /App Service plan[^\n]*Linux, one per environment, its SKU a parameter/, /HTTPS only, FTPS off, TLS 1\.2 or later, always on where the plan allows it, a health check path, its settings and connection strings as parameters/,
      /No platform CORS/, /Free plan, its custom domain a parameter that is empty until the DNS record exists/, /SQL server and database[^\n]*TLS 1\.2 or later, the database SKU a parameter/,
      /HTTPS only, TLS 1\.2 or later, no public blob access unless a parameter says so, its containers private/, /Application Insights[^\n]*Log Analytics workspace/,
      /A resource made by hand is a fault: what the template does not describe does not exist for the next environment/], 'Infrastructure as Bicep');
  });

  test('Porting AC-99: the four workflows and the order of a deployment', () => {
    mustSay(azureSection('The workflows'), [/Four files/, /`build\.yml`[^\n]*every push to the main branch and on every pull request: restore, build and test/, /Nothing is deployed from a red build/,
      /`deploy-infrastructure\.yml`[^\n]*started by hand, with the environment as input[^\n]*creates the resource group when it is missing and deploys `main\.bicep` with that environment's parameter file/,
      /`deploy\.yml`[^\n]*reusable workflow that takes the environment and deploys every application to it/,
      /caller per environment[^\n]*first environment's starts when the build on the main branch ends green; production's is started by hand only/], 'The workflows');
    const order = azureSection('The order of a deployment');
    mustSay(order, [/under the GitHub environment/, /^1\. The database migrations/m, /^2\. Every App Service, each by `dotnet publish` and the deployment of its output/m,
      /^3\. Every Static Web App, each by `dotnet publish` with `-p:WasmApplicationEnvironmentName=<Environment>` after the `wasm-tools` workload is installed/m,
      /published `wwwroot` is uploaded as it is; the platform's own build is skipped/, /^4\. A summary with each job's result/m,
      /A client is never deployed before the API it calls/, /A failed migration stops everything after it/], 'The order of a deployment');
  });

  test('Porting AC-99: the domains, the first deployment as a checklist in its order, and the cost', () => {
    mustSay(azureSection('Domains'), [/CNAME record to its generated host name; then the domain in the environment's parameter file and one more run of the infrastructure workflow/, /certificate is the platform's/,
      /apex domain[^\n]*TXT validation and an alias record/, /App Service keeps its Azure name unless the project's own rules give it a domain/, /done by hand/], 'Domains');
    const first = azureSection('The first deployment of an environment');
    const steps = first.split(/\r?\n/).filter((line) => line.startsWith('- [ ] '));
    assert.equal(steps.length, 6, 'the checklist does not hold six steps');
    for (const [index, term] of [/application registration[^\n]*federated credential/, /GitHub environment with its variables and secrets/, /^- \[ \] The infrastructure workflow/, /^- \[ \] The deployment workflow/,
      /DNS records, then the domains/, /infrastructure workflow once more/].entries()) assert.match(steps[index], term, `step ${index + 1} of the checklist`);
    mustSay(azureSection('Cost'), [/cheap default is a decision and not an accident/, /B1/, /Basic/, /Free/, /What to raise first/, /^1\. The plan[^\n]*deployment slots[^\n]*scale/m, /^2\. The database/m, /^3\. The Static Web App's plan/m], 'Cost');
  });

  test('Porting AC-99: the rule names for each template where it goes', () => {
    const table = azureSection('The templates');
    mustSay(table, [/`\.claude\/templates\/azure-deploy\/`/], 'The templates');
    for (const template of readPack(KIT, 'azure-deploy').templates) {
      const name = template.split('/').pop();
      const row = table.split(/\r?\n/).find((line) => line.startsWith('|') && line.includes(`${name}\``));
      assert.ok(row, `the rule's table does not name ${template}`);
      assert.match(row.split('|')[2], /`(?:infrastructure|\.github\/workflows)\//, `the rule does not say where ${template} goes`);
    }
  });
});

describe('Porting slice 23: the deployment rule states the security rules in full (AC-100)', () => {
  test('Porting AC-100: parameters and secrets, every case named', () => {
    mustSay(azureSection('Parameters and secrets ⚠️'), [/parameter file holds what differs per environment and is no secret: the region, the SKUs, the domains, the allowed origins/,
      /A secret is a `@secure\(\)` parameter[^\n]*filled by the workflow from a secret of the GitHub environment/,
      /never written in a parameter file, in a workflow, in a template's default, or in the output of a step, and it is never an output of a deployment/,
      /connection string the template can build itself \(storage, Application Insights\) is built there and set on the App Service, so nobody copies it from the portal/], 'Parameters and secrets');
  });

  test('Porting AC-100: signing in, every case named, and the one-time setup as steps', () => {
    const signIn = azureSection('Signing in to Azure ⚠️');
    mustSay(signIn, [/OIDC federation/, /`permissions: id-token: write`/, /`azure\/login` with the client id, the tenant id and the subscription id as variables of the GitHub environment/,
      /No client secret and no credentials document is stored/, /`creds:` breaks this rule/, /One application registration per repository, with one federated credential per GitHub environment/,
      /role Contributor on that environment's resource group only/, /not on the subscription/], 'Signing in to Azure');
    const steps = signIn.split(/\r?\n/).filter((line) => /^\d+\. /.test(line));
    assert.deepEqual(steps.map((line) => line.split('.')[0]), ['1', '2', '3', '4', '5'], 'the one-time setup is not five numbered steps');
    for (const [index, term] of [/az ad app create/, /az group create/, /az role assignment create[^\n]*--role Contributor[^\n]*resourceGroups\/<prefix>-<env>-rg/,
      /az ad app federated-credential create[^\n]*repo:<owner>\/<repository>:environment:<env>/, /`AZURE_CLIENT_ID`[^\n]*`AZURE_TENANT_ID`[^\n]*`AZURE_SUBSCRIPTION_ID`/].entries()) assert.match(steps[index], term, `step ${index + 1} of the setup`);
    assert.doesNotMatch(signIn, /--scope \/subscriptions\/<subscription-id>(?!\/resourceGroups\/)/, 'the setup gives a role on the subscription');
  });

  test('Porting AC-100: the Static Web App\'s token: read at deployment time, masked before any other use, never stored', () => {
    mustSay(azureSection('The Static Web App\'s token ⚠️'), [/read at deployment time from Azure, after the sign-in/, /masked in the log before any other use/,
      /never stored: not as a secret of the repository or of an environment, not in a file/, /no output of the infrastructure's deployment/], 'The Static Web App\'s token');
  });
});

describe('Porting slice 23: the README, the setup skill, the version and the changelog (AC-103)', () => {
  test('Porting AC-103: the README\'s pack table has the azure-deploy row', () => {
    const row = textOf('README.md').split(/\r?\n/).find((line) => line.startsWith('| `azure-deploy` |'));
    mustSay(row ?? '', [/Bicep/, /GitHub Actions/, /`infrastructure\/`/, /OIDC/, /templates/], 'the README\'s azure-deploy row');
  });

  test('Porting AC-103: the setup skill names when to recommend azure-deploy', () => {
    const packsPoint = textOf('.claude/skills/setup/SKILL.md').split(/\r?\n/).find((line) => line.startsWith('- **Packs.**')) ?? '';
    mustSay(packsPoint, [/for `azure-deploy`: an `infrastructure\/` folder with a `\.bicep` file, a workflow that signs in to Azure/], 'the setup skill\'s Packs point');
  });

  test('Porting AC-103: the CHANGELOG has the 3.8.0 entry above 3.7.1, with upgrade notes (nothing to do by hand, and how a project adds the pack), and the kit carries its current version (3.8.0 or later)', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf('## 3.8.0 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.7.1 ('), 'no 3.8.0 entry above 3.7.1');
    const entry = changelog.slice(at, changelog.indexOf('## 3.7.1 ('));
    mustSay(entry, [/`azure-deploy`/, /`deployment-azure`/, /OIDC/, /### Upgrade notes/, /nothing to do by hand/i, /--packs [^\n]*azure-deploy/], 'the 3.8.0 entry');
    assert.equal(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], `<!-- spec-driven-kit ${KIT_NOW} -->`);
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

// Slice 22 (kit 3.9.0, AC-91, AC-92, AC-94, AC-96): the blazor-wasm-azure guideline's statements and the kit's texts about
// the pack. The pack's layout and templates are checked in pack-sources.test.mjs (AC-89, AC-92 to AC-95), its install in
// installer.test.mjs (AC-90).
const WASM_RULE = () => textOf('packs/blazor-wasm-azure/rules/architecture-blazor-wasm-azure.md');
const wasmSection = (heading) => sectionOf(WASM_RULE(), `## ${heading}`);

describe('Porting slice 22: the architecture guideline states the architecture (AC-91)', () => {
  test('Porting AC-91: how to use it, before writing code and when judging a diff', () => {
    mustSay(wasmSection('How to use it'), [/Before writing code[^\n]*name the host each new piece belongs to[^\n]*stop when a piece would need a secret in the browser/,
      /When judging a diff[^\n]*report what breaks a statement below, with the statement/], 'How to use it');
  });

  test('Porting AC-91: what runs where and why', () => {
    mustSay(wasmSection('What runs where'), [/Two deployables/, /standalone Blazor WebAssembly project, published as static files to an Azure Static Web App on the Free plan, reached under the application's own domain/,
      /ASP\.NET Core project on a Linux Azure App Service, reached under its `azurewebsites\.net` name, with no domain of its own/, /API never serves the client and does not reference its project/,
      /Free plan gives hosting, the custom domain and its managed certificate at no cost/, /App Service plan is the only paid compute, and one plan may carry several APIs/,
      /every call is cross-origin, and a session cookie of the API is a third-party cookie/], 'What runs where');
  });

  test('Porting AC-91: what may stand in the browser', () => {
    mustSay(wasmSection('What may stand in the browser ⚠️'), [/Everything the client project and the contracts project hold is public: no secret, no connection string, no key, no server-only package/,
      /`wwwroot\/appsettings\*\.json` holds only public values: the API's address and addresses of public content/], 'What may stand in the browser');
  });

  test('Porting AC-91: the code structure, the registrations and the client-to-API wiring', () => {
    mustSay(wasmSection('Code structure'), [/client references only the contracts project, never the application or data access projects/, /API references the application and the contracts projects/,
      /one folder per feature, with `Pages\/`[^\n]*view models \(an interface and a class, registered scoped\)[^\n]*`Shared\/`/, /page injects its view model and holds no logic of its own/,
      /Refit interfaces live in the contracts project, each route equal to the controller's/, /service delegate per API area wraps its Refit client, catches the client's failure and returns a result type/,
      /view model calls a service delegate, never a Refit client or an `HttpClient`/], 'Code structure');
    mustSay(wasmSection('Registrations'), [/One extension method of the client registers every Refit client, service delegate, service and view model/, /`Program\.cs` calls it and registers nothing of these itself/,
      /Every Refit client and every named `HttpClient` gets its base address from configuration and the cookie handler/, /No client is created without it/], 'Registrations');
    // PortLessons slice 3 (BR-11, AC-10): one key, Api:BaseAddress, as the templates and the scaffold write it.
    mustSay(wasmSection('Client to API'), [/`Api:BaseAddress`, in `wwwroot\/appsettings\.json` for local work and `wwwroot\/appsettings\.<Environment>\.json` per deployed environment/,
      /fixed at publish: `-p:WasmApplicationEnvironmentName=<Environment>`/, /credentials mode to include and its request mode to CORS on every request/, /`CookieHandler\.cs\.txt`/], 'Client to API');
  });

  test('Porting AC-91: the controllers, health and local work', () => {
    mustSay(wasmSection('Controllers'), [/`\[ApiController\]`/, /`\[Authorize\]` on the controller/, /`\[AllowAnonymous\]` only on an action that must be public and is named as such/, /\(200, 400, 401, 403, 404\)/,
      /no business logic/, /DTO of the contracts project in and out/, /takes a tenant or an owner id checks that the caller belongs to it and answers 403 otherwise/], 'Controllers');
    mustSay(wasmSection('Health'), [/`\/health` \(every check\), `\/health\/ready` \(the checks of what it depends on\) and `\/health\/live` \(no check\), each as JSON/, /health probe uses one of them/], 'Health');
    mustSay(wasmSection('Local work'), [/two local ports, so the local setup is cross-origin as well/, /local client's origin stands in the API's development `AllowedOrigins`/, /`appsettings\.Development\.json` names the local API/], 'Local work');
  });

  test('Porting AC-91: the anti-patterns, and for each template where it goes', () => {
    const anti = wasmSection('Anti-patterns').split(/\r?\n/).filter((line) => line.startsWith('| ') && !line.startsWith('| Never') && !line.startsWith('|---'));
    assert.ok(anti.length >= 10, `only ${anti.length} anti-patterns`);
    mustSay(anti.join('\n'), [/`AllowAnyOrigin`/, /platform CORS/, /`SameSite` other than `None`/, /redirect/, /cannot be revoked as the bearer value/, /personal data in browser storage/, /form post/, /without the cookie handler/, /secret/, /Bicep file or a workflow/], 'the anti-patterns');
    const table = wasmSection('The templates');
    mustSay(table, [/`\.claude\/templates\/blazor-wasm-azure\/`/, /C# code ends in `\.cs\.txt`/], 'The templates');
    for (const template of readPack(KIT, 'blazor-wasm-azure').templates) {
      const name = template.split('/').pop();
      // One row per destination folder since 3.32.0: the folder, the templates written there, what they hold.
      const row = table.split(/\r?\n/).find((line) => line.startsWith('| ') && line.split('|')[2]?.includes(`\`${name}\``));
      assert.ok(row, `the guideline's table does not name ${name}`);
      assert.match(row.split('|')[1], /`<(?:client|api)-project>\//, `the guideline does not say where ${name} goes`);
    }
  });
});

describe('Porting slice 22: the architecture guideline states the security rules in full (AC-92)', () => {
  test('Porting AC-92: CORS, every case named', () => {
    mustSay(wasmSection('CORS ⚠️'), [/One CORS policy, the API's own, in code/, /origins come from configuration, `AllowedOrigins`: the client's own domain, the Static Web App's generated host name, the local client/,
      /explicit list of methods and an explicit list of headers; credentials allowed/, /Never any origin, never a wildcard, never an origin taken from the request/,
      /middleware order is CORS, HTTPS redirection, authentication, authorization/, /platform CORS is not set: when set, it answers before the application, and its list, not the application's, decides/, /`ApiCrossSiteSetup\.cs\.txt`/], 'CORS');
  });

  test('Porting AC-92: the session, every case named', () => {
    mustSay(wasmSection('Session ⚠️'), [/session cookie that is `HttpOnly`, `Secure` and `SameSite=None`, with sliding expiration/, /answers 401 to an unauthenticated API call, never a redirect/,
      /session token: random, stored on the server only as a hash, with an expiry, revocable, and revoked on sign-out/, /cookie handler sends it as `Authorization: Bearer`/,
      /policy scheme of the API authenticates by the bearer handler when the header is present and by the cookie otherwise/,
      /Never a user id, a customer id or any other value that does not expire and cannot be revoked as the bearer value/,
      /authentication state comes from the API \(`GET \/api\/auth\/me`\) and is anonymous when that call fails/, /Browser storage holds the session token and its expiry, and no personal data/,
      /How a user proves who they are[^\n]*is the project's/, /without sign-in[^\n]*do not apply[^\n]*CORS, the origin check[^\n]*what may stand in the browser still do/,
      /subdomain of the client's domain[^\n]*first-party[^\n]*change of architecture, decided by the owner/, /private browsing[^\n]*signs in again/], 'Session');
  });

  test('Porting AC-92: the Data Protection keys and the state-changing requests, every case named', () => {
    mustSay(wasmSection('Data Protection keys ⚠️'), [/persists its Data Protection key ring to a private blob container, under an application name that never changes, so the session cookie survives a deployment and a second instance/,
      /Without a configured container it starts on the default key ring and logs a warning/], 'Data Protection keys');
    mustSay(wasmSection('State-changing requests ⚠️'), [/Every action that changes state takes a JSON body and no form post, so a browser sends a preflight first/,
      /refuses a `POST`, `PUT`, `PATCH` or `DELETE` whose `Origin` header is present and is not an allowed origin, with 403, before authentication/], 'State-changing requests');
  });

  test('Porting AC-93: the guideline states the static host and the service worker as the templates have them', () => {
    mustSay(wasmSection('The static host'), [/`navigationFallback` rewrites to `\/index\.html`, excluding the static folders \(`\/css\/\*`, `\/js\/\*`, `\/_framework\/\*`, `\/_content\/\*`\), `\/api\/\*` and the file types served as they are/,
      /`Cache-Control: no-cache` for `\/service-worker\.js` and `\/service-worker-assets\.js`/, /`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` and `Referrer-Policy: strict-origin-when-cross-origin`/,
      /MIME types of `\.wasm`, `\.json` and `\.dll`/, /part of the client project, so every deployment carries it/], 'The static host');
    mustSay(wasmSection('The service worker'), [/`skipWaiting\(\)` on install and `clients\.claim\(\)` on activate, and deletes the caches of earlier versions/,
      /`updateViaCache: 'none'`, reloads the page once when a new worker takes control \(not on the first install, and never twice\), and asks for an update each time the page becomes visible again/,
      /Without these a phone keeps serving the build before last/], 'The service worker');
  });
});

describe('Porting slice 22: what the architecture asks of the deployment (AC-94)', () => {
  test('Porting AC-94: the guideline states what it asks of the deployment and names the azure-deploy rule and templates for the rest', () => {
    mustSay(wasmSection('What it asks of the deployment'), [/those of the `azure-deploy` pack: its rule, `\.claude\/rules\/deployment-azure\.md`, and its templates under `\.claude\/templates\/azure-deploy\/`/,
      /repeats none of them and holds no Bicep and no workflow of its own/, /Static Web App on the Free plan for the client, with the application's own domain/,
      /App Service for the API, without a domain of its own and without platform CORS/, /allowed origins and the name of the Data Protection container as settings of the API's App Service/,
      /private blob container for the Data Protection keys/, /client published with the environment's name and uploaded as published/, /API deployed before the client, so a new client never calls an old API/], 'What it asks of the deployment');
  });

  test('Porting AC-94: what the guideline asks is what the azure-deploy templates give', () => {
    const azure = (rel) => textOf(`packs/azure-deploy/templates/azure-deploy/${rel}`);
    mustSay(azure('infrastructure/modules/static-web-app.bicep'), [/name: 'Free'/, /param customDomain string/], 'the Static Web App module');
    assert.doesNotMatch(azure('infrastructure/modules/app-service.bicep'), /^\s*cors\s*:/mi, 'the App Service module sets platform CORS');
    mustSay(azure('infrastructure/modules/app-service.bicep'), [/AllowedOrigins__\$\{index\}/], 'the App Service module');
    mustSay(azure('infrastructure/main.bicep'), [/name: 'DataProtection__ContainerName'/, /allowedOrigins: clientOrigins/], 'main.bicep');
    mustSay(azure('workflows/deploy.yml'), [/needs: deploy-api/, /-p:WasmApplicationEnvironmentName=/, /skip_app_build: true/], 'deploy.yml');
  });
});

describe('Porting slice 22: the README, the setup skill, the version and the changelog (AC-96)', () => {
  test('Porting AC-96: the README\'s pack table has the blazor-wasm-azure row, saying it needs azure-deploy', () => {
    const row = textOf('README.md').split(/\r?\n/).find((line) => line.startsWith('| `blazor-wasm-azure` |'));
    mustSay(row ?? '', [/Blazor WebAssembly/, /Static Web App/, /App Service/, /role `architecture`/, /Needs `azure-deploy`/], 'the README\'s blazor-wasm-azure row');
  });

  test('Porting AC-96: the setup skill names when to recommend the pack, that it fixes the hosting and needs azure-deploy, and gives architecture as a role of the Guidelines line', () => {
    const setup = textOf('.claude/skills/setup/SKILL.md');
    const packsPoint = setup.split(/\r?\n/).find((line) => line.startsWith('- **Packs.**')) ?? '';
    mustSay(packsPoint, [/for `blazor-wasm-azure`: a `\.csproj` on `Microsoft\.NET\.Sdk\.BlazorWebAssembly` or a `staticwebapp\.config\.json`/, /port whose owner names Blazor WebAssembly on Azure as the target/,
      /fixes the hosting \(a Static Web App and an App Service\), so a project hosted otherwise does not take it/, /needs `azure-deploy`/], 'the setup skill\'s Packs point');
    const guidelines = setup.split(/\r?\n/).find((line) => line.startsWith('Write the **Guidelines** line')) ?? '';
    mustSay(guidelines, [/"testing, architecture"[^.]*`blazor-wasm-azure`/], 'the setup skill\'s Guidelines line');
  });

  test('Porting AC-96: the CHANGELOG has the 3.9.0 entry above 3.8.0, with upgrade notes (nothing to do by hand, and how a project adds the pack), and the kit carries its current version (3.9.0 or later)', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf('## 3.9.0 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.8.0 ('), 'no 3.9.0 entry above 3.8.0');
    const entry = changelog.slice(at, changelog.indexOf('## 3.8.0 ('));
    mustSay(entry, [/`blazor-wasm-azure`/, /`architecture-blazor-wasm-azure`/, /needs `azure-deploy`/, /### Upgrade notes/, /nothing to do by hand/i, /--packs [^\n]*azure-deploy,blazor-wasm-azure/], 'the 3.9.0 entry');
    assert.equal(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], `<!-- spec-driven-kit ${KIT_NOW} -->`);
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

// Slice 24 (kit 3.10.0, AC-105): the kit's texts about the azure-deploy pack's skill. The skill's own text is checked in
// pack-sources.test.mjs (AC-104), its install in installer.test.mjs (AC-105), its job statement in unattended.test.mjs.
describe('Porting slice 24: the README, the setup skill, the version and the changelog (AC-105)', () => {
  test('Porting AC-105: the README\'s azure-deploy row names the skill and when to run it', () => {
    const row = textOf('README.md').split(/\r?\n/).find((line) => line.startsWith('| `azure-deploy` |'));
    mustSay(row ?? '', [/skill `setup-azure-deploy`/, /after installing the pack/, /again when an application is added/], 'the README\'s azure-deploy row');
  });

  test('Porting AC-105: the setup skill names setup-azure-deploy as the step after installing the pack', () => {
    const packsPoint = textOf('.claude/skills/setup/SKILL.md').split(/\r?\n/).find((line) => line.startsWith('- **Packs.**')) ?? '';
    mustSay(packsPoint, [/With `azure-deploy` installed in a project that deploys to Azure, name `setup-azure-deploy` as the step that follows the installation/], 'the setup skill\'s Packs point');
  });

  test('Porting AC-105: the CHANGELOG has the 3.10.0 entry above 3.9.0, with upgrade notes, and the kit carries its current version (3.10.0 or later)', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf('## 3.10.0 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.9.0 ('), 'no 3.10.0 entry above 3.9.0');
    const entry = changelog.slice(at, changelog.indexOf('## 3.9.0 ('));
    mustSay(entry, [/`setup-azure-deploy`/, /never signs in to Azure/, /`az bicep build`/, /### Upgrade notes/, /`node tools\/install\.mjs update <project>`/], 'the 3.10.0 entry');
    assert.equal(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], `<!-- spec-driven-kit ${KIT_NOW} -->`);
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

// ScaffoldPack slice 5 (kit 3.15.0, AC-22): the kit's texts about the dotnet-scaffold pack's skill. The skill's own text is
// checked in pack-sources.test.mjs (AC-21), its install in installer.test.mjs (AC-22), its job statement in unattended.test.mjs.
describe('Scaffold slice 5: the README, the setup skill, plan-roadmap, the version and the changelog (AC-22)', () => {
  test('Scaffold AC-22: the README\'s dotnet-scaffold row names the skill scaffold-solution as the step after installing the pack', () => {
    const row = textOf('README.md').split(/\r?\n/).find((line) => line.startsWith('| `dotnet-scaffold` |'));
    mustSay(row ?? '', [/skill `scaffold-solution`/, /after installing the pack/, /builds and tests it/, /Project settings/], 'the README\'s dotnet-scaffold row');
  });

  test('Scaffold AC-22: the setup skill names when to recommend the pack and scaffold-solution as the step after installing it', () => {
    const packsPoint = textOf('.claude/skills/setup/SKILL.md').split(/\r?\n/).find((line) => line.startsWith('- **Packs.**')) ?? '';
    mustSay(packsPoint, [/for `dotnet-scaffold`: a project without a solution file/, /With `dotnet-scaffold` installed in a project without a solution, name `scaffold-solution` as the step that follows the installation/,
      /before `setup-azure-deploy`/], 'the setup skill\'s Packs point');
  });

  // The porting pack names no stack (AC-8 of the porting spec), so plan-roadmap names the pack by its skill, not by its name.
  test('Scaffold AC-22: plan-roadmap says the skeleton of P-000 is scaffold-solution\'s when the pack, and so its skill, is installed', () => {
    const step = textOf('packs/porting/skills/plan-roadmap/SKILL.md').split(/\r?\n/).find((line) => line.startsWith('2. The first item is the parity harness')) ?? '';
    mustSay(step, [/When the skill `scaffold-solution` is installed[^\n]*the target's skeleton is the one that skill writes[^\n]*inside `P-000`[^\n]*on that item's branch/], 'plan-roadmap\'s P-000 step');
    assert.ok(readPack(KIT, 'dotnet-scaffold').skills.includes('scaffold-solution'), 'the skill plan-roadmap names is not the dotnet-scaffold pack\'s');
  });

  test('Scaffold AC-22: the CHANGELOG has the 3.15.0 entry above 3.14.0, with upgrade notes, and the kit carries its current version (3.15.0 or later)', () => {
    const changelog = textOf('CHANGELOG.md');
    const at = changelog.indexOf('## 3.15.0 (');
    assert.ok(at !== -1 && at < changelog.indexOf('## 3.14.0 ('), 'no 3.15.0 entry above 3.14.0');
    const entry = changelog.slice(at, changelog.indexOf('## 3.14.0 ('));
    mustSay(entry, [/`scaffold-solution`/, /`plan-roadmap`/, /`P-000`/, /never commits/, /### Upgrade notes/, /`node tools\/install\.mjs update <project>`/], 'the 3.15.0 entry');
    assert.equal(textOf('.claude/rules/spec-driven.md').split(/\r?\n/)[0], `<!-- spec-driven-kit ${KIT_NOW} -->`);
    assert.equal(JSON.parse(textOf('.claude-plugin/plugin.json')).version, KIT_NOW);
  });
});

// OwnerGrants slice 1 (kit 3.16.0, AC-13): BR-11 says the same of the owner's grants as the spec-driven rules.
describe('OwnerGrants AC-13: the porting rule\'s BR-11 reads the owner\'s grants from the config', () => {
  test('AC-13: BR-11 names ownerGrants as the owner\'s standing request, read from the config only', () => {
    mustSay(ruleRow('BR-11'), [/`ownerGrants`/, /`\.claude\/spec-driven\.json`/, /standing request/i, /never from the conversation/i, /`commit`/, /`push`/], 'BR-11');
  });
});

// PortLessons slice 1 (AC-1 to AC-4): an item whose mutation check had nothing to mutate passes `port.mjs check`, and
// the porting texts name the review's false faults and line endings. Integration: the installed `scripts/port.mjs` on
// the fixture, and the texts as a level 2 install with the porting pack puts them in place.
const NOTHING_TO_MUTATE = 'mutation: no production file or line changed since the base; nothing to mutate';
describe('PortLessons slice 1: the nothing-to-mutate Proof line, the review\'s false faults, line endings (AC-1 to AC-4)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('PortLessons AC-1: a ported item whose Mutation line is the mutation check\'s nothing-to-mutate line is green', () => {
    const { dir } = portTarget(kit);
    edit(dir, NOTE, proofLine('Mutation', NOTHING_TO_MUTATE));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
  });

  for (const [what, value] of [['the nothing-to-mutate line followed by more text', `${NOTHING_TO_MUTATE} (twice)`], ['not run', 'not run']]) {
    test(`PortLessons AC-1: a ported item whose Mutation line is ${what} is red`, () => {
      const { dir } = portTarget(kit);
      edit(dir, NOTE, proofLine('Mutation', value));
      assertRed(dir, NOTE, /state ported without the Proof line Mutation/);
    });
  }

  test('PortLessons AC-2, AC-3, AC-4: the installed rule, note template and port-item hold BR-7, BR-13 and BR-16', () => {
    const { dir } = portTarget(kit);
    const forms = [/`mutation: score/, literal(`\`${NOTHING_TO_MUTATE}\``), /no mutation check for this stack/];
    // AC-2: the rule and the note template describe the three forms; port-item step 3.4 names the nothing-to-mutate line.
    mustSay(read(dir, RULE), forms, 'the installed porting rule');
    mustSay(read(dir, '.claude/templates/port-note-template.md').split(/\r?\n/).find((line) => line.startsWith('- **Mutation**:')) ?? '', [/score line/, /nothing to mutate/, /no mutation check for this stack/], 'the note template\'s Mutation line');
    const portItem = read(dir, '.claude/skills/port-item/SKILL.md');
    const step34 = portItem.split(/\r?\n/).find((line) => line.startsWith('4. **The mutation check.**')) ?? '';
    mustSay(step34, [forms[1]], 'port-item step 3.4');
    // AC-3: § 5 step 3 still discards on any path outside artifacts/, and names the paths the reviewer could not have written.
    const step3 = sectionOf(portItem, '## 5. ').split(/\r?\n/).find((line) => line.startsWith('3. ')) ?? '';
    mustSay(step3, [/a path outside `artifacts\/` changed[^.]*discard its verdict/, /kit install/i, /browser tool/i, /may not be the reviewer's fault/i, /start the review again/i], 'port-item § 5 step 3');
    // AC-4 (porting rule): BR-16's sentence on line endings.
    mustSay(read(dir, RULE), [/by exact text[^.]*both LF and CRLF/, /Git on Windows[^.]*CRLF/], 'the installed porting rule');
  });
});

// PortLessons slice 2 (AC-5, AC-6): a port's original and port run on the local SQL Server, never LocalDB, and Reset is
// proven repeatable. Integration: the texts as a level 2 install with porting, dotnet-shared and porting-dotnet puts them
// in place; and a search over the kit's `packs/` for LocalDB outside the sentences that say it is redirected.
const kindRow = (text, kind) => text.split(/\r?\n/).find((line) => line.startsWith(`| **${kind}** |`)) ?? '';
/** The sentences of a text: split at a sentence's end, a line's end and a table cell's border. */
const sentencesOf = (text) => text.split(/(?<=\.)\s+|\r?\n|\s\|\s/);
function packFiles(root) {
  return readdirSync(root, { recursive: true, withFileTypes: true }).filter((entry) => entry.isFile())
    .map((entry) => join(entry.parentPath ?? entry.path, entry.name));
}
const localDbOutsideRedirect = (text) => sentencesOf(text).filter((sentence) => /LocalDB/i.test(sentence) && !/redirect/i.test(sentence));

describe('PortLessons slice 2: the local SQL Server, never LocalDB, and a repeatable Reset (AC-5, AC-6)', () => {
  let dir;
  before(() => {
    const kit = kitCopy();
    dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet');
    assert.equal(run.status, 0, run.output);
  });
  after(cleanup);

  test('PortLessons AC-5: the installed guideline\'s Data row states BR-2 and its Machine row BR-1', () => {
    const guideline = read(dir, DOTNET_RULE_TARGET);
    mustSay(kindRow(guideline, 'Data'), [/LocalDB[^.|]*`AttachDBFilename`[^.|]*redirected/, /named database[^.|]*on the developer's local SQL Server/, /Windows sign-in/,
      /environment variable names another instance/, /no credential is written/i, /disposable copy's configuration/, /drops that database when it exists/,
      /original's own initializers or migrations create it on Start/, /original is never changed/], 'the Data row');
    mustSay(kindRow(guideline, 'Machine'), [/local SQL Server \(`localhost` or `\.`, the default instance\)/, /Windows sign-in/, /environment variable names another instance/,
      /no credential/i, /LocalDB[^.|]*redirect/], 'the Machine row');
  });

  test('PortLessons AC-5: the installed guideline\'s parity harness section states BR-4 and BR-6', () => {
    const harness = sectionOf(read(dir, DOTNET_RULE_TARGET), '## The parity harness');
    mustSay(harness, [/port's reset drops and creates the port's database on the same server/, /migration runner \(`src\/Migrations`\)/, /EF Core creates nothing/,
      /reference gate[^.]*twice in a row, both green/, /again whenever a reference script changes/, /second red run is a fault of the reference scripts[^.]*before any item is `ported`/], 'the parity harness section');
  });

  test('PortLessons AC-5: no file under packs/ names LocalDB except to say it is redirected', () => {
    const files = packFiles(join(KIT, 'packs'));
    assert.ok(files.some((file) => /porting-dotnet-framework\.md$/.test(file)), 'the search did not reach the guideline');
    for (const file of files) assert.deepEqual(localDbOutsideRedirect(readFileSync(file, 'utf8')), [], `${relative(KIT, file)} names LocalDB outside a redirect sentence`);
  });

  test('PortLessons AC-5: the search finds a planted LocalDB sentence', () => {
    assert.deepEqual(localDbOutsideRedirect('A Reset that creates a LocalDB database. A LocalDB string is redirected.'), ['A Reset that creates a LocalDB database.']);
  });

  test('PortLessons AC-6: the installed run-reference states BR-3, BR-5 and BR-6', () => {
    const skill = read(dir, '.claude/skills/run-reference/SKILL.md');
    mustSay(skill, [
      // BR-3: the local SQL Server is planned without asking; a question only when none answers.
      /LocalDB or attaches a file \(`AttachDBFilename`\)[^.]*plan[^.]*local SQL Server[^.]*without asking/, /question only when no local SQL Server answers/,
      // BR-5: sqlcmd with -E -C -b, three-part names, never USE.
      /`sqlcmd` with `-E -C -b`/, /three-part names \(`\[Db\]\.dbo\.Table`\), never `USE`/,
      // BR-6: twice in a row, again when a reference script changes, a second red run is the scripts' fault.
      /reference gate[^.]*twice in a row, both green/, /again whenever a reference script changes/, /second red run is a fault of the reference scripts/], 'the installed run-reference');
  });

  test('PortLessons AC-6: the installed port-item states BR-6 for P-000', () => {
    const skill = read(dir, '.claude/skills/port-item/SKILL.md');
    const step31 = skill.split(/\r?\n/).find((line) => line.startsWith('1. **Green on the original.**')) ?? '';
    mustSay(step31, [/`P-000`[^.]*reference gate[^.]*twice in a row, both green/, /again whenever a reference script changes/, /second red run is a fault of the reference scripts/], 'port-item step 3.1');
  });
});

// PortLessons slice 3 (AC-10): one key for the client's API address. Integration: the rule as a level 2 install with the
// blazor-wasm-azure pack puts it in place; and a search over every file of the kit but _specs/ and CHANGELOG.md for the
// other key (spelled in parts here, so that this file does not hold it).
const OTHER_KEY = ['DownstreamApi', 'BaseUrl'].join(':');
const NOT_SEARCHED = new Set(['.git', 'node_modules', 'artifacts', '_specs', '.tmp-source', '.tmp-tools']);
function kitFilesHolding(root, term) {
  const found = [];
  for (const entry of readdirSync(root, { withFileTypes: true })) {
    if (NOT_SEARCHED.has(entry.name)) continue;
    const path = join(root, entry.name);
    if (entry.isDirectory()) found.push(...kitFilesHolding(path, term));
    else if (entry.isFile() && relative(KIT, path) !== 'CHANGELOG.md' && entry.name !== 'zyggy.lock' && readFileSync(path, 'utf8').includes(term)) found.push(relative(KIT, path).split('\\').join('/'));
  }
  return found;
}

describe('PortLessons slice 3: one key for the client\'s API address (AC-10)', () => {
  let dir;
  before(() => {
    const kit = kitCopy();
    dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'azure-deploy,blazor-wasm-azure');
    assert.equal(run.status, 0, run.output);
  });
  after(cleanup);

  test('PortLessons AC-10: the installed rule\'s § Client to API names Api:BaseAddress in wwwroot/appsettings.json and wwwroot/appsettings.<Environment>.json', () => {
    const rel = Object.keys(tree(dir)).find((path) => path.endsWith('/architecture-blazor-wasm-azure.md'));
    assert.ok(rel, 'the blazor-wasm-azure rule was not installed');
    const section = sectionOf(read(dir, rel), '## Client to API');
    mustSay(section, [/The API's address is `Api:BaseAddress`, in `wwwroot\/appsettings\.json` for local work and `wwwroot\/appsettings\.<Environment>\.json` per deployed environment/], 'the installed § Client to API');
    assert.ok(!section.includes(OTHER_KEY), `the installed § Client to API names ${OTHER_KEY}`);
  });

  test('PortLessons AC-10: no file of the kit outside _specs/ and CHANGELOG.md names the other key', () => {
    assert.deepEqual(kitFilesHolding(KIT, OTHER_KEY), []);
  });

  test('PortLessons AC-10: the search finds a planted key', () => {
    const planted = tempDir('planted');
    writeFileSync(join(planted, 'x.md'), `the key ${OTHER_KEY}`);
    assert.equal(kitFilesHolding(planted, OTHER_KEY).length, 1);
  });
});

// PortLessons slice 4 (AC-12, AC-13): a new port's P-000 writes its parity harness from the porting-dotnet templates, and
// the mutation proof of a browser-driven port is stated. Integration: a level 2 install with porting, dotnet-shared and
// porting-dotnet puts the templates and the texts in place; the installed files are read.
const HARNESS = ['ParityFixture.cs.txt', 'ParitySelectors.cs.txt', 'FirstParityTests.cs.txt', 'port-run.mjs.txt', 'verify-reference.json']
  .map((name) => `porting-dotnet/${name}`);
const harnessTarget = (name) => `.claude/templates/${name}`;
/** A credential written into a file: a password, a user id of SQL sign-in, a key or secret with a value. */
const CREDENTIAL = /\b(Password|Pwd|User ID|UID)\s*=|\b(ApiKey|ClientSecret|AccountKey)\s*[=:]\s*["']?\w/i;
/** The body of a C# method: from its signature to the closing brace at the signature's own indentation. */
function methodBody(text, signature) {
  const start = text.indexOf(signature);
  assert.ok(start >= 0, `no ${signature}`);
  const indent = text.slice(text.lastIndexOf('\n', start) + 1, start);
  const end = text.indexOf(`\n${indent}}`, start);
  return text.slice(start, end);
}

describe('PortLessons slice 4: the parity harness templates and the mutation proof of a browser-driven port (AC-12, AC-13)', () => {
  let dir;
  before(() => {
    const kit = kitCopy();
    dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet');
    assert.equal(run.status, 0, run.output);
  });
  after(cleanup);
  const template = (name) => read(dir, harnessTarget(`porting-dotnet/${name}`));

  test('PortLessons AC-12: porting-dotnet declares the five harness templates of BR-12', () => {
    assert.deepEqual(readPack(KIT, 'porting-dotnet').templates, HARNESS);
  });

  test('PortLessons AC-12: installed with the pack, the harness templates land under .claude/templates/porting-dotnet/ and are recorded', () => {
    for (const name of HARNESS) assert.ok(existsSync(join(dir, harnessTarget(name))), `${harnessTarget(name)} was not installed`);
    const files = Object.keys(record(dir).files ?? {});
    for (const name of HARNESS) assert.ok(files.includes(harnessTarget(name)), `${harnessTarget(name)} is not in the install record`);
  });

  test('PortLessons AC-12: the fixture chooses the application by PARITY_TARGET, the original by the reference run\'s Reset and Start, the port by its run script', () => {
    // 3.20.1: the commands are argument arrays (a path with spaces stays one argument), no longer command lines split on spaces.
    mustSay(template('ParityFixture.cs.txt'), [/"PARITY_TARGET"/, /"original"/, /\["<Reference\.Reset\.Arguments>"\]/, /\["<Reference\.Start\.Arguments>"\]/, /\["<Reference\.Stop\.Arguments>"\]/,
      /\["node", "_tools\/port\.mjs", "reset"\]/, /\["node", "_tools\/port\.mjs", "start"\]/, /\["node", "_tools\/port\.mjs", "stop"\]/, /<Original\.Address>/, /<Port\.Address>/], 'the fixture template');
  });

  test('PortLessons AC-12: the fixture installs Chromium, launches it headless and sets the expect timeout to 30 s', () => {
    mustSay(template('ParityFixture.cs.txt'), [/\["install", "chromium"\]/, /Chromium\.LaunchAsync\([^)]*Headless = true/, /ExpectTimeoutMilliseconds = 30_000/,
      /Assertions\.SetDefaultExpectTimeout\(ExpectTimeoutMilliseconds\)/], 'the fixture template');
  });

  test('PortLessons AC-12: the fixture stops what it started in its dispose, always, and also when its start fails', () => {
    const fixture = template('ParityFixture.cs.txt');
    const dispose = methodBody(fixture, 'public async Task DisposeAsync()');
    assert.match(dispose, /finally\s*\{\s*await StopAsync\(\);/, 'DisposeAsync does not stop in a finally');
    const initialize = methodBody(fixture, 'public async Task InitializeAsync()');
    assert.match(initialize, /catch \(Exception startError\)\s*\{\s*try\s*\{\s*await StopAsync\(\);\s*\}/, 'InitializeAsync does not stop what it started when it fails');
  });

  test('PortLessons AC-12: the collection definition is named ParityGroup, never …Collection (CA1711), and the first test and the selectors use it', () => {
    const fixture = template('ParityFixture.cs.txt');
    assert.match(fixture, /\[CollectionDefinition\(Name\)\]\s*public sealed class ParityGroup : ICollectionFixture<ParityFixture>/);
    for (const name of ['ParityFixture.cs.txt', 'ParitySelectors.cs.txt', 'FirstParityTests.cs.txt']) {
      assert.doesNotMatch(template(name), /class \w*Collection\b/, `${name} names a class …Collection`);
    }
    mustSay(template('FirstParityTests.cs.txt'), [/\[Collection\(ParityGroup\.Name\)\]/, /<FirstTest\.Route>/, /<FirstTest\.Text>/, /parity\.Selectors\./, /parity\.BaseAddress/], 'the first parity test');
  });

  test('PortLessons AC-12: the selector template holds one map per application', () => {
    mustSay(template('ParitySelectors.cs.txt'), [/public static ParitySelectors Original \{ get; \}/, /public static ParitySelectors Port \{ get; \}/, /<Original\.Selector\.\w+>/, /<Port\.Selector\.\w+>/], 'the selector template');
  });

  test('PortLessons AC-12: the run script template resets per BR-4 (sqlcmd -E -C -b, drop and create, the migration runner) and starts on the https profiles', () => {
    const run = template('port-run.mjs.txt');
    mustSay(run, [/'-E', '-C', '-b'/, /DROP DATABASE/, /CREATE DATABASE/, /'--project', 'src\/Migrations'/, /TEST_SQLSERVER/, /Integrated Security=True/,
      /'--launch-profile', 'https'/, /artifacts\/port-run/, /\.pid/, /\.log/, /taskkill/, /case 'reset'/, /case 'start'/, /case 'stop'/], 'the run script template');
    assert.doesNotMatch(run, /EnsureCreated|Database\.Migrate\(/, 'the run script lets EF Core create the database');
  });

  test('PortLessons AC-12: the verify template holds verify.reference with PARITY_TARGET original and verify.integration, and no Start or Stop as a gate command', () => {
    const { verify } = JSON.parse(template('verify-reference.json'));
    assert.ok(verify, 'the verify template has no verify block');
    assert.equal(verify.reference?.env?.PARITY_TARGET, 'original');
    assert.ok(verify.reference.commands.includes(verify.reference.integration?.command), 'verify.reference.integration.command is not one of its commands');
    assert.ok(verify.integration?.command, 'no verify.integration');
    assert.match(verify.integration.filter, /\{tests\}/);
    for (const command of verify.reference.commands) assert.doesNotMatch(command, /<Reference\.(Start|Stop)>|_tools\/port\.mjs (start|stop)/, `a gate command starts or stops: ${command}`);
  });

  test('PortLessons AC-12: no harness template holds a credential', () => {
    for (const name of HARNESS) assert.doesNotMatch(read(dir, harnessTarget(name)), CREDENTIAL, `${name} holds a credential`);
  });

  test('PortLessons AC-12: the credential search finds a planted password', () => {
    assert.match('Server=.;Database=X;User ID=sa;Password=secret', CREDENTIAL);
    assert.doesNotMatch('Server=.;Database=X;Integrated Security=True;TrustServerCertificate=True', CREDENTIAL);
  });

  test('PortLessons AC-13: the installed guideline\'s parity harness section names the templates and why Start and Stop stand in the fixture, not in the gate', () => {
    const harness = sectionOf(read(dir, DOTNET_RULE_TARGET), '## The parity harness');
    mustSay(harness, [/`\.claude\/templates\/porting-dotnet\/`/, /`ParityFixture\.cs\.txt`/, /`ParitySelectors\.cs\.txt`/, /`FirstParityTests\.cs\.txt`/, /`port-run\.mjs\.txt`/, /`verify-reference\.json`/,
      /Start and Stop stand in the fixture[^.]*not[^.]*gate/, /`verify\.mjs` stops at the first red command/], 'the parity harness section');
  });

  test('PortLessons AC-13: the installed guideline\'s testing section states BR-8', () => {
    const testing = sectionOf(read(dir, DOTNET_RULE_TARGET), '## The testing rules for a roadmap item');
    mustSay(testing, [/view models and service delegates that pages only inject/, /in-process tests: the Unit tests \(view models\) and the in-process Integration tests \(API tests, bUnit page tests\)/,
      /`--test-project` or `--test-filter`/, /[Pp]arity tests driven in a browser out of process cannot kill a mutant/, /in-process test of its own, seen red first/], 'the testing section');
  });

  test('PortLessons AC-13: the installed port-item step 3.4 states BR-8 for a browser-driven port', () => {
    const skill = read(dir, '.claude/skills/port-item/SKILL.md');
    const step34 = skill.split(/\r?\n/).find((line) => line.startsWith('4. **The mutation check.**')) ?? '';
    mustSay(step34, [/browser-driven port/, /in-process tests[^.]*Unit[^.]*Integration/, /`--test-project` or `--test-filter`/, /cannot kill a mutant/, /in-process test of its own, seen red first/], 'port-item step 3.4');
  });
});

// PortLessons slice 4, correction 3.20.1 (AC-12): the harness templates brought level with the working Deskizr harness. The
// run script and the fixture as installed are read; the run script's start is also run, filled, in a temporary folder.
/** The body of a JavaScript function declared at the top level: from `function <name>(` to the first closing brace in column 0. */
function jsFunction(text, name) {
  const start = text.search(new RegExp(`^(?:async )?function ${name}\\(`, 'm'));
  assert.ok(start >= 0, `no function ${name}`);
  return text.slice(start, text.indexOf('\n}', start));
}
/** A TCP port nobody listens on now. */
function freePort() {
  return new Promise((resolve) => {
    const server = createServer();
    server.listen(0, '127.0.0.1', () => { const { port } = server.address(); server.close(() => resolve(port)); });
  });
}
/** Runs node on a script in a folder without blocking the test's own event loop (a listener of the test must answer). */
function runNodeAsync(script, args, cwd, timeout) {
  return new Promise((resolve) => {
    const child = spawn(process.execPath, [script, ...args], { cwd, windowsHide: true });
    let output = '';
    child.stdout.on('data', (d) => { output += d; });
    child.stderr.on('data', (d) => { output += d; });
    const timer = setTimeout(() => { child.kill(); resolve({ status: null, output: `${output}\n(timed out after ${timeout} ms)` }); }, timeout);
    child.on('close', (status) => { clearTimeout(timer); resolve({ status, output }); });
  });
}

describe('PortLessons slice 4, correction 3.20.1: the harness templates level with the working Deskizr harness (AC-12)', () => {
  let dir;
  before(() => {
    const kit = kitCopy();
    dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet');
    assert.equal(run.status, 0, run.output);
  });
  after(cleanup);
  const template = (name) => read(dir, harnessTarget(`porting-dotnet/${name}`));
  /** The run script filled for a temporary folder: every application on 127.0.0.1 at the given ports. */
  const filledRunScript = (ports) => template('port-run.mjs.txt')
    .split('<Port.Database>').join('Demo_Port')
    .split('<Api.Project>').join('missing/Api.csproj').split('<Client.Project>').join('missing/Client.csproj')
    .split('<Api.Address>').join(`https://127.0.0.1:${ports.apiHttps}/`).split('<Client.Address>').join(`https://127.0.0.1:${ports.clientHttps}/`)
    .split('<Api.Health>').join(`http://127.0.0.1:${ports.apiHttp}/health/live`).split('<Client.Http.Address>').join(`http://127.0.0.1:${ports.clientHttp}/`);
  const ports = async () => ({ apiHttps: await freePort(), apiHttp: await freePort(), clientHttps: await freePort(), clientHttp: await freePort() });

  test('PortLessons AC-12 (3.20.1): the run script\'s start refuses when something already answers on one of the port\'s addresses, and starts nothing', { timeout: 60_000 }, async () => {
    const at = await ports();
    const work = tempDir('port-run');
    writeFileSync(join(work, 'port.mjs'), filledRunScript(at));
    const listener = createServer((socket) => { socket.on('error', () => {}); socket.end(); });
    await new Promise((resolve) => listener.listen(at.clientHttp, '127.0.0.1', resolve));
    try {
      const r = await runNodeAsync('port.mjs', ['start'], work, 50_000);
      assert.equal(r.status, 1, r.output);
      assert.match(r.output, new RegExp(`already answers at http://127\\.0\\.0\\.1:${at.clientHttp}/`), r.output);
      assert.ok(!existsSync(join(work, 'artifacts/port-run/api.pid')), 'start began an application though an address was taken');
    } finally {
      await new Promise((resolve) => listener.close(resolve));
    }
  });

  test('PortLessons AC-12 (3.20.1): the run script\'s start notices an application that ended before it answered, at once, not after its timeout', { timeout: 60_000 }, async () => {
    const work = tempDir('port-run');
    writeFileSync(join(work, 'port.mjs'), filledRunScript(await ports()));
    const r = await runNodeAsync('port.mjs', ['start'], work, 50_000);
    assert.equal(r.status, 1, r.output);
    assert.match(r.output, /ended before it answered/, r.output);
    assert.match(r.output, /artifacts[\\/]port-run[\\/]api\.log/, r.output);
  });

  test('PortLessons AC-12 (3.20.1): readiness is an HTTP request to the application\'s health address on its http listener, not a TCP connect', () => {
    const run = template('port-run.mjs.txt');
    mustSay(run, [/<Api\.Health>/, /<Client\.Http\.Address>/, /await fetch\(/, /redirect: 'manual'/, /child\.on\('exit'/], 'the run script template');
    assert.doesNotMatch(jsFunction(run, 'ready'), /connect\(/, 'readiness is still a TCP connect');
  });

  test('PortLessons AC-12 (3.20.1): reset stops the port first; sqlcmd names -d master; every child process is started with windowsHide', () => {
    const run = template('port-run.mjs.txt');
    // 3.25.2: reset stops before the drop when stop could not check a process.
    assert.match(jsFunction(run, 'reset'), /^function reset\(\) \{\s*(stop\(\);|if \(!stop\(\)\) \{)/, 'reset does not stop the port first');
    assert.match(run, /const SQLCMD = \[[^\]]*'-d', 'master'[^\]]*\]/, 'sqlcmd does not name -d master');
    const calls = run.match(/\bspawn(?:Sync)?\(/g) ?? [];
    const hidden = run.match(/windowsHide: true/g) ?? [];
    assert.ok(calls.length > 0);
    assert.equal(hidden.length, calls.length, `${calls.length} child processes, ${hidden.length} with windowsHide: true`);
  });

  test('PortLessons AC-12 (3.20.1): reset drops the database with a plain DROP first and puts it in single-user mode only when that drop fails (Msg 5120: a database whose files are gone)', () => {
    // 3.27.0: the drop is a function of its own, which reset calls first and again after a failed restore (BR-44).
    assert.match(jsFunction(template('port-run.mjs.txt'), 'reset'), /^function reset\(\) \{\s*if \(!stop\(\)\) \{[\s\S]*?\}\s*drop\(\);/, 'reset does not drop right after the stop');
    const reset = jsFunction(template('port-run.mjs.txt'), 'drop');
    const literals = reset.match(/`[^`]*`/g) ?? [];
    const firstDrop = literals.find((literal) => /DROP DATABASE/.test(literal));
    assert.ok(firstDrop, 'reset drops nothing');
    assert.doesNotMatch(firstDrop, /SINGLE_USER/, 'the first drop puts the database in single-user mode');
    assert.match(reset, /if \(sqlcmd\(`[^`]*DROP DATABASE[^`]*`\) !== 0\) \{[\s\S]*SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE/, 'single-user mode is not the fallback of a failed drop');
  });

  test('PortLessons AC-12 (3.20.1): the scaffold\'s ApiFixture drops with a plain DROP first and in single-user mode only when that drop fails', () => {
    const fixture = readFileSync(join(KIT, 'packs/dotnet-scaffold/templates/dotnet-scaffold/ApiFixture.cs.txt'), 'utf8');
    const drop = methodBody(fixture, 'private static async Task DropAsync()');
    assert.match(drop, /try\s*\{\s*await ExecuteOnMasterAsync\(\$"IF DB_ID\(N'\{s_databaseName\}'\) IS NOT NULL DROP DATABASE \[\{s_databaseName\}\];"\);\s*\}\s*catch \(SqlException\)\s*\{[\s\S]*SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE/,
      'DropAsync does not drop plainly first');
  });

  test('PortLessons AC-12 (3.20.1): the fixture gives a command 15 minutes, kills a command that timed out, and runs commands as argument arrays', () => {
    const fixture = template('ParityFixture.cs.txt');
    assert.match(fixture, /s_commandTimeout = TimeSpan\.FromMinutes\(15\)/);
    const runAsync = methodBody(fixture, 'private static async Task RunAsync(');
    assert.match(runAsync, /RunAsync\(string\[\] command\)/, 'RunAsync does not take an argument array');
    assert.doesNotMatch(fixture, /\.Split\(' '/, 'a command line is still split on spaces');
    assert.match(runAsync, /catch \(OperationCanceledException\)\s*\{\s*process\.Kill\(entireProcessTree: true\);/, 'a timed-out command is not killed');
  });

  test('PortLessons AC-12 (3.20.1): when the start fails and Stop fails too, the start\'s error is kept beside Stop\'s', () => {
    const initialize = methodBody(template('ParityFixture.cs.txt'), 'public async Task InitializeAsync()');
    assert.match(initialize, /catch \(Exception stopError\)\s*\{\s*throw new AggregateException\([^;]*startError, stopError\);\s*\}\s*throw;/, 'the start error is hidden when Stop fails');
  });

  test('PortLessons AC-12 (3.20.1): what the fixture and the first test already did better stays: Stop in a finally, IgnoreHTTPSErrors, the browser context disposed', () => {
    assert.match(methodBody(template('ParityFixture.cs.txt'), 'public async Task DisposeAsync()'), /finally\s*\{\s*await StopAsync\(\);/);
    mustSay(template('FirstParityTests.cs.txt'), [/IgnoreHTTPSErrors = true/, /await using var context = await parity\.Browser\.NewContextAsync/], 'the first parity test');
  });

  test('PortLessons AC-12 (3.20.1): the first parity test asserts the exact text, and its header asks for the original\'s source file and lines', () => {
    const first = template('FirstParityTests.cs.txt');
    assert.match(first, /\.ToHaveTextAsync\("<FirstTest\.Text>"\)/);
    assert.doesNotMatch(first, /ToContainTextAsync/);
    const header = first.slice(0, first.indexOf('\nusing '));
    assert.match(header, /<FirstTest\.Source>[^\n]*\n?[^\n]*file and (the )?lines/, 'the header does not ask for the original\'s file and lines');
    assert.match(first.slice(first.indexOf('\nusing ')), /\/\/ [^\n]*<FirstTest\.Source>/, 'the test does not name the source of its assertion');
  });

  test('PortLessons AC-12 (3.20.1): every dotnet test command of the verify template is quiet as the project\'s verify.commands (-v q --nologo)', () => {
    const { verify } = JSON.parse(template('verify-reference.json'));
    const tests = [...verify.reference.commands, verify.reference.integration.command, verify.integration.command].filter((c) => c.startsWith('dotnet test'));
    assert.equal(tests.length, 3);
    for (const command of tests) assert.match(command, / -v q --nologo$/, command);
  });
});

// PortLessons slice 5 (kit 3.21.0, amendment, AC-14 to AC-19): the first update of a port by the installer (Deskizr, 3.16.0
// to 3.20.0) lost the upgrade notes, lost them again on a re-run, recorded no kit, said two things for one kept file, named
// no missing .gitignore line and changed line endings. The installer of a kit copy runs against temporary projects.
describe('PortLessons slice 5: the update of a port, its checklist and its record (AC-14 to AC-19)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  /** A kit copy that plays an older kit of the given version; `change` may alter it further. */
  function kitAt(version, change = () => {}) {
    const old = kitCopy();
    const rules = join(old, '.claude/rules/spec-driven.md');
    writeFileSync(rules, readFileSync(rules, 'utf8').replace(/spec-driven-kit \d+\.\d+\.\d+/, `spec-driven-kit ${version}`));
    change(old);
    return old;
  }
  const checklistOf = (stdout) => {
    const at = stdout.indexOf('To do by hand');
    assert.notEqual(at, -1, `no checklist:\n${stdout}`);
    return stdout.slice(at).split(/\r?\n/).filter((line) => line.startsWith('- [ ] '));
  };
  const notesOf = (list) => list.filter((line) => /^- \[ \] \d+\.\d+\.\d+: /.test(line));
  const escape = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  const below = (a, b) => {
    const [x, y] = [a, b].map((v) => v.split('.').map(Number));
    for (let i = 0; i < 3; i++) if (x[i] !== y[i]) return x[i] < y[i];
    return false;
  };
  /** The Upgrade notes bullets of every CHANGELOG entry, read here on their own: [{ version, bullets }]. */
  const upgradeNotes = () => textOf('CHANGELOG.md').split(/^## (?=\d+\.\d+\.\d+)/m).slice(1).map((entry) => {
    const version = /^\d+\.\d+\.\d+/.exec(entry)[0];
    const at = entry.indexOf('### Upgrade notes');
    const notes = at === -1 ? '' : entry.slice(at).split(/^#{2,3} (?!Upgrade notes)/m)[0];
    return { version, bullets: notes.split(/\r?\n/).filter((line) => line.startsWith('- ')).map((line) => line.slice(2).trim()) };
  });
  const UPDATE = /node tools\/install\.mjs update/;

  test('PortLessons AC-14: every upgrade note with a manual step since the recorded version reaches the update checklist; a note that only names what the update installs is left out', () => {
    const dir = project();
    assert.equal(install(kitAt('3.3.0'), 'apply', dir, '--level', '2').status, 0);
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    const all = checklistOf(run.stdout).join('\n');
    let checked = 0;
    for (const { version, bullets } of upgradeNotes()) {
      if (!below('3.3.0', version) || below(KIT_NOW, version)) continue;
      // Slice 8 (BR-37): a note that starts with a condition is listed only where it holds; AC-36 tests those.
      const manual = bullets.filter((bullet) => !/^(When `|With the `)/.test(bullet) && bullet.split(/(?<=\.)\s+/).some((sentence) => !UPDATE.test(sentence)));
      for (const bullet of manual) {
        assert.ok(all.includes(bullet), `${version}: the note is not in the checklist: ${bullet}`);
        checked++;
      }
      if (manual.length) assert.doesNotMatch(all, new RegExp(`^- \\[ \\] ${escape(version)}: no upgrade notes`, 'm'), `${version} has manual steps but says no upgrade notes`);
    }
    assert.ok(checked > 20, `only ${checked} notes checked`);
    for (const version of ['3.16.0', '3.17.0', '3.18.0', '3.19.0', '3.20.0']) {
      assert.match(all, new RegExp(`^- \\[ \\] ${escape(version)}: \`node tools/install\\.mjs update <project>\` [^\\n]*\\. [A-Z]`, 'm'), `the manual steps of ${version} are not listed`);
    }
    assert.ok(!all.includes('installs the corrected templates and the guideline\'s harness line'), 'the 3.20.1 note that only names what the update installs is listed');
  });

  test('PortLessons AC-15: an update run again, with --overwrite of the kept file and without, prints the same upgrade notes from the version the project came from', () => {
    const dir = project();
    assert.equal(install(kitAt('3.16.0'), 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const kept = '.claude/templates/port-roadmap-template.md';
    writeFileSync(join(dir, kept), `${read(dir, kept)}\nThe project's own line.\n`);
    const first = install(kit, 'update', dir);
    assert.equal(first.status, 0, first.output);
    const notes = notesOf(checklistOf(first.stdout));
    assert.ok(notes.some((line) => line.startsWith('- [ ] 3.17.0: ')), first.stdout);
    assert.equal(record(dir).updatedFrom, '3.16.0');
    const second = install(kit, 'update', dir, '--overwrite', kept);
    assert.equal(second.status, 0, second.output);
    assert.match(second.stdout, new RegExp(`^To do by hand \\(kit ${escape(KIT_NOW)}, from 3\\.16\\.0\\):$`, 'm'), second.stdout);
    assert.deepEqual(notesOf(checklistOf(second.stdout)), notes, 'the re-run with --overwrite lost the notes');
    const third = install(kit, 'update', dir);
    assert.deepEqual(notesOf(checklistOf(third.stdout)), notes, 'a plain re-run lost the notes');
    assert.equal(record(dir).updatedFrom, '3.16.0');
    const newer = install(kitAt('99.0.0'), 'update', dir);
    assert.equal(newer.status, 0, newer.output);
    assert.equal(record(dir).updatedFrom, KIT_NOW, 'an update to a newer kit keeps the older from');
    assert.match(newer.stdout, new RegExp(`^To do by hand \\(kit 99\\.0\\.0, from ${escape(KIT_NOW)}\\):$`, 'm'));
  });

  // AC-16 as amended by slice 7 (BR-19, AC-32): the record keeps only kit.commit, never the kit folder, a machine path in a
  // committed file; the running kit's header still names its folder, and what is recorded is named by its commit only.
  test('PortLessons AC-16: the record holds the kit\'s commit, read from its .git without running git, and no folder; the update\'s header names the running kit\'s folder and commit, and the recorded commit', () => {
    const slash = (path) => path.split('\\').join('/');
    const plain = kitCopy();
    const dir = project();
    assert.equal(install(plain, 'apply', dir, '--level', '2').status, 0);
    assert.equal(record(dir).kit, undefined, 'a kit without .git leaves a kit entry in the record');
    const [A, B, C, D] = ['a', 'b', 'c', 'd'].map((x) => x.repeat(40));
    const cases = [
      ['a branch file', (k) => { mkdirSync(join(k, '.git/refs/heads'), { recursive: true }); writeFileSync(join(k, '.git/HEAD'), 'ref: refs/heads/main\n'); writeFileSync(join(k, '.git/refs/heads/main'), `${A}\n`); }, A],
      ['packed-refs', (k) => { mkdirSync(join(k, '.git'), { recursive: true }); writeFileSync(join(k, '.git/HEAD'), 'ref: refs/heads/feature/x\n'); writeFileSync(join(k, '.git/packed-refs'), `# pack-refs with: peeled fully-peeled sorted\n${D} refs/heads/other\n${B} refs/heads/feature/x\n`); }, B],
      ['a detached HEAD', (k) => { mkdirSync(join(k, '.git'), { recursive: true }); writeFileSync(join(k, '.git/HEAD'), `${C}\n`); }, C],
      ['a gitdir file of a worktree', (k) => {
        const common = tempDir('git-common');
        const own = join(common, 'worktrees/k');
        mkdirSync(join(common, 'refs/heads'), { recursive: true });
        mkdirSync(own, { recursive: true });
        writeFileSync(join(own, 'HEAD'), 'ref: refs/heads/wt\n');
        writeFileSync(join(own, 'commondir'), '../..\n');
        writeFileSync(join(common, 'refs/heads/wt'), `${D}\n`);
        writeFileSync(join(k, '.git'), `gitdir: ${slash(own)}\n`);
      }, D],
    ];
    for (const [what, plant, commit] of cases) {
      const k = kitCopy();
      plant(k);
      const target = project();
      assert.equal(install(k, 'apply', target, '--level', '2').status, 0);
      assert.deepEqual(record(target).kit, { commit }, what);
      const run = install(k, 'update', target);
      assert.equal(run.status, 0, run.output);
      assert.ok(run.stdout.includes(`from ${slash(k)} at ${commit.slice(0, 12)}`), `${what}: the header does not name the kit:\n${run.stdout}`);
      assert.match(run.stdout, new RegExp(`^installed there: ${escape(KIT_NOW)} at ${commit.slice(0, 12)}; `, 'm'), `${what}: the header does not name the recorded commit:\n${run.stdout}`);
    }
  });

  test('PortLessons AC-17: a kit file the project changed and its own file at a kit path are kept in every line of the output, never skipped', () => {
    const dir = project();
    const own = '.claude/templates/port-note-template.md';
    mkdirSync(join(dir, '.claude/templates'), { recursive: true });
    writeFileSync(join(dir, own), '# The project\'s own note\n');
    assert.equal(install(kit, 'apply', dir, '--level', '2', '--packs', 'porting').status, 0);
    const changed = '.claude/templates/port-roadmap-template.md';
    writeFileSync(join(dir, changed), `${read(dir, changed)}\nThe project's own line.\n`);
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    assert.equal(rows(run.stdout)[changed], 'modified, kept', run.stdout);
    assert.equal(rows(run.stdout)[own], 'collision, kept', run.stdout);
    assert.match(run.stdout, /^2 file\(s\) kept\./m);
    assert.match(run.stdout, new RegExp(`^kept, differs from kit ${escape(KIT_NOW)}: ${escape(changed)}$`, 'm'));
    assert.doesNotMatch(run.stdout, /skipped/i);
  });

  test('PortLessons AC-18: the update names the .gitignore lines the setup adds that the project lacks, and leaves the .gitignore as it is', () => {
    const gitignoreItems = (list) => list.filter((line) => line.startsWith('- [ ] .gitignore: '));
    const port = project();
    assert.equal(install(kit, 'apply', port, '--level', '2', '--packs', 'porting').status, 0);
    writeFileSync(join(port, '.gitignore'), 'bin/\n/artifacts/\n');
    const run = install(kit, 'update', port);
    assert.equal(run.status, 0, run.output);
    const items = gitignoreItems(checklistOf(run.stdout));
    // Slice 7 (BR-21 amended, AC-32): .claude/zyggy.lock joins the list, at every level.
    assert.equal(items.length, 3, run.stdout);
    assert.ok(items.some((line) => line.includes('`.claude/spec-driven.state.json`')), run.stdout);
    assert.ok(items.some((line) => line.includes('`.playwright-mcp/`')), run.stdout);
    assert.ok(items.some((line) => line.includes('`.claude/zyggy.lock`')), run.stdout);
    assert.equal(read(port, '.gitignore'), 'bin/\n/artifacts/\n', 'the update changed the .gitignore');
    const plain = project();
    assert.equal(install(kit, 'apply', plain, '--level', '2').status, 0);
    const none = gitignoreItems(checklistOf(install(kit, 'update', plain).stdout));
    assert.equal(none.length, 3, 'a project without .gitignore is not told its three lines');
    assert.ok(!none.some((line) => line.includes('.playwright-mcp/')), 'without porting .playwright-mcp/ is named');
    writeFileSync(join(port, '.gitignore'), 'artifacts/\r\n.claude/spec-driven.state.json\r\n.playwright-mcp\r\n/.claude/zyggy.lock\r\n');
    assert.deepEqual(gitignoreItems(checklistOf(install(kit, 'update', port).stdout)), [], 'a line already present is named');
  });

  test('PortLessons AC-19: a file the update replaces keeps its CRLF; a file it adds is LF whatever the kit folder holds; a CRLF project is told the warning is harmless', () => {
    const guard = '.claude/hooks/guard.mjs';
    const agent = '.claude/agents/spec-reviewer.md';
    const old = kitAt('3.20.0', (k) => writeFileSync(join(k, 'hooks/guard.mjs'), `${readFileSync(join(k, 'hooks/guard.mjs'), 'utf8')}\n// an older guard\n`));
    const crlfKit = kitCopy();
    writeFileSync(join(crlfKit, agent), readFileSync(join(crlfKit, agent), 'utf8').replace(/\r?\n/g, '\r\n'));
    const dir = project();
    assert.equal(install(old, 'apply', dir, '--level', '2').status, 0);
    writeFileSync(join(dir, guard), read(dir, guard).replace(/\r?\n/g, '\r\n'));
    rmSync(join(dir, agent));
    writeFileSync(join(dir, 'CLAUDE.md'), '# A project\r\n\r\n## Project settings\r\n');
    const run = install(crlfKit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    assert.equal(rows(run.stdout)[guard], 'update', run.stdout);
    const replaced = read(dir, guard);
    assert.doesNotMatch(replaced, /\/\/ an older guard/);
    assert.doesNotMatch(replaced, /(?<!\r)\n/, 'the replaced file has a bare LF');
    assert.equal(replaced.replace(/\r\n/g, '\n'), readFileSync(join(crlfKit, 'hooks/guard.mjs'), 'utf8').replace(/\r\n/g, '\n'));
    assert.equal(rows(run.stdout)[agent], 'add', run.stdout);
    assert.ok(!read(dir, agent).includes('\r'), 'the added file is not LF');
    assert.ok(checklistOf(run.stdout).some((line) => /LF will be replaced by CRLF/.test(line) && /harmless/.test(line)), run.stdout);
    writeFileSync(join(dir, 'CLAUDE.md'), '# A project\n');
    rmSync(join(dir, agent));
    assert.ok(!checklistOf(install(crlfKit, 'update', dir).stdout).some((line) => /LF will be replaced by CRLF/.test(line)), 'an LF project is told of the warning');
  });
});

// PortLessons slice 6 (kit 3.22.0, amendment, AC-20 to AC-25, AC-27): the lessons of the second ported item of the Deskizr
// port (P-001, kit 3.20.0). Integration: the installed `scripts/port.mjs` on the fixture; the installed texts and templates
// as a level 2 install with porting, dotnet-shared and porting-dotnet puts them in place; the mutation script's file filter.
describe('PortLessons slice 6: a deviation found mid-way, the cost cells, the note\'s paths (AC-20, AC-21, AC-23)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  /** DEV-2 of the fixture, approved for P-004 (in progress), proposed again: open, without a date. */
  const reopenDev2 = then(deviation('DEV-2', 'Decision', 'open'), deviation('DEV-2', 'Date', ''));
  /** A note for P-004 that lists DEV-2: the fixture's P-001 note under another id. */
  const noteOfP004 = (dir) => {
    const text = read(dir, NOTE).replace(/P-001/g, 'P-004').replace(/## Deviations(\r?\n)\r?\nnone/, '## Deviations$1$1DEV-2');
    mkdirSync(join(dir, '_port/items/P-004'), { recursive: true });
    writeFileSync(join(dir, '_port/items/P-004/note.md'), text);
  };

  test('PortLessons AC-20 (outer test): an item in progress whose deviation is open is green, and check names it as waiting for the owner on that deviation', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, reopenDev2);
    noteOfP004(dir);
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
    assert.match(run.output, /^port check: P-004 is in progress, waiting for the owner on DEV-2$/m);
  });

  test('PortLessons AC-20: from ported on, an open deviation stays a fault', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, reopenDev2);
    edit(dir, ROADMAP, item('P-004', 'State', 'ported'));
    assertRed(dir, ROADMAP, /P-004: state ported with deviation DEV-2 not approved/);
  });

  test('PortLessons AC-20: an empty Decision is a fault that names open as the way to write an undecided one', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, deviation('DEV-1', 'Decision', ''));
    assertRed(dir, DEVIATIONS, /DEV-1: the decision is empty: write open while the owner has not decided/);
  });

  test('PortLessons AC-20: next names the item in progress that an open deviation holds back', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, reopenDev2);
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^- DEV-2: open, holds back P-004 \(in progress\)$/m);
  });

  test('PortLessons AC-20: with no item todo, next waits for the owner on the open deviation of an item in progress, not "nothing left to port"', () => {
    const { dir } = portTarget(kit);
    edit(dir, DEVIATIONS, reopenDev2);
    edit(dir, ROADMAP, then(item('P-002', 'State', 'accepted'), item('P-003', 'State', 'accepted')));
    const run = portRun(dir, 'next');
    assert.equal(run.status, 3, run.output);
    assert.match(run.output, /^waiting: DEV-2$/m);
    assert.match(run.output, /^- DEV-2: open, holds back P-004 \(in progress\)$/m);
    assert.doesNotMatch(run.output, /nothing left to port/);
  });

  test('PortLessons AC-20: the installed rule and port-item say what an agent does with a deviation found while an item is in progress, and open is the one way to write an undecided decision', () => {
    const { dir } = portTarget(kit);
    const rule = read(dir, RULE);
    mustSay(rule, [/deviation found while an item is `in progress`[^.]*Decision `open`/, /implements nothing for it/, /finishes and commits the rest/, /stops before `ported`/,
      /`node scripts\/port\.mjs check` reports[^.]*waiting for the owner/, /`node scripts\/port\.mjs next` names[^.]*`in progress`/, /`open` is the one way to write an undecided decision[^.]*never left empty/], 'the installed porting rule');
    const portItem = read(dir, '.claude/skills/port-item/SKILL.md');
    mustSay(sectionOf(portItem, '## 3. '), [/found while the item is `in progress`/, /Decision `open`/, /implement nothing for it/, /finish and commit/i, /stop before `ported`/, /waiting for the owner on/], 'port-item § 3');
    mustSay(read(dir, '.claude/templates/port-deviations-template.md'), [/`open`[^.]*never left empty/], 'the deviation template');
  });

  test('PortLessons AC-21: an empty cost cell of an item in progress is red and names pending as its repair; port-item step 1.4 writes pending into the three cells', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, item('P-004', 'Elapsed', ''));
    assertRed(dir, ROADMAP, /P-004: Elapsed is empty while the state is in progress: write pending until the figure is known/);
    const step14 = read(dir, '.claude/skills/port-item/SKILL.md').split(/\r?\n/).find((line) => line.startsWith('4. Branch (BR-11)')) ?? '';
    mustSay(step14, [/`in progress`[^.]*write `pending` into its Agent cost, Elapsed and Owner time cells/], 'port-item step 1.4');
  });

  test('PortLessons AC-23 (outer test): code spans in a note\'s Source and Target paths that are no path are not read as paths; a path that does not exist still is red', () => {
    const { dir } = portTarget(kit);
    const words = ' (`finally`, `/about`, `.resx`, `Deskizr.Contracts`, `ticketdesk:HomeEnabled`, `HomeController.Index`, `X-509`)';
    edit(dir, NOTE, (t) => t.replace('`Domain/Model/`', `\`Domain/Model/\`${words}`).replace('`tests/Tickets/`', `\`tests/Tickets/\`${words}`));
    const green = portRun(dir, 'check');
    assert.equal(green.status, 0, green.output);
    edit(dir, NOTE, (t) => t.replace('`tests/Tickets/`', '`tests/Tickets/`, `src/Missing.src`, `Missing.cs`'));
    assertRed(dir, NOTE, /Target paths: `src\/Missing\.src` does not exist in the project/);
    assertRed(dir, NOTE, /Target paths: `Missing\.cs` does not exist in the project/);
  });

  test('PortLessons AC-23: the note template says which code spans of Source and Target paths are read as paths', () => {
    const { dir } = portTarget(kit);
    mustSay(sectionOf(read(dir, '.claude/templates/port-note-template.md'), '## Source paths'), [/looks like a path[^.]*holds a \/ or ends in a file extension/, /Target paths/, /any other code span is not read/], 'the note template');
  });
});

describe('PortLessons slice 6: the reference run\'s processes, the client\'s Program.cs, resources and the Refit registration (AC-22, AC-24, AC-25, AC-27)', () => {
  let dir;
  before(() => {
    const kit = kitCopy();
    dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet');
    assert.equal(run.status, 0, run.output);
  });
  after(cleanup);
  const NEVER_BY_PORT = /never (ended|end a process) by (the|its) port[^.]*(PID 4|http\.sys)/;
  const BY_PID = /recorded pid or[^.]*process name and (its )?command line/;

  test('PortLessons AC-22: the installed guideline says the reference Start refuses when its address answers, Build keeps the pid file through its clean, and a process is never ended by its port', () => {
    const guideline = read(dir, DOTNET_RULE_TARGET);
    mustSay(sectionOf(guideline, '## What the original needs to run'), [/Start refuses when its address already answers/, /Build[^.]*keeps[^.]*pid file[^.]*clean/, NEVER_BY_PORT, BY_PID], 'the guideline\'s reference run');
    mustSay(sectionOf(guideline, '## The parity harness'), [/Start refuses when its address already answers/, /pid file[^.]*clean/], 'the guideline\'s parity harness section');
  });

  test('PortLessons AC-22: the installed run-reference writes Start and Build that way and never ends a process by its port', () => {
    mustSay(sectionOf(read(dir, '.claude/skills/run-reference/SKILL.md'), '## 4. '), [/Start refuses when its address already answers/, /Build[^.]*keeps[^.]*pid file[^.]*clean/, NEVER_BY_PORT, BY_PID], 'run-reference § 4');
  });

  test('PortLessons AC-22: the harness templates stop by the recorded pid, never by the port', () => {
    mustSay(read(dir, '.claude/templates/porting-dotnet/port-run.mjs.txt'), [/by the recorded pid/, NEVER_BY_PORT], 'the run script template');
    mustSay(read(dir, '.claude/templates/porting-dotnet/ParityFixture.cs.txt'), [/reference run's Start refuses when its address already answers/], 'the fixture template');
  });

  test('PortLessons AC-24: the mutation check leaves out a Blazor WebAssembly client\'s Program.cs by itself, and keeps an API\'s', async () => {
    const { productionFiles } = await import(pathToFileURL(join(KIT, 'packs/dotnet-shared/scripts/mutation-check.mjs')).href);
    const texts = {
      'src/Host/Web/Client/Program.cs': 'public static class Program { public static async Task Main(string[] args) { var builder = WebAssemblyHostBuilder.CreateDefault(args); } }',
      'src/Host/Web/Api/Program.cs': 'public sealed class Program { public static void Main(string[] args) { var builder = WebApplication.CreateBuilder(args); } }',
      'src/Host/Web/Client/HomeViewModel.cs': 'public sealed class HomeViewModel { }',
    };
    assert.deepEqual(productionFiles(Object.keys(texts), (path) => texts[path]), ['src/Host/Web/Api/Program.cs', 'src/Host/Web/Client/HomeViewModel.cs']);
    mustSay(sectionOf(read(dir, DOTNET_RULE_TARGET), '## The testing rules'), [/client's `Program\.cs`[^.]*left out of the mutation check by the check itself/i, /no coverage/], 'the guideline\'s testing section');
  });

  test('PortLessons AC-25: the installed guideline says how .resx files carry over: with their Designer file, the namespace renamed, NeutralLanguage set', () => {
    mustSay(read(dir, DOTNET_RULE_TARGET), [/`\.resx`[^.]*carry over[^.]*`\.Designer\.cs`/, /namespace renamed to the (target )?project's root namespace/, /`<NeutralLanguage>`/, /CA1824/], 'the guideline on resources');
  });

  test('PortLessons AC-27: the installed guideline names the test that proves a Refit client\'s registration and route', () => {
    mustSay(sectionOf(read(dir, DOTNET_RULE_TARGET), '## The testing rules'), [/fakes? the Refit interface[^.]*leaves? the client's registration and (its )?route untested/,
      /real Refit client[^.]*client's own registrations[^.]*only the primary (HTTP )?(message )?handler faked/, /`HttpMessageHandlerBuilderActions`/, /`ConfigureHttpClientDefaults`[^.]*does not reach/], 'the guideline\'s testing section');
  });
});

// PortLessons slice 7 (AC-28 to AC-32), the third round of Deskizr's lessons (P-001's parity review, kit 3.24.0): the parity
// reviewer with the browser, a clean stop on DIFFERENCES, the layout's behaviour a flow covers, a deviation pinned by a test
// never seen failing, and the install record without the kit folder. Integration: installed texts, port.mjs in a temporary
// port, and the installer of a kit copy against temporary projects.
const NOT_SEEN_RED = 'not seen red: DEV-2 keeps behaviour the port already has (`Menu_CurrentPage_IsHighlighted`)';
describe('PortLessons slice 7: the parity review with its browser, a clean stop on DIFFERENCES, the layout\'s behaviour, a test never seen failing (AC-28 to AC-31)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const listDev2 = (t) => t.replace(/## Deviations(\r?\n)\r?\nnone/, '## Deviations$1$1DEV-2');

  test('PortLessons AC-28: port-item starts the parity reviewer in the foreground, never as a background subagent, with the browser MCP tools allowed; without them the reviewer answers NOT WALKED; the reviewer still names no tools', () => {
    const { dir } = portTarget(kit);
    const portItem = read(dir, '.claude/skills/port-item/SKILL.md');
    const step2 = sectionOf(portItem, '## 5. ').split(/\r?\n/).find((line) => line.startsWith('2. ')) ?? '';
    mustSay(step2, [/in the foreground/, /never as a background subagent/, /browser tool[^.]*MCP/, /a job or (a )?session that runs `?port-item`?[^.]*must allow/i, /NOT WALKED/], 'port-item § 5 step 2');
    mustSay(portItem.split(/^## 1\. /m)[0], [/must allow the browser MCP tools/], 'port-item\'s unattended paragraph');
    assert.doesNotMatch(/^---\r?\n([\s\S]*?)\r?\n---/.exec(read(dir, '.claude/agents/parity-reviewer.md'))?.[1] ?? '', /^tools:/m, 'the parity reviewer narrows its tools to a list (Porting AC-31, AC-45)');
  });

  test('PortLessons AC-29: on DIFFERENCES a run told not to repair stops cleanly, and the next run takes the item up from the recorded differences', () => {
    const { dir } = portTarget(kit);
    const portItem = read(dir, '.claude/skills/port-item/SKILL.md');
    const differences = sectionOf(portItem, '## 5. ').split(/\r?\n/).find((line) => line.trim().startsWith('- DIFFERENCES:')) ?? '';
    mustSay(differences, [/told not to repair/, /back to `in progress`/, /Verdict line/, /each difference the report names[^.]*under Review/, /nothing else/, /next run of this skill on the item/],
      'port-item § 5, DIFFERENCES');
    const step2 = sectionOf(portItem, '## 1. ').split(/\r?\n/).find((line) => line.startsWith('2. ')) ?? '';
    mustSay(step2, [/`in progress` item whose note holds the verdict DIFFERENCES/], 'port-item § 1 step 2');
  });

  test('PortLessons AC-29: a note in progress with a DIFFERENCES verdict and its differences under Review is green', () => {
    const { dir } = portTarget(kit);
    edit(dir, ROADMAP, item('P-001', 'State', 'in progress'));
    edit(dir, NOTE, (t) => t.replace(/## Review(\r?\n)/, '## Review$1$1- **Verdict**: DIFFERENCES (1), 2026-12-09, artifacts/P-001-parity-report.md$1- **Difference 1**: the menu does not highlight the current page on the port (W-1)$1'));
    assert.match(read(dir, NOTE), /- \*\*Difference 1\*\*/);
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
  });

  test('PortLessons AC-30: the guideline says a menu\'s current-page highlight and a dropdown closed by a click outside it are behaviour a flow covers, pinned by the item\'s parity tests before the review', () => {
    const dotnet = project();
    assert.equal(install(kit, 'apply', dotnet, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet').status, 0);
    mustSay(sectionOf(read(dotnet, DOTNET_RULE_TARGET), '## The walk-through'), [/highlight[^.;]*current page/, /dropdown[^.;]*click outside/, /parity tests pin (them|it) before the (parity )?review/], 'the guideline\'s walk-through');
  });

  test('PortLessons AC-31 (outer test): a ported note whose Seen red line is the recorded form for a test never seen failing, its deviation listed and approved, is green; alone or after a failure message', () => {
    for (const value of [NOT_SEEN_RED, `Ticket_StoredAndRead_KeepsTitleAndState: expected state Open, got null; ${NOT_SEEN_RED}`]) {
      const { dir } = portTarget(kit);
      edit(dir, NOTE, then(listDev2, proofLine('Seen red on the port', value)));
      const run = portRun(dir, 'check');
      assert.equal(run.status, 0, `${value}\n${run.output}`);
    }
  });

  for (const [what, value] of [
    ['a claim without the form', 'not seen red: the port already highlights the page'],
    ['the form without its tests', 'not seen red: DEV-2 keeps behaviour the port already has'],
    ['the form with more text after it', `${NOT_SEEN_RED}, checked by hand`],
    ['none', 'none'],
    ['n/a', 'n/a'],
    ['never', 'never red, the behaviour was there'],
    ['a claim in words inside the line', 'Menu_CurrentPage_IsHighlighted was never seen red: the port already had it'],
  ]) {
    test(`PortLessons AC-31: a ported note whose Seen red line is ${what} is red`, () => {
      const { dir } = portTarget(kit);
      edit(dir, NOTE, then(listDev2, proofLine('Seen red on the port', value)));
      assertRed(dir, NOTE, /state ported without the Proof line Seen red on the port/);
    });
  }

  test('PortLessons AC-31: the recorded form names a deviation the note\'s Deviations does not list: red', () => {
    const { dir } = portTarget(kit);
    edit(dir, NOTE, proofLine('Seen red on the port', NOT_SEEN_RED));
    assertRed(dir, NOTE, /Proof line Seen red on the port: DEV-2 is not in the note's Deviations/);
  });

  test('PortLessons AC-31: the recorded form on a deviation that is not approved: red', () => {
    const { dir } = portTarget(kit);
    edit(dir, NOTE, then(listDev2, proofLine('Seen red on the port', NOT_SEEN_RED.replace('DEV-2', 'DEV-1')), (t) => t.replace(/^DEV-2$/m, 'DEV-1')));
    assertRed(dir, NOTE, /deviation DEV-1 is not approved/);
  });

  test('PortLessons AC-31: port-item, the note template and the rule say how a test never seen failing is recorded, and that the mutation check is not run again when no production file changed', () => {
    const { dir } = portTarget(kit);
    const form = /not seen red: DEV-<n> keeps behaviour the port already has \(`<test>`/;
    const step32 = read(dir, '.claude/skills/port-item/SKILL.md').split(/\r?\n/).find((line) => line.startsWith('2. **Seen red on the port.**')) ?? '';
    mustSay(step32, [/approved deviation/, /keeps behaviour the port already has/, /never seen failing/, form, /mutation check is not run again[^.]*no production file changed/], 'port-item step 3.2');
    mustSay(read(dir, '.claude/templates/port-note-template.md').split(/\r?\n/).find((line) => line.startsWith('- **Seen red on the port**:')) ?? '', [/never seen failing/, /not seen red: DEV-n keeps behaviour the port already has \(`test`\)/, /listed under Deviations/], 'the note template\'s Seen red line');
    mustSay(read(dir, RULE), [form], 'the installed porting rule');
  });
});

describe('PortLessons slice 7: the install record without the kit folder, and .claude/zyggy.lock (AC-32)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('PortLessons AC-32 (outer test): an update of a record written by 3.21.0 to 3.23.0 drops kit.folder and names no recorded folder', () => {
    const k = kitCopy();
    mkdirSync(join(k, '.git/refs/heads'), { recursive: true });
    writeFileSync(join(k, '.git/HEAD'), 'ref: refs/heads/main\n');
    writeFileSync(join(k, '.git/refs/heads/main'), `${'e'.repeat(40)}\n`);
    const dir = project();
    assert.equal(install(k, 'apply', dir, '--level', '2').status, 0);
    const file = join(dir, '.claude/spec-driven.install.json');
    const old = JSON.parse(readFileSync(file, 'utf8'));
    writeFileSync(file, JSON.stringify({ ...old, kit: { folder: 'D:/an/other/machine/kit', commit: 'f'.repeat(40) } }, null, 2));
    const run = install(k, 'update', dir);
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(record(dir).kit, { commit: 'e'.repeat(40) });
    assert.ok(!readFileSync(file, 'utf8').includes('folder'), 'the record still holds a folder');
    const recorded = run.stdout.split(/\r?\n/).find((line) => line.startsWith('installed there: ')) ?? '';
    assert.match(recorded, new RegExp(`at ${'f'.repeat(12)};`), run.stdout);
    assert.ok(!recorded.includes('D:/an/other/machine/kit'), `the recorded folder is printed:\n${recorded}`);
  });

  test('PortLessons AC-32: /setup step 7 adds .claude/zyggy.lock to the .gitignore', () => {
    const step = textOf('.claude/skills/setup/SKILL.md').split(/\r?\n/).find((line) => line.startsWith('Add `.claude/spec-driven.state.json` and `artifacts/`')) ?? '';
    mustSay(step, [/`\.claude\/zyggy\.lock`/, /job runner/], 'setup step 7');
  });
});

// PortLessons slice 8 (kit 3.25.0, amendment, AC-33 to AC-36): a job session gets no MCP server from a user-level plugin,
// so a port's browser tool is the project's own MCP server; the update's checklist lists only the notes whose condition
// holds. The installer of a kit copy runs against temporary projects; the texts are read installed.
/** Kit 3.25.1: the Playwright MCP tools a job names one by one, since a job runner may refuse a wildcard rule. */
const PLAYWRIGHT_TOOLS = ['click', 'close', 'console_messages', 'drag', 'drop', 'emulate_media', 'evaluate', 'file_upload', 'fill_form', 'find',
  'handle_dialog', 'hover', 'navigate', 'navigate_back', 'network_request', 'network_requests', 'press_key', 'resize', 'select_option', 'snapshot',
  'tabs', 'take_screenshot', 'type', 'wait_for'];
const PLAYWRIGHT_JOB_TOOLS = (server) => PLAYWRIGHT_TOOLS.map((tool) => `mcp__${server}__browser_${tool}`);

describe('PortLessons slice 8: the browser tool as the project\'s own MCP server (AC-33 to AC-35)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const json = (dir, rel) => JSON.parse(read(dir, rel));
  const port = () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting');
    assert.equal(run.status, 0, run.output);
    return dir;
  };

  test('PortLessons AC-33 (outer test): browser writes the server playwright to .mcp.json, enables it and allows its tools next to the guard; a second run adds nothing', () => {
    const dir = port();
    const run = install(kit, 'browser', dir);
    assert.equal(run.status, 0, run.output);
    const server = json(dir, '.mcp.json').mcpServers.playwright;
    assert.ok(server, `no server playwright:\n${read(dir, '.mcp.json')}`);
    // 3.25.1: npx on every OS, Windows included (no cmd /c), so a committed .mcp.json is the same on every machine.
    assert.deepEqual(server, { command: 'npx', args: ['@playwright/mcp@latest', '--headless', '--isolated'] });
    const settings = json(dir, '.claude/settings.json');
    assert.deepEqual(settings.enabledMcpjsonServers, ['playwright']);
    assert.ok(settings.permissions.allow.includes('mcp__playwright__*'), JSON.stringify(settings));
    assert.match(JSON.stringify(settings.hooks), /guard\.mjs/, 'the guard is gone from settings.json');
    assert.match(run.stdout, /^browser tool: the MCP server playwright of \.mcp\.json; its tools mcp__playwright__\*/m, run.stdout);
    // 3.25.1: a job runner may refuse the wildcard; the command prints the job's tool rules one by one.
    const jobLine = run.stdout.split(/\r?\n/).find((line) => line.startsWith('job tools: ')) ?? '';
    assert.match(jobLine, /one by one/, run.stdout);
    assert.deepEqual(jobLine.slice(jobLine.lastIndexOf(': ') + 2).split(', '), PLAYWRIGHT_JOB_TOOLS('playwright'));
    const before = [read(dir, '.mcp.json'), read(dir, '.claude/settings.json')];
    const again = install(kit, 'browser', dir);
    assert.equal(again.status, 0, again.output);
    assert.match(again.stdout, /^browser tool: nothing to add/m, again.stdout);
    assert.deepEqual([read(dir, '.mcp.json'), read(dir, '.claude/settings.json')], before);
  });

  test('PortLessons AC-33: a server of the same package under another name is kept and used; every other entry of .mcp.json and settings.json stays', () => {
    const dir = port();
    const mcp = { mcpServers: { db: { command: 'db-mcp', args: [] }, browser: { command: 'npx', args: ['@playwright/mcp@0.0.40', '--browser', 'msedge'] } } };
    writeFileSync(join(dir, '.mcp.json'), JSON.stringify(mcp, null, 2));
    edit(dir, '.claude/settings.json', (t) => JSON.stringify({ ...JSON.parse(t), enabledMcpjsonServers: ['db'], permissions: { allow: ['Bash(npm test)'] } }, null, 2));
    const run = install(kit, 'browser', dir);
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(json(dir, '.mcp.json'), mcp, 'an entry of .mcp.json was changed or added');
    const settings = json(dir, '.claude/settings.json');
    assert.deepEqual(settings.enabledMcpjsonServers, ['db', 'browser']);
    assert.deepEqual(settings.permissions.allow, ['Bash(npm test)', 'mcp__browser__*']);
    assert.ok(run.stdout.includes(`job tools: `) && run.stdout.includes(PLAYWRIGHT_JOB_TOOLS('browser').join(', ')), run.stdout);
  });

  test('PortLessons AC-33: an entry named playwright is never replaced, and a .mcp.json that is no JSON writes nothing', () => {
    const dir = port();
    const own = { mcpServers: { playwright: { command: 'node', args: ['my-browser.js'] } } };
    writeFileSync(join(dir, '.mcp.json'), JSON.stringify(own));
    assert.equal(install(kit, 'browser', dir).status, 0);
    assert.deepEqual(json(dir, '.mcp.json'), own);
    const broken = port();
    writeFileSync(join(broken, '.mcp.json'), '{ "mcpServers": ');
    const settings = read(broken, '.claude/settings.json');
    const run = install(kit, 'browser', broken);
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /\.mcp\.json is not valid JSON[^\n]*nothing was written/);
    assert.equal(read(broken, '.mcp.json'), '{ "mcpServers": ');
    assert.equal(read(broken, '.claude/settings.json'), settings);
  });

  test('PortLessons AC-33 (3.25.2): browser reads .mcp.json and .claude/settings.json before it writes either: an invalid settings.json writes no .mcp.json and is named', () => {
    const dir = port();
    writeFileSync(join(dir, '.claude/settings.json'), '{ "hooks": ');
    const run = install(kit, 'browser', dir);
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /\.claude\/settings\.json is not valid JSON[^\n]*nothing was written/, run.output);
    assert.ok(!existsSync(join(dir, '.mcp.json')), `.mcp.json was written:\n${existsSync(join(dir, '.mcp.json')) ? read(dir, '.mcp.json') : ''}`);
    assert.equal(read(dir, '.claude/settings.json'), '{ "hooks": ');
  });

  test('PortLessons AC-34 (3.25.2): the update of a port whose .mcp.json is not valid JSON does not crash: its checklist names the file, and it exits 0', () => {
    const dir = port();
    writeFileSync(join(dir, '.mcp.json'), '{ "mcpServers": ');
    const run = install(kit, 'update', dir);
    assert.equal(run.status, 0, run.output);
    assert.ok(run.stdout.includes('- [ ] .mcp.json is not valid JSON: fix it, then run the browser command'), run.stdout);
    assert.ok(run.stdout.includes('- [ ] review the diff in the project and commit it'), `the checklist did not end:\n${run.stdout}`);
    assert.equal(read(dir, '.mcp.json'), '{ "mcpServers": ');
  });

  test('PortLessons AC-34: the update\'s checklist of a port without the server names the browser command with the kit\'s folder; once it ran, and without porting, it names none', () => {
    const dir = port();
    const item = (stdout) => stdout.split(/\r?\n/).filter((line) => line.startsWith('- [ ] the browser tool of the walk-through lacks'));
    const first = install(kit, 'update', dir);
    assert.equal(first.status, 0, first.output);
    const [line] = item(first.stdout);
    assert.ok(line, first.stdout);
    for (const part of ['.mcp.json: the server playwright', 'enabledMcpjsonServers playwright', 'permissions.allow mcp__playwright__*',
      `node ${kit.split('\\').join('/')}/tools/install.mjs browser ${dir.split('\\').join('/')}`, '**Browser tool**', 'every job that runs port-item',
      'one by one', 'spec 66', PLAYWRIGHT_JOB_TOOLS('playwright').join(', ')]) {
      assert.ok(line.includes(part), `the item lacks ${part}:\n${line}`);
    }
    assert.ok(!existsSync(join(dir, '.mcp.json')), 'the update wrote .mcp.json');
    assert.equal(install(kit, 'browser', dir).status, 0);
    assert.deepEqual(item(install(kit, 'update', dir).stdout), []);
    const plain = project();
    assert.equal(install(kit, 'apply', plain, '--level', '2').status, 0);
    assert.deepEqual(item(install(kit, 'update', plain).stdout), []);
  });

  test('PortLessons AC-35: setup runs the browser command for a port and names where the server is set; port-item names the tools by the Browser tool line and checks for them before the review; the porting pack names no browser tool', () => {
    const setup = textOf('.claude/skills/setup/SKILL.md');
    mustSay(setup, [/`node tools\/install\.mjs browser <project>`/, /job session gets no MCP server from a user-level plugin/, /never replaces an entry of `\.mcp\.json`/,
      /`enabledMcpjsonServers`/, /`mcp__<server>__\*`/, /one place, `tools\/install\.mjs`/, /`npx @playwright\/mcp@latest --headless --isolated`/], 'setup');
    const dir = port();
    const portItem = read(dir, '.claude/skills/port-item/SKILL.md');
    mustSay(portItem.split(/^## 1\. /m)[0], [/must allow the browser MCP tools \(the `mcp__<server>__\*` entry the Project settings' \*\*Browser tool\*\* line names\)/, /`\.mcp\.json`/, /no user-level plugin's server/], 'port-item\'s unattended paragraph');
    const step2 = sectionOf(portItem, '## 5. ').split(/\r?\n/).find((line) => line.startsWith('2. ')) ?? '';
    mustSay(step2, [/Before you start it, check that this session lists a tool of that server/, /When it lists none, do not start the reviewer/, /cannot be started/], 'port-item § 5 step 2');
    for (const source of packSources(KIT, 'porting')) assert.deepEqual(stackHits(source.text), [], `${source.rel} names a stack or a browser tool`);
    mustSay(textOf('.claude/templates/project-settings.md'), [/install\.mjs browser <project>/], 'the Project settings template');
  });

  test('PortLessons AC-33 (3.25.1): the kit names no cmd /c for the server, and where it tells a job what to allow it says one by one, with the full list, and the wildcard only once zyggy spec 66 ships', () => {
    const install = textOf('tools/install.mjs');
    assert.ok(!/'cmd'|'\/c'/.test(install), 'install.mjs still writes cmd /c');
    for (const tool of PLAYWRIGHT_TOOLS) assert.ok(install.includes(`'${tool}'`), `install.mjs lacks the tool ${tool}`);
    const list = PLAYWRIGHT_JOB_TOOLS('playwright');
    const template = textOf('.claude/templates/project-settings.md').split(/\r?\n/).find((line) => line.startsWith('- **Browser tool**')) ?? '';
    mustSay(template, [/one by one/, /spec 66/], 'the Browser tool line');
    assert.ok(template.includes(list.join(', ')), `the Browser tool line lacks the full list:\n${template}`);
    const readme = textOf('README.md');
    mustSay(readme, [/one by one/, /spec 66/], 'README');
    assert.ok(!readme.includes('cmd /c'), 'README names cmd /c');
    assert.ok(readme.includes(PLAYWRIGHT_TOOLS.join(', ')), 'README lacks the full list');
    const entry = textOf('CHANGELOG.md').split(/^## /m).find((part) => part.startsWith('3.25.1 ')) ?? '';
    mustSay(entry, [/one by one/, /spec 66/, /`npx` on every OS/], 'CHANGELOG 3.25.1');
    assert.ok(entry.includes(list.map((rule) => `\`${rule}\``).join(', ')), 'the 3.25.1 upgrade note lacks the full list');
    const setup = textOf('.claude/skills/setup/SKILL.md');
    mustSay(setup, [/`BROWSER_TOOLS`/, /one by one/, /spec 66/, /`permissions\.allow` keeps the wildcard/], 'setup');
    const portItem = textOf('packs/porting/skills/port-item/SKILL.md');
    mustSay(portItem.split(/^## 1\. /m)[0], [/one by one, each tool that line lists/, /spec 66/], 'port-item\'s unattended paragraph');
    mustSay(sectionOf(portItem, '## 5. '), [/each tool that line lists, named one by one/], 'port-item § 5');
  });
});

describe('PortLessons slice 8: the update\'s checklist lists a note only when its condition holds (AC-36)', () => {
  after(cleanup);
  const NOTES = [
    'When `.gitignore` lacks `.claude/zyggy.lock`: add the lock line.',
    'When `.gitignore` holds `secret.txt`: take secret.txt out.',
    'With the `porting` pack: the port step.',
    'With the `azure-deploy` pack: the azure step.',
    'When `node scripts/port.mjs check` is red on `Seen red on the port`: write the Seen red line in a recorded form.',
    'The step for everyone.',
  ];
  /** A kit copy at 9.0.0 whose CHANGELOG holds one entry with the notes above. */
  function kitWithNotes() {
    const k = kitCopy();
    const rules = join(k, '.claude/rules/spec-driven.md');
    writeFileSync(rules, readFileSync(rules, 'utf8').replace(/spec-driven-kit \d+\.\d+\.\d+/, 'spec-driven-kit 9.0.0'));
    writeFileSync(join(k, 'CHANGELOG.md'), `# Changelog\n\n## 9.0.0 (2026-12-09): planted\n\n- planted\n\n### Upgrade notes\n\n${NOTES.map((note) => `- ${note}`).join('\n')}\n`);
    return k;
  }
  const listed = (stdout) => NOTES.filter((note) => stdout.includes(`- [ ] 9.0.0: ${note}`));
  const recordAt = (dir, version) => {
    const file = join(dir, '.claude/spec-driven.install.json');
    writeFileSync(file, JSON.stringify({ ...JSON.parse(readFileSync(file, 'utf8')), kitVersion: version }, null, 2));
  };

  test('PortLessons AC-36 (outer test): a port whose .gitignore holds the lock line and whose check is green sees the porting note and the plain one only', () => {
    const k = kitWithNotes();
    const { dir } = portTarget(k);
    writeFileSync(join(dir, '.gitignore'), '/.claude/zyggy.lock\r\n');
    recordAt(dir, '3.24.0');
    const run = install(k, 'update', dir);
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(listed(run.stdout), [NOTES[2], NOTES[5]], run.stdout);
  });

  test('PortLessons AC-36: without the lock line, with secret.txt ignored and a red Seen red line, those notes are listed too; azure-deploy\'s never', () => {
    const k = kitWithNotes();
    const { dir } = portTarget(k);
    writeFileSync(join(dir, '.gitignore'), 'secret.txt\n');
    edit(dir, NOTE, proofLine('Seen red on the port', 'none'));
    recordAt(dir, '3.24.0');
    const run = install(k, 'update', dir);
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(listed(run.stdout), [NOTES[0], NOTES[1], NOTES[2], NOTES[4], NOTES[5]], run.stdout);
  });

  test('PortLessons AC-36: without the porting pack the porting note is left out, and a missing script is never red', () => {
    const k = kitWithNotes();
    const dir = project();
    assert.equal(install(k, 'apply', dir, '--level', '2').status, 0);
    recordAt(dir, '3.24.0');
    const run = install(k, 'update', dir);
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(listed(run.stdout), [NOTES[0], NOTES[5]], run.stdout);
  });

  test('PortLessons AC-36: the README names the conditions an upgrade note may start with', () => {
    mustSay(textOf('README.md'), [/When `<path>` lacks `<text>`/, /With the `<pack>` pack/, /is red on `<text>`/], 'the README');
  });

  test('PortLessons AC-36: the kit\'s own notes of 3.24.0 on the lock line and the Seen red line carry their condition', () => {
    const entry = textOf('CHANGELOG.md').split(/^## /m).find((part) => part.startsWith('3.24.0 '));
    const notes = entry.split(/### Upgrade notes/)[1];
    assert.match(notes, /^- When `\.gitignore` lacks `\.claude\/zyggy\.lock`: /m);
    assert.match(notes, /^- When `node scripts\/port\.mjs check` is red on `Seen red on the port`: /m);
  });

  test('PortLessons AC-36 (3.25.2): a .gitignore condition matches a whole line: a comment or a longer line naming the text does not hold it, a leading or trailing / does', () => {
    const k = kitWithNotes();
    const dir = project();
    assert.equal(install(k, 'apply', dir, '--level', '2').status, 0);
    for (const [ignore, lacks] of [['# .claude/zyggy.lock\n.claude/zyggy.lock.bak\n', true], ['  /.claude/zyggy.lock  \r\n', false], ['secret.txt.old\n', true]]) {
      writeFileSync(join(dir, '.gitignore'), ignore);
      recordAt(dir, '3.24.0');
      const run = install(k, 'update', dir);
      assert.equal(run.status, 0, run.output);
      assert.equal(listed(run.stdout).includes(NOTES[0]), lacks, `.gitignore ${JSON.stringify(ignore)}:\n${run.stdout}`);
      assert.equal(listed(run.stdout).includes(NOTES[1]), false, `.gitignore ${JSON.stringify(ignore)} holds no line secret.txt:\n${run.stdout}`);
    }
  });

  test('PortLessons AC-36 (3.25.2): the 3.24.0 lock note is split: the .gitignore line under its condition, git rm --cached a note of its own that does not hang on the .gitignore', () => {
    const entry = textOf('CHANGELOG.md').split(/^## /m).find((part) => part.startsWith('3.24.0 '));
    const notes = entry.split(/### Upgrade notes/)[1].split(/\r?\n/).filter((line) => line.startsWith('- '));
    const ignoreNote = notes.find((line) => line.startsWith('- When `.gitignore` lacks `.claude/zyggy.lock`: ')) ?? '';
    assert.ok(!ignoreNote.includes('git rm'), `the .gitignore note still holds git rm:\n${ignoreNote}`);
    const rmNote = notes.filter((line) => line.includes('`git rm --cached .claude/zyggy.lock`'));
    assert.equal(rmNote.length, 1, notes.join('\n'));
    assert.ok(!rmNote[0].startsWith('- When `.gitignore`'), rmNote[0]);
    assert.match(rmNote[0], /`git ls-files \.claude\/zyggy\.lock`/, 'the note says how to see that the file is tracked');
  });
});

// PortLessons slice 8 (AC-38, AC-39): the reference run's port, its Start that waits for an ended IIS Express, and a Stop
// that ends whatever process now holds a recorded pid.
describe('PortLessons slice 8: the reference run\'s port, an ended start and a Stop that checks the process (AC-38, AC-39)', () => {
  let dir;
  before(() => {
    const kit = kitCopy();
    dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet');
    assert.equal(run.status, 0, run.output);
  });
  after(cleanup);
  const PORT_RANGE = [/below 49152/, /excluded port range/, /`netsh interface ipv4 show excludedportrange protocol=tcp`/];
  const ENDED = [/(fails|stops waiting) as soon as (the|its) (child|IIS Express)[^.]*(ends|exits|has ended)/, /log written fresh (per|for each) start/, /0x80070020/];
  const NAME_FIRST = /checks? the process's name[^.]*before it ends it/;

  test('PortLessons AC-38: the installed guideline and run-reference § 4 pick the original\'s port below the dynamic range and check the excluded ranges, end Start as soon as IIS Express ends, and check the name before Stop ends a pid', () => {
    mustSay(sectionOf(read(dir, DOTNET_RULE_TARGET), '## What the original needs to run'), [...PORT_RANGE, ...ENDED, NAME_FIRST], 'the guideline\'s reference run');
    mustSay(sectionOf(read(dir, '.claude/skills/run-reference/SKILL.md'), '## 4. '), [...PORT_RANGE, ...ENDED, NAME_FIRST], 'run-reference § 4');
    mustSay(read(dir, '.claude/templates/porting-dotnet/port-run.mjs.txt'), [NAME_FIRST, /below 49152/], 'the run script template');
  });

  test('PortLessons AC-40: the guideline\'s testing section shows the mutation check with both in-process test projects and says a repeated flag keeps every project', () => {
    mustSay(sectionOf(read(dir, DOTNET_RULE_TARGET), '## The testing rules'), [/`--test-project src\/Test\/Unit\/[^`]+\.csproj src\/Test\/Integration\/[^`]+\.csproj --test-filter "FullyQualifiedName!~Parity"`/, /repeated flag keeps every project/], 'the guideline\'s testing section');
  });

  test('PortLessons AC-42: the 3.20.1 upgrade note names, per harness file, the text of the corrected template to look for', () => {
    const entry = textOf('CHANGELOG.md').split(/^## /m).find((part) => part.startsWith('3.20.1 '));
    const note = entry.split(/### Upgrade notes/)[1].split(/\r?\n/).find((line) => line.startsWith('- With the `porting-dotnet` pack: a port whose P-000 is done')) ?? '';
    for (const marker of ['`already answers`', '`response.status < 500`', '`ended before it answered`', '`TimeSpan.FromMinutes(15)`', '`Kill(entireProcessTree: true)`', '`AggregateException`', '`ArgumentList`', '`ToHaveTextAsync`', '`-v q --nologo`']) {
      assert.ok(note.includes(marker), `the 3.20.1 note does not name ${marker}`);
    }
    const templates = ['port-run.mjs.txt', 'ParityFixture.cs.txt', 'FirstParityTests.cs.txt', 'verify-reference.json'].map((name) => read(dir, `.claude/templates/porting-dotnet/${name}`)).join('\n');
    for (const marker of ['already answers', 'response.status < 500', 'ended before it answered', 'TimeSpan.FromMinutes(15)', 'Kill(entireProcessTree: true)', 'AggregateException', 'ArgumentList', 'ToHaveTextAsync', '-v q --nologo']) {
      assert.ok(templates.includes(marker), `no harness template holds ${marker}`);
    }
  });

  test('PortLessons AC-39 (outer test): the port\'s run script stops no process whose pid it recorded when that pid now belongs to another program or to none, and removes the pid file', () => {
    const run = tempDir('port-run');
    mkdirSync(join(run, '_tools'), { recursive: true });
    writeFileSync(join(run, '_tools/port.mjs'), read(dir, '.claude/templates/porting-dotnet/port-run.mjs.txt'));
    mkdirSync(join(run, 'artifacts/port-run'), { recursive: true });
    const other = spawn(process.execPath, ['-e', 'setTimeout(() => {}, 60_000)'], { stdio: 'ignore', windowsHide: true });
    try {
      writeFileSync(join(run, 'artifacts/port-run/api.pid'), String(other.pid));
      writeFileSync(join(run, 'artifacts/port-run/client.pid'), '999999');
      const stop = spawnSync(process.execPath, ['_tools/port.mjs', 'stop'], { cwd: run, encoding: 'utf8' });
      assert.equal(stop.status, 0, `${stop.stdout}${stop.stderr}`);
      assert.doesNotThrow(() => process.kill(other.pid, 0), 'stop ended a process that is not the one start began');
      assert.match(stop.stdout, new RegExp(`^port: pid ${other.pid} is node, not the api start began; left running, its pid file removed$`, 'm'), stop.stdout);
      assert.match(stop.stdout, /^port: client had ended \(pid 999999\); its pid file removed$/m, stop.stdout);
      assert.ok(!existsSync(join(run, 'artifacts/port-run/api.pid')) && !existsSync(join(run, 'artifacts/port-run/client.pid')), 'a pid file stayed');
    } finally {
      other.kill();
    }
  });

  // Kit 3.25.2 (BR-39 amended): Stop ends a recorded pid only when its process is dotnet AND its command line names the
  // project start ran; when the process list cannot be read, it says so and leaves the pid file. A copy of node named
  // dotnet stands in for the process start began: its name is dotnet, its command line what the test gives it.
  const API = 'src/Fake.Api/Fake.Api.csproj';
  let dotnet;
  const runScript = () => {
    const run = tempDir('port-run');
    mkdirSync(join(run, '_tools'), { recursive: true });
    const script = read(dir, '.claude/templates/porting-dotnet/port-run.mjs.txt').replaceAll('<Api.Project>', API).replaceAll('<Client.Project>', 'src/Fake.Client/Fake.Client.csproj');
    writeFileSync(join(run, '_tools/port.mjs'), script);
    mkdirSync(join(run, 'artifacts/port-run'), { recursive: true });
    return run;
  };
  const plant = (...args) => {
    if (!dotnet) {
      dotnet = join(tempDir('dotnet'), WINDOWS ? 'dotnet.exe' : 'dotnet');
      copyFileSync(process.execPath, dotnet);
    }
    return spawn(dotnet, ['-e', 'setTimeout(() => {}, 60_000)', ...(args.length ? ['--', ...args] : [])], { stdio: 'ignore', windowsHide: true, detached: !WINDOWS });
  };
  const gone = (child) => (child.exitCode !== null || child.signalCode !== null ? Promise.resolve() : once(child, 'exit'));
  const stopIn = (run, env = process.env) => spawnSync(process.execPath, ['_tools/port.mjs', 'stop'], { cwd: run, encoding: 'utf8', env });

  test('PortLessons AC-39 (3.25.2): a dotnet process whose command line does not name the project start ran is left running, its pid file removed', async () => {
    const run = runScript();
    const other = plant();
    try {
      writeFileSync(join(run, 'artifacts/port-run/api.pid'), String(other.pid));
      const stop = stopIn(run);
      assert.equal(stop.status, 0, `${stop.stdout}${stop.stderr}`);
      assert.doesNotThrow(() => process.kill(other.pid, 0), 'stop ended a dotnet process that is not the one start began');
      assert.match(stop.stdout, new RegExp(`^port: pid ${other.pid} is dotnet, but its command line does not name ${API.replaceAll('.', '\\.')}, not the api start began; left running, its pid file removed$`, 'm'), stop.stdout);
      assert.ok(!existsSync(join(run, 'artifacts/port-run/api.pid')), 'the pid file stayed');
    } finally {
      other.kill();
      await gone(other);
    }
  });

  test('PortLessons AC-39 (3.25.2): a dotnet process whose command line names the project start ran is ended, its pid file removed', async () => {
    const run = runScript();
    const own = plant('run', '--project', API, '--no-build', '--launch-profile', 'https');
    try {
      writeFileSync(join(run, 'artifacts/port-run/api.pid'), String(own.pid));
      const stop = stopIn(run);
      assert.equal(stop.status, 0, `${stop.stdout}${stop.stderr}`);
      assert.match(stop.stdout, /^port: api stopped$/m, stop.stdout);
      await Promise.race([gone(own), new Promise((_, reject) => setTimeout(() => reject(new Error(`stop did not end pid ${own.pid}:\n${stop.stdout}`)), 10_000))]);
      assert.ok(!existsSync(join(run, 'artifacts/port-run/api.pid')), 'the pid file stayed');
    } finally {
      own.kill();
      await gone(own);
    }
  });

  test('PortLessons AC-39 (3.25.2): when the process list cannot be read, stop says it could not check the process, never that it had ended, leaves the pid file and exits 1', async () => {
    const run = runScript();
    const own = plant('run', '--project', API);
    try {
      writeFileSync(join(run, 'artifacts/port-run/api.pid'), String(own.pid));
      const env = { ...process.env };
      for (const key of Object.keys(env)) if (key.toLowerCase() === 'path') env[key] = '';
      const stop = stopIn(run, env);
      assert.equal(stop.status, 1, `${stop.stdout}${stop.stderr}`);
      assert.match(stop.stdout, new RegExp(`^port: could not check the process of pid ${own.pid} \\([^)]*\\); the api pid file left: end it by hand if it is the api start began$`, 'm'), stop.stdout);
      assert.doesNotMatch(stop.stdout, /had ended/, stop.stdout);
      assert.ok(existsSync(join(run, 'artifacts/port-run/api.pid')), 'the pid file was removed');
      assert.doesNotThrow(() => process.kill(own.pid, 0), 'stop ended a process it could not check');
    } finally {
      own.kill();
      await gone(own);
    }
  });

  test('PortLessons AC-38 (3.25.2): the run script, the guideline and run-reference § 4 end a recorded pid only when its name and its command line match, and leave the pid file when the process cannot be checked', () => {
    const BOTH = /ends a recorded pid only when its process is [^.]* and its command line names the (run copy|project start ran)/;
    const UNCHECKED = /cannot (check|read) the process[^.]*(says so|it says)[^.]*leaves the pid file/;
    mustSay(read(dir, '.claude/templates/porting-dotnet/port-run.mjs.txt'), [BOTH, UNCHECKED], 'the run script template');
    mustSay(sectionOf(read(dir, DOTNET_RULE_TARGET), '## What the original needs to run'), [BOTH, UNCHECKED], 'the guideline\'s reference run');
    mustSay(sectionOf(read(dir, '.claude/skills/run-reference/SKILL.md'), '## 4. '), [BOTH, UNCHECKED], 'run-reference § 4');
  });
});

// PortLessons slice 8 (AC-37): a parity test that had no run on the port before its code (the port's addresses held, the
// build output shared) has a recorded form naming its in-process twin and the twin's failure.
const TWIN = 'not seen red: `Menu_CurrentPage_IsActive`, `Menu_ClosesOnOutsideClick` had no run on the port before its code; its in-process twin `LayoutViewModelTests.A_menu_entry_is_active` failed with System.NotImplementedException: The method or operation is not implemented.';
describe('PortLessons slice 8: the Seen red form of a parity test that had no run on the port before its code (AC-37)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const listDev2 = (t) => t.replace(/## Deviations(\r?\n)\r?\nnone/, '## Deviations$1$1DEV-2');

  for (const [what, value] of [
    ['alone', TWIN],
    ['after a failure\'s message', `Ticket_StoredAndRead_KeepsTitleAndState: expected state Open, got null; ${TWIN}`],
    ['after a message and the deviation form', `Home_Shows_Welcome: element(s) not found; ${NOT_SEEN_RED}; ${TWIN}`],
    ['with several twins', TWIN.replace('its in-process twin `LayoutViewModelTests.A_menu_entry_is_active`', 'their in-process twins `LayoutViewModelTests.A`, `TicketDeskLayoutTests.B`')],
  ]) {
    test(`PortLessons AC-37 (outer test): a ported note whose Seen red line holds the twin form ${what} is green`, () => {
      const { dir } = portTarget(kit);
      edit(dir, NOTE, then(listDev2, proofLine('Seen red on the port', value)));
      const run = portRun(dir, 'check');
      assert.equal(run.status, 0, `${value}\n${run.output}`);
    });
  }

  for (const [what, value] of [
    ['the twin form without the twin', 'not seen red: `Menu_CurrentPage_IsActive` had no run on the port before its code'],
    ['the twin form without the twin\'s failure', TWIN.replace(/failed with .*$/, 'failed with ')],
    ['the twin form whose failure is a claim of none', TWIN.replace(/failed with .*$/, 'failed with nothing, it was never red')],
    ['the twin form without its tests', TWIN.replace('`Menu_CurrentPage_IsActive`, `Menu_ClosesOnOutsideClick` ', '')],
    ['the twin form before the deviation form', `${TWIN}; ${NOT_SEEN_RED}`],
  ]) {
    test(`PortLessons AC-37: a ported note whose Seen red line is ${what} is red`, () => {
      const { dir } = portTarget(kit);
      edit(dir, NOTE, then(listDev2, proofLine('Seen red on the port', value)));
      assertRed(dir, NOTE, /state ported without the Proof line Seen red on the port/);
    });
  }

  // Kit 3.28.0 (PortLessons BR-48): the twin form stands only in the rule, as an older note's form; port-item and the
  // note template no longer offer it (AC-53, AC-57).
  test('PortLessons AC-37: the porting rule states the twin form, for a note without a Tests section', () => {
    const { dir } = portTarget(kit);
    const form = /not seen red: `<test>` had no run on the port before its code; its in-process twin `<test>` failed with <message>/;
    mustSay(read(dir, RULE), [form, /without a Tests section[^.]*older forms/], 'the porting rule');
  });
});

// PortLessons slice 9 (AC-43 to AC-46), the porting rule's BR-30: the port uses the latest stable version of the
// runtime, the framework and every library. Unit: the porting-dotnet version check's parsing, on the JSON `dotnet list
// package --format json` writes. Integration: the installed `scripts/port.mjs check` in a port with porting-dotnet, whose
// `scripts/port-versions.mjs` starts a fake dotnet (PORT_DOTNET) that answers from files beside it and logs its calls.
// Kit 3.27.1 (the owner, 2026-12-10, "Target is .NET 10, so the goal is to get the latest libraries inside the target"):
// the target framework is never judged, and a package's latest stable version is the highest one that supports its
// project's target framework, read from the nuspecs of a fake flat container (PORT_NUGET, a folder).
const VERSIONS_SCRIPT = 'packs/porting-dotnet/scripts/port-versions.mjs';
const SLN = 'Deskizr.slnx';
const API = 'src/Api/Deskizr.Api.csproj';
const MIGRATIONS = 'src/Migrations/Deskizr.Migrations.csproj';
const pkg = (id, resolved, latest) => ({ id, requestedVersion: resolved, resolvedVersion: resolved, ...(latest ? { latestVersion: latest } : {}) });
/** The JSON `dotnet list package --format json` writes, for the given [path, framework, packages] of each project. */
const packageList = (root, projects, parameters = '') => JSON.stringify({
  version: 1, parameters, sources: ['https://api.nuget.org/v3/index.json'],
  projects: projects.map(([path, framework, packages]) => ({ path: join(root, path), frameworks: [{ framework, topLevelPackages: packages }] })),
}, null, 2);
const OFFLINE = JSON.stringify({ version: 1, parameters: '--outdated', problems: [{ level: 'error', text: 'Unable to load the service index for source https://api.nuget.org/v3/index.json.' }], projects: [] });
const SDKS = '9.0.300 [C:\\Program Files\\dotnet\\sdk]\n10.0.100 [C:\\Program Files\\dotnet\\sdk]\n11.0.100-preview.1.26101.1 [C:\\Program Files\\dotnet\\sdk]\n';
const FAKE_DOTNET = `import { appendFileSync, existsSync, readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
const here = dirname(fileURLToPath(import.meta.url));
const args = process.argv.slice(2);
appendFileSync(join(here, 'calls.log'), args.join(' ') + '\\n');
if (args[0] === '--list-sdks') { process.stdout.write(readFileSync(join(here, 'sdks.txt'), 'utf8')); process.exit(0); }
if (args[0] === 'list') {
  const name = args.includes('--outdated') ? 'outdated.json' : 'list.json';
  process.stdout.write(readFileSync(join(here, name), 'utf8'));
  process.exit(existsSync(join(here, 'fail-' + name)) ? 1 : 0);
}
process.exit(1);
`;
/** A nuspec whose dependency groups name the given target frameworks (null: a group without one; none: no group at all). */
const nuspec = (id, version, frameworks) => `<?xml version="1.0" encoding="utf-8"?>
<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">
  <metadata>
    <id>${id}</id>
    <version>${version}</version>
${frameworks.length ? `    <dependencies>\n${frameworks.map((f) => (f === null ? '      <group>\n        <dependency id="Other" version="1.0.0" />\n      </group>' : `      <group targetFramework="${f}" />`)).join('\n')}\n    </dependencies>` : '    <dependencies>\n      <dependency id="Other" version="1.0.0" />\n    </dependencies>'}
  </metadata>
</package>
`;
/** Writes a package into a folder laid out as a flat container: { version: [frameworks] }. */
function feedPackage(feed, id, versionsAndFrameworks) {
  const lower = id.toLowerCase();
  mkdirSync(join(feed, lower), { recursive: true });
  writeFileSync(join(feed, lower, 'index.json'), JSON.stringify({ versions: Object.keys(versionsAndFrameworks) }));
  for (const [version, frameworks] of Object.entries(versionsAndFrameworks)) {
    mkdirSync(join(feed, lower, version.toLowerCase()), { recursive: true });
    writeFileSync(join(feed, lower, version.toLowerCase(), `${lower}.nuspec`), nuspec(id, version, frameworks));
  }
}
/** EF Core as the feed has it: 10.0.x for net10.0, 11.0.0 only for net11.0, an 11 preview. */
const EF_ON_FEED = { '9.0.11': ['net8.0'], '10.0.0': ['net10.0'], '10.0.1': ['net10.0'], '11.0.0-preview.1': ['net11.0'], '11.0.0': ['net11.0'] };

describe('PortLessons slice 9: the version check reads what dotnet list package writes (AC-44)', () => {
  let versions;
  before(async () => { versions = await import(pathToFileURL(join(KIT, VERSIONS_SCRIPT)).href); });
  const root = join(KIT, 'tmp-root');

  test('PortLessons AC-44: a candidate is a package with any newer stable version, under its project\'s framework; an auto-referenced one, one not found on the feed and a prerelease in use are none', () => {
    const json = JSON.parse(packageList(root, [
      [API, 'net10.0', [pkg('Microsoft.EntityFrameworkCore', '9.0.11', '11.0.0'), pkg('Serilog', '4.3.0', '4.3.0'), { ...pkg('Microsoft.NET.ILLink.Tasks', '9.0.0', '10.0.0'), autoReferenced: true }, pkg('Refit', '9.0.0-beta.3', '9.0.0')]],
      [MIGRATIONS, 'net9.0', [pkg('Microsoft.EntityFrameworkCore', '9.0.11', '11.0.0'), pkg('Company.Private', '1.0.0', 'Not found at the sources')]],
    ], '--outdated'));
    assert.deepEqual(versions.outdatedCandidates(json, root), [
      { where: API, name: 'Microsoft.EntityFrameworkCore', current: '9.0.11', latest: '11.0.0', framework: 'net10.0' },
      { where: MIGRATIONS, name: 'Microsoft.EntityFrameworkCore', current: '9.0.11', latest: '11.0.0', framework: 'net9.0' },
    ]);
  });

  test('PortLessons AC-44: a dependency group serves a target of the same or a newer framework, never an older one nor another platform; netstandard and a group without a framework serve all', () => {
    for (const [group, target, expected] of [
      ['net10.0', 'net10.0', true], ['net8.0', 'net10.0', true], ['net11.0', 'net10.0', false], ['.NETCoreApp3.1', 'net10.0', true],
      ['.NETStandard2.0', 'net10.0', true], ['netstandard2.1', 'net10.0', true], [null, 'net10.0', true],
      ['net10.0-windows7.0', 'net10.0', false], ['net10.0', 'net10.0-windows', true], ['net9.0-windows', 'net10.0-windows', true],
      ['.NETFramework4.6.2', 'net10.0', false], ['net48', 'net10.0', false], ['net10.0', 'net9.0', false],
      ['.NETStandard2.0', 'netstandard2.0', true], ['netstandard2.1', 'netstandard2.0', false],
    ]) assert.equal(versions.frameworkSupports(group, target), expected, `${group} for ${target}`);
    assert.equal(versions.frameworkSupports('net10.0', 'uap10.0'), null);
    assert.deepEqual(versions.nuspecFrameworks(nuspec('X', '1.0.0', ['net10.0', '.NETStandard2.0', null])), ['net10.0', '.NETStandard2.0', null]);
    assert.equal(versions.nuspecFrameworks(nuspec('X', '1.0.0', [])), null);
    assert.equal(versions.nuspecFrameworks('<package><metadata /></package>'), null);
  });

  test('PortLessons AC-44: the latest compatible version is the highest stable one whose nuspec serves the target; a newer one for a newer framework is not it', async () => {
    const feed = (packages) => ({
      versions: async (id) => (packages[id] ? Object.keys(packages[id]) : null),
      nuspec: async (id, version) => nuspec(id, version, packages[id][version]),
    });
    const ef = feed({ EF: EF_ON_FEED });
    assert.deepEqual(await versions.latestCompatible(ef, 'EF', '9.0.11', 'net10.0'), { version: '10.0.1' });
    assert.deepEqual(await versions.latestCompatible(ef, 'EF', '10.0.1', 'net10.0'), { version: '10.0.1' });
    assert.deepEqual(await versions.latestCompatible(ef, 'EF', '9.0.11', 'net11.0'), { version: '11.0.0' });
    assert.deepEqual(await versions.latestCompatible(ef, 'EF', '9.0.11', 'net9.0'), { version: '9.0.11' });
    assert.deepEqual(await versions.latestCompatible(feed({ Old: { '1.0.0': ['net10.0'], '2.0.0': [] } }), 'Old', '1.0.0', 'net10.0'), { unknown: 'the nuspec of 2.0.0 names no target framework' });
    assert.deepEqual(await versions.latestCompatible(feed({}), 'Gone', '1.0.0', 'net10.0'), { unknown: 'no package source lists it' });
    assert.deepEqual(await versions.latestCompatible({ versions: async () => { throw new Error('getaddrinfo ENOTFOUND api.nuget.org'); } }, 'EF', '9.0.11', 'net10.0'), { unknown: 'the feed did not answer: getaddrinfo ENOTFOUND api.nuget.org' });
    assert.deepEqual(await versions.latestCompatible(ef, 'EF', '9.0.11', 'uap10.0'), { unknown: 'the target framework uap10.0 is not one the check knows' });
    assert.ok(versions.compareVersions('10.0.10', '10.0.9') > 0 && versions.compareVersions('10.0.1', '10.0.1.0') === 0);
  });

  test('PortLessons AC-44: the check no longer judges the target framework', () => {
    assert.equal(versions.frameworkFaults, undefined);
    assert.equal(versions.latestStableSdk, undefined);
    assert.doesNotMatch(textOf(VERSIONS_SCRIPT), /--list-sdks/);
  });

  test('PortLessons AC-44: a prerelease in use is a fault; a stable version is none', () => {
    const json = JSON.parse(packageList(root, [[API, 'net10.0', [pkg('Refit', '9.0.0-beta.3'), pkg('Serilog', '4.3.0')]]]));
    assert.deepEqual(versions.prereleasePackages(json, root).map((f) => [f.kind, f.name, f.current]), [['prerelease', 'Refit', '9.0.0-beta.3']]);
    assert.equal(versions.isPrerelease('10.0.0-rc.2.25502.107'), true);
    assert.equal(versions.isPrerelease('10.0.1'), false);
  });

  test('PortLessons AC-44: a list whose output is no JSON or whose problems hold an error cannot be read', () => {
    assert.equal(versions.listJson('error: the project is not restored'), null);
    assert.equal(versions.listProblem(JSON.parse(OFFLINE)), 'Unable to load the service index for source https://api.nuget.org/v3/index.json.');
    assert.equal(versions.listProblem({ problems: [{ level: 'warning', text: 'a warning' }] }), null);
  });
});

describe('PortLessons slice 9: port.mjs check reports every package below its latest stable version for its target, and every prerelease, unless an approved deviation holds it back; the target framework is never judged (AC-43, AC-45)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  /** A port with porting-dotnet and a solution, a fake dotnet answering list and outdated as given, and a fake feed with EF Core. */
  function versionPort({ list, outdated, solution = true } = {}) {
    const target = portTarget(kit, { packs: 'porting,dotnet-shared,porting-dotnet' });
    if (solution) writeFileSync(join(target.dir, SLN), '<Solution />\n');
    const fake = tempDir('dotnet');
    writeFileSync(join(fake, 'dotnet.mjs'), FAKE_DOTNET);
    writeFileSync(join(fake, 'sdks.txt'), SDKS);
    writeFileSync(join(fake, 'list.json'), list ?? packageList(target.dir, [[API, 'net10.0', [pkg('Serilog', '4.3.0')]]]));
    writeFileSync(join(fake, 'outdated.json'), outdated ?? packageList(target.dir, [], '--outdated'));
    feedPackage(join(fake, 'feed'), 'Microsoft.EntityFrameworkCore', EF_ON_FEED);
    return { ...target, fake };
  }
  const checkRun = (dir, fake, env = { PORT_NUGET: join(fake, 'feed') }) => {
    const run = spawnSync(process.execPath, [join(dir, PORT), 'check'], { cwd: dir, encoding: 'utf8', env: { ...process.env, PORT_DOTNET: join(fake, 'dotnet.mjs'), ...env } });
    return { status: run.status, output: `${run.stdout ?? ''}${run.stderr ?? ''}` };
  };
  const efOutdated = (dir, current = '9.0.11', framework = 'net10.0') => packageList(dir, [[API, framework, [pkg('Microsoft.EntityFrameworkCore', current, '11.0.0')]], [MIGRATIONS, framework, [pkg('Microsoft.EntityFrameworkCore', current, '11.0.0')]]], '--outdated');
  const EF_FAULT = `port check: ${SLN}: ${API}, ${MIGRATIONS}: Microsoft.EntityFrameworkCore 9.0.11 is not the latest stable version that supports net10.0, 10.0.1 (BR-30): upgrade it, or hold it back with an approved deviation on its line in the roadmap or the Pack values: \`Microsoft.EntityFrameworkCore 9.0.11 held back by DEV-<n>\``;
  const statusLine = (line) => (t) => t.replace(/(## Status\r?\n)/, `$1\n${line}\n`);

  test('PortLessons AC-45: porting-dotnet installs the version check as scripts/port-versions.mjs', () => {
    assert.deepEqual(readPack(KIT, 'porting-dotnet').scripts, ['port-versions.mjs']);
    const { dir } = versionPort();
    assert.ok(existsSync(join(dir, 'scripts/port-versions.mjs')), 'the version check is not installed');
  });

  test('PortLessons AC-43 (outer test): with every package at the latest stable version check is green, and the outdated list is asked without prereleases', () => {
    const { dir, fake } = versionPort();
    const run = checkRun(dir, fake);
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
    assert.doesNotMatch(run.output, /versions not checked/);
    const calls = read(fake, 'calls.log').split(/\r?\n/);
    assert.ok(calls.includes(`list ${SLN} package --outdated --format json`), calls.join('\n'));
    assert.ok(calls.includes(`list ${SLN} package --format json`), calls.join('\n'));
    assert.ok(!calls.includes('--list-sdks'), 'the SDKs are asked: the target framework is not the check\'s to judge');
    assert.ok(!calls.some((call) => call.includes('--include-prerelease')), 'the outdated list includes prereleases');
  });

  test('PortLessons AC-43 (outer test): a package whose newest version needs a newer framework is green at its newest compatible version, and one line names it', () => {
    const { dir, fake } = versionPort();
    writeFileSync(join(fake, 'list.json'), packageList(dir, [[API, 'net10.0', [pkg('Microsoft.EntityFrameworkCore', '10.0.1')]], [MIGRATIONS, 'net10.0', [pkg('Microsoft.EntityFrameworkCore', '10.0.1')]]]));
    writeFileSync(join(fake, 'outdated.json'), efOutdated(dir, '10.0.1'));
    const run = checkRun(dir, fake);
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
    assert.ok(run.output.split(/\r?\n/).includes(`port check: ${SLN}: ${API}, ${MIGRATIONS}: Microsoft.EntityFrameworkCore 10.0.1 is the latest stable version that supports net10.0; 11.0.0 needs a newer target (BR-30, no fault)`), run.output);
    assert.doesNotMatch(run.output, /not the latest stable version/);
  });

  test('PortLessons AC-43 (outer test): an outdated package in two projects is one fault line naming both, the newest version that supports their target (not the absolute newest) and the repair', () => {
    const { dir, fake } = versionPort();
    writeFileSync(join(fake, 'outdated.json'), efOutdated(dir));
    const run = checkRun(dir, fake);
    assert.equal(run.status, 1, run.output);
    assert.ok(run.output.split(/\r?\n/).includes(EF_FAULT), run.output);
    assert.doesNotMatch(run.output, /11\.0\.0 \(BR-30\)/);
  });

  test('PortLessons AC-43: a project on another framework gets the newest version for its own target; a project older than the newest framework is no fault', () => {
    const { dir, fake } = versionPort();
    writeFileSync(join(fake, 'list.json'), packageList(dir, [[API, 'net9.0', [pkg('Microsoft.EntityFrameworkCore', '9.0.11')]]]));
    writeFileSync(join(fake, 'outdated.json'), packageList(dir, [[API, 'net9.0', [pkg('Microsoft.EntityFrameworkCore', '9.0.11', '11.0.0')]]], '--outdated'));
    let run = checkRun(dir, fake);
    assert.equal(run.status, 0, run.output);
    assert.doesNotMatch(run.output, /target framework|older than/);
    assert.match(run.output, /Microsoft\.EntityFrameworkCore 9\.0\.11 is the latest stable version that supports net9\.0; 11\.0\.0 needs a newer target \(BR-30, no fault\)$/m);
    writeFileSync(join(fake, 'outdated.json'), packageList(dir, [[API, 'net11.0', [pkg('Microsoft.EntityFrameworkCore', '9.0.11', '11.0.0')]]], '--outdated'));
    run = checkRun(dir, fake);
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /Microsoft\.EntityFrameworkCore 9\.0\.11 is not the latest stable version that supports net11\.0, 11\.0\.0 \(BR-30\)/);
  });

  test('PortLessons AC-43: a prerelease in use is a fault', () => {
    const { dir, fake } = versionPort();
    writeFileSync(join(fake, 'list.json'), packageList(dir, [[API, 'net10.0', [pkg('Refit', '9.0.0-beta.3')]]]));
    const run = checkRun(dir, fake);
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /^port check: Deskizr\.slnx: src\/Api\/Deskizr\.Api\.csproj: Refit 9\.0\.0-beta\.3 is a prerelease, not a stable version \(BR-30\): upgrade it/m);
  });

  test('PortLessons AC-43: a package whose versions the feed cannot place on a framework, or that no source lists, is one "versions not checked" line for that package, never a fault', () => {
    const { dir, fake } = versionPort();
    feedPackage(join(fake, 'feed'), 'Legacy.Lib', { '1.0.0': ['net10.0'], '2.0.0': [] });
    writeFileSync(join(fake, 'outdated.json'), packageList(dir, [[API, 'net10.0', [pkg('Legacy.Lib', '1.0.0', '2.0.0'), pkg('Company.Gone', '1.0.0', '1.1.0')]]], '--outdated'));
    const run = checkRun(dir, fake);
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
    const lines = run.output.split(/\r?\n/);
    assert.ok(lines.includes(`port check: versions not checked: ${API}: Legacy.Lib 1.0.0: the nuspec of 2.0.0 names no target framework`), run.output);
    assert.ok(lines.includes(`port check: versions not checked: ${API}: Company.Gone 1.0.0: no package source lists it`), run.output);
  });

  test('PortLessons AC-43: when no package source answers, check says so in one line and does not fail on that alone', () => {
    const { dir, fake } = versionPort();
    const outdated = JSON.parse(efOutdated(dir));
    outdated.sources = ['http://127.0.0.1:9/v3/index.json'];
    writeFileSync(join(fake, 'outdated.json'), JSON.stringify(outdated));
    const run = checkRun(dir, fake, { PORT_NUGET: '' });
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: green$/m);
    assert.match(run.output, /^port check: versions not checked: no package source answered with a flat container: http:\/\/127\.0\.0\.1:9\/v3\/index\.json: /m);
  });

  for (const [where, hold] of [
    ['the roadmap\'s Status', (dir) => edit(dir, ROADMAP, statusLine('- `Microsoft.EntityFrameworkCore` 9.0.11 held back by DEV-2: the port cannot absorb its breaking change yet'))],
    ['the Pack values', (dir) => edit(dir, 'CLAUDE.md', (t) => t.replace(/(- \*\*Reference run folder\*\*:.*\r?\n)/, '$1- **Held back**: `Microsoft.EntityFrameworkCore 9.0.11 held back by DEV-2`\n'))],
  ]) {
    test(`PortLessons AC-45: a package held back on its line in ${where} by an approved deviation, at the version it has, is no fault`, () => {
      const { dir, fake } = versionPort();
      writeFileSync(join(fake, 'outdated.json'), efOutdated(dir));
      hold(dir);
      const run = checkRun(dir, fake);
      assert.equal(run.status, 0, run.output);
      assert.match(run.output, /^port check: green$/m);
    });
  }

  test('PortLessons AC-45: a hold by a deviation that is not approved, or at another version, holds nothing back', () => {
    const { dir, fake } = versionPort();
    writeFileSync(join(fake, 'outdated.json'), efOutdated(dir));
    edit(dir, ROADMAP, statusLine('- Microsoft.EntityFrameworkCore 9.0.11 held back by DEV-1'));
    let run = checkRun(dir, fake);
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /^port check: Deskizr\.slnx: .*Microsoft\.EntityFrameworkCore 9\.0\.11 is not the latest stable version that supports net10\.0, 10\.0\.1 \(BR-30\): held back by DEV-1, which is not approved: the hold needs an approved deviation$/m);
    edit(dir, ROADMAP, (t) => t.replace('Microsoft.EntityFrameworkCore 9.0.11 held back by DEV-1', 'Microsoft.EntityFrameworkCore 9.0.10 held back by DEV-2'));
    run = checkRun(dir, fake);
    assert.equal(run.status, 1, run.output);
    assert.ok(run.output.split(/\r?\n/).includes(EF_FAULT), run.output);
  });

  for (const [what, setUp, reason] of [
    ['the feed does not answer', (fake) => { writeFileSync(join(fake, 'outdated.json'), OFFLINE); writeFileSync(join(fake, 'fail-outdated.json'), ''); },
      'dotnet list package --outdated: Unable to load the service index for source https://api.nuget.org/v3/index.json.'],
    ['the list answers no JSON', (fake) => writeFileSync(join(fake, 'list.json'), 'error: No assets file was found. Run a NuGet package restore.\n'),
      'dotnet list package answered no JSON: error: No assets file was found. Run a NuGet package restore.'],
  ]) {
    test(`PortLessons AC-43: when ${what}, check says so in one line and does not fail on that alone`, () => {
      const { dir, fake } = versionPort();
      setUp(fake);
      const run = checkRun(dir, fake);
      assert.equal(run.status, 0, run.output);
      assert.match(run.output, /^port check: green$/m);
      assert.ok(run.output.split(/\r?\n/).includes(`port check: versions not checked: ${reason}`), run.output);
    });
  }

  test('PortLessons AC-43: without dotnet the check says so in one line; without a solution nothing is asked', () => {
    const { dir, fake } = versionPort();
    const missing = spawnSync(process.execPath, [join(dir, PORT), 'check'], { cwd: dir, encoding: 'utf8', env: { ...process.env, PORT_DOTNET: join(fake, 'no-such-dotnet') } });
    assert.equal(missing.status, 0, missing.stdout);
    assert.match(missing.stdout, /^port check: versions not checked: dotnet was not found \(PORT_DOTNET names another dotnet\)$/m);
    const bare = versionPort({ solution: false });
    const run = checkRun(bare.dir, bare.fake);
    assert.equal(run.status, 0, run.output);
    assert.doesNotMatch(run.output, /versions/);
    assert.ok(!existsSync(join(bare.fake, 'calls.log')), 'dotnet was asked without a solution');
  });

  test('PortLessons AC-43: a red check for another fault still names the versions it could not check', () => {
    const { dir, fake } = versionPort();
    writeFileSync(join(fake, 'outdated.json'), OFFLINE);
    edit(dir, ROADMAP, item('P-000', 'Class', 'Rewrite'));
    const run = checkRun(dir, fake);
    assert.equal(run.status, 1, run.output);
    assert.match(run.output, /^port check: versions not checked: /m);
  });
});

describe('PortLessons slice 9: the rule, the guideline and the skills state BR-30 (AC-46)', () => {
  test('PortLessons AC-46: the porting rule states BR-30 without naming a stack', () => {
    const row = ruleRow('BR-30');
    mustSay(row, [/Modernizing is part of the port/, /runtime and framework are fixed by the port's target, as the Project settings name it/,
      /never moves to a newer framework on its own/, /a newer framework than the target's is not a fault/,
      /every library is at its latest stable version for that target/i, /the highest version[^.]*never a prerelease[^.]*supports the target's framework/,
      /a newer version that needs a newer framework is not outdated and not a fault/,
      /Parity is in behaviour, never in library versions/, /never kept at the original's version, or at an old major, for parity's sake/,
      /no maintained version on the target is replaced by its maintained successor, as a Replace deviation recommended Approve/,
      /older version of a maintained library is simply upgraded, with no deviation/, /comes only from an upgrade and that a user can see is a deviation like any other/,
      /carries the id of an approved deviation, named next to the package's version/, /`<package> <version> held back by DEV-<n>`/,
      /`port check: versions not checked: <why>`/, /`port check: versions not checked: <where>: <package> <version>: <why>`/, /does not fail on that alone/], 'BR-30');
    assert.doesNotMatch(row, /<framework> held back by DEV-<n>|the installed tool chain offers/);
    assert.deepEqual(stackHits(row), []);
  });

  test('PortLessons AC-46: the .NET guideline states BR-30 for .NET: the target framework fixed, the successors, central package versions and how the check tells the versions that support the target', () => {
    const section = sectionOf(DOTNET_GUIDELINE(), '## Up-to-date versions');
    mustSay(section, [/BR-30/, /target framework is the one the Project settings name/, /never moved to a newer \.NET on its own/, /Entity Framework 6 by EF Core/, /ASP\.NET Identity 2 by ASP\.NET Core Identity/,
      /Replace deviation recommended Approve/, /upgraded to the latest stable version that supports the target framework, with no deviation/, /`global\.json` with `rollForward` `latestFeature`/,
      /`Directory\.Packages\.props`/, /never a prerelease/, /EF Core 11 and ASP\.NET Core Identity 11, which need \.NET 11, are not outdated/, /`dotnet list <solution> package --outdated --format json`/,
      /`PackageBaseAddress\/3\.0\.0`/, /nuspec/, /dependency groups/, /`port check: versions not checked: <where>: <package> <version>: <why>`/,
      /`Microsoft\.EntityFrameworkCore 9\.0\.11 held back by DEV-31`/], 'the guideline');
    assert.doesNotMatch(section, /`dotnet --list-sdks`|net9\.0 held back/);
  });

  test('PortLessons AC-46: scaffold-solution, plan-roadmap, analyse-source and port-item follow BR-30', () => {
    const scaffold = textOf('packs/dotnet-scaffold/skills/scaffold-solution/SKILL.md');
    mustSay(scaffold, [/BR-30/, /the framework the Project settings name/, /`global\.json`/, /`rollForward`/, /`Directory\.Packages\.props`[^.]*latest stable version that supports the target framework/], 'scaffold-solution');
    assert.doesNotMatch(scaffold, /a newer stable major is out than the one installed/);
    for (const name of ['plan-roadmap', 'analyse-source']) {
      mustSay(textOf(SKILL_OF(name)), [/BR-30/, /latest stable version that supports the target/, /no maintained version[^.]*Replace[^.]*recommended Approve/, /never (?:a deviation|proposed) to keep an old version/], name);
      assert.deepEqual(stackHits(textOf(SKILL_OF(name))), [], `${name} names a stack`);
    }
    const start = sectionOf(textOf(PORT_ITEM), '## 1. Start');
    mustSay(start, [/BR-30/, /upgrade every package that became outdated/, /latest stable version that supports the target framework/, /never the target framework/, /its own commit/, /gates green/], 'port-item § 1');
    assert.doesNotMatch(start, /the target framework when a newer stable one is out/);
  });
});

// PortLessons slice 10 (AC-49), from Deskizr's fast gates (a2140e5): the port's reset restores a backup of the freshly
// migrated database while a stamp, the hash of the migration project's files (its scripts and the runner's build), the
// server and the database, still matches; otherwise it migrates as before and writes the backup. The filled run script
// runs in a temporary folder with a fake sqlcmd and a fake dotnet (PORT_SQLCMD, PORT_DOTNET: a .mjs runs with node).
const FAKE_SQLCMD = String.raw`import { appendFileSync } from 'node:fs';
const args = process.argv.slice(2);
const q = args[args.indexOf('-Q') + 1] ?? '';
appendFileSync(process.env.FAKE_LOG, JSON.stringify({ tool: 'sqlcmd', q }) + '\n');
if (q.includes('InstanceDefaultBackupPath')) { console.log(process.env.FAKE_BACKUP_DIR || 'NULL'); process.exit(0); }
if (q.includes('RESTORE DATABASE') && process.env.FAKE_RESTORE_FAILS) process.exit(1);
if (q.includes('BACKUP DATABASE') && process.env.FAKE_BACKUP_FAILS) process.exit(1);
process.exit(0);
`;
const FAKE_RUNNER_DOTNET = String.raw`import { appendFileSync } from 'node:fs';
appendFileSync(process.env.FAKE_LOG, JSON.stringify({ tool: 'dotnet', args: process.argv.slice(2) }) + '\n');
`;
describe('PortLessons slice 10: the port\'s reset restores a stamped backup of the migrated database (AC-49)', () => {
  let dir;
  before(() => {
    const kit = kitCopy();
    dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet');
    assert.equal(run.status, 0, run.output);
  });
  after(cleanup);
  const BACKUP_DIR = 'C:\\Program Files\\Microsoft SQL Server\\MSSQL17.MSSQLSERVER\\MSSQL\\Backup';
  const BACKUP = `${BACKUP_DIR}\\Demo_Port-port-reset.bak`;
  /** A port with the filled run script, a migration project with one script and, unless unbuilt, the runner's build. */
  const portWithRunner = ({ built = true } = {}) => {
    const work = tempDir('port-reset');
    mkdirSync(join(work, '_tools'), { recursive: true });
    writeFileSync(join(work, '_tools/port.mjs'), read(dir, '.claude/templates/porting-dotnet/port-run.mjs.txt').split('<Port.Database>').join('Demo_Port'));
    mkdirSync(join(work, 'src/Migrations/Scripts'), { recursive: true });
    writeFileSync(join(work, 'src/Migrations/Scripts/2026120901_Initial.sql'), 'CREATE TABLE Ticket (Id int);\n');
    mkdirSync(join(work, 'src/Migrations/obj'), { recursive: true });
    writeFileSync(join(work, 'src/Migrations/obj/project.assets.json'), '{}\n');
    if (built) {
      mkdirSync(join(work, 'src/Migrations/bin/Debug/net10.0'), { recursive: true });
      writeFileSync(join(work, 'src/Migrations/bin/Debug/net10.0/Demo.Migrations.dll'), 'build 1');
    }
    mkdirSync(join(work, 'tools'), { recursive: true });
    writeFileSync(join(work, 'tools/sqlcmd.mjs'), FAKE_SQLCMD);
    writeFileSync(join(work, 'tools/dotnet.mjs'), FAKE_RUNNER_DOTNET);
    return work;
  };
  const reset = (work, env = {}) => {
    const log = join(work, 'calls.log');
    writeFileSync(log, '');
    const r = spawnSync(process.execPath, ['_tools/port.mjs', 'reset'], { cwd: work, encoding: 'utf8',
      env: { ...process.env, TEST_SQLSERVER: '', PORT_SQLCMD: join(work, 'tools/sqlcmd.mjs'), PORT_DOTNET: join(work, 'tools/dotnet.mjs'), FAKE_LOG: log, FAKE_BACKUP_DIR: BACKUP_DIR, ...env } });
    const calls = readFileSync(log, 'utf8').split('\n').filter(Boolean).map((l) => JSON.parse(l));
    return { status: r.status, output: `${r.stdout}${r.stderr}`, calls,
      sql: calls.filter((c) => c.tool === 'sqlcmd').map((c) => c.q), migrated: calls.some((c) => c.tool === 'dotnet' && c.args.includes('src/Migrations')) };
  };
  const has = (sql, pattern) => sql.some((q) => pattern.test(q));
  const stampFile = (work) => join(work, 'artifacts/port-run/reset.stamp');

  test('PortLessons AC-49 (outer test): the first reset migrates and writes a backup with its stamp; the next one restores the backup and migrates nothing', () => {
    const work = portWithRunner();
    const first = reset(work);
    assert.equal(first.status, 0, first.output);
    assert.ok(has(first.sql, /^CREATE DATABASE \[Demo_Port\];$/) && first.migrated, `the first reset did not create and migrate:\n${first.output}`);
    assert.ok(has(first.sql, new RegExp(`BACKUP DATABASE \\[Demo_Port\\] TO DISK = N'${BACKUP.replace(/[\\.]/g, '\\$&')}' WITH INIT, FORMAT, COPY_ONLY;`)), first.sql.join('\n'));
    assert.match(first.output, /^port: backup written to .*Demo_Port-port-reset\.bak \(stamp [0-9a-f]{12}\)$/m);
    assert.ok(existsSync(stampFile(work)), 'no stamp was written');
    const second = reset(work);
    assert.equal(second.status, 0, second.output);
    assert.ok(has(second.sql, /RESTORE DATABASE \[Demo_Port\] FROM DISK = N'.*Demo_Port-port-reset\.bak' WITH REPLACE, RECOVERY;/), second.sql.join('\n'));
    assert.ok(!has(second.sql, /CREATE DATABASE|BACKUP DATABASE/) && !second.migrated, `the second reset migrated again:\n${second.output}`);
    assert.match(second.output, /^port: Demo_Port on \. restored at the current schema \(stamp [0-9a-f]{12}\)$/m);
    assert.ok(has(second.sql, /DROP DATABASE/), 'the second reset did not drop the database first');
  });

  for (const [what, change] of [
    ['a migration script changed', (work) => writeFileSync(join(work, 'src/Migrations/Scripts/2026120901_Initial.sql'), 'CREATE TABLE Ticket (Id int, Title nvarchar(200));\n')],
    ['a migration script added', (work) => writeFileSync(join(work, 'src/Migrations/Scripts/2026121001_Comment.sql'), 'CREATE TABLE Comment (Id int);\n')],
    ['the runner built again', (work) => writeFileSync(join(work, 'src/Migrations/bin/Debug/net10.0/Demo.Migrations.dll'), 'build 2')],
  ]) {
    test(`PortLessons AC-49: when ${what}, the reset migrates again and replaces the backup`, () => {
      const work = portWithRunner();
      assert.equal(reset(work).status, 0);
      const before = readFileSync(stampFile(work), 'utf8');
      change(work);
      const again = reset(work);
      assert.equal(again.status, 0, again.output);
      assert.ok(again.migrated && has(again.sql, /CREATE DATABASE/) && has(again.sql, /BACKUP DATABASE/), again.output);
      assert.ok(!has(again.sql, /RESTORE DATABASE/), 'a stale backup was restored');
      assert.notEqual(readFileSync(stampFile(work), 'utf8'), before, 'the stamp did not change');
    });
  }

  test('PortLessons AC-49: a change under obj/ alone keeps the backup', () => {
    const work = portWithRunner();
    assert.equal(reset(work).status, 0);
    writeFileSync(join(work, 'src/Migrations/obj/project.assets.json'), '{ "changed": true }\n');
    const again = reset(work);
    assert.ok(has(again.sql, /RESTORE DATABASE/) && !again.migrated, again.output);
  });

  test('PortLessons AC-49: a failed restore drops the database again, migrates and replaces the backup', () => {
    const work = portWithRunner();
    assert.equal(reset(work).status, 0);
    const failed = reset(work, { FAKE_RESTORE_FAILS: '1' });
    assert.equal(failed.status, 0, failed.output);
    assert.match(failed.output, /^port: the restore failed; the database is migrated again$/m);
    const restoreAt = failed.sql.findIndex((q) => /RESTORE DATABASE/.test(q));
    assert.ok(failed.sql.slice(restoreAt + 1).some((q) => /DROP DATABASE/.test(q)), 'no drop after the failed restore');
    assert.ok(failed.migrated && has(failed.sql, /BACKUP DATABASE/), failed.output);
  });

  test('PortLessons AC-49: without the runner\'s build no backup is trusted: the reset migrates and writes neither a backup nor a stamp', () => {
    const work = portWithRunner({ built: false });
    const r = reset(work);
    assert.equal(r.status, 0, r.output);
    assert.ok(r.migrated && !has(r.sql, /BACKUP DATABASE|RESTORE DATABASE/), r.output);
    assert.ok(!existsSync(stampFile(work)), 'a stamp was written without the runner\'s build');
  });

  test('PortLessons AC-49: a backup that cannot be written leaves no stamp and does not fail the reset', () => {
    const work = portWithRunner();
    const r = reset(work, { FAKE_BACKUP_FAILS: '1' });
    assert.equal(r.status, 0, r.output);
    assert.match(r.output, /^port: no backup written \(.*\); the next reset migrates again$/m);
    assert.ok(!existsSync(stampFile(work)));
    const none = reset(portWithRunner(), { FAKE_BACKUP_DIR: '' });
    assert.equal(none.status, 0, none.output);
    assert.match(none.output, /^port: no backup written \(SQL Server names no default backup folder\); the next reset migrates again$/m);
  });

  test('PortLessons AC-51: the guideline\'s parity harness section names the port\'s reset backup', () => {
    mustSay(sectionOf(read(dir, DOTNET_RULE_TARGET), '## The parity harness'), [/backup of the freshly migrated database/, /stamp/, /restore/, /migrates (again|as before)/], 'the parity harness section');
  });

  test('PortLessons AC-49: the run script\'s header states the backup, its stamp and the fallback', () => {
    mustSay(read(dir, '.claude/templates/porting-dotnet/port-run.mjs.txt').split(/\r?\n/).filter((l) => l.startsWith('//')).map((l) => l.replace(/^\/\/ ?/, '')).join(' '),
      [/backup of the freshly migrated database/, /stamp/, /hash of the migration project's files/, /restores? (it|the backup)[^.]*in place of the create and the migration run/, /migrates as before and replaces (it|the backup)/], 'the run script\'s header');
  });
});

// PortLessons slice 10 (AC-50 to AC-52), from Deskizr's fast gates (a2140e5): the reference run keeps what its Build and
// its Reset made while it still holds, through a stack-neutral module of the porting pack, scripts/reference-cache.mjs (a
// stamp per result, skipped while it matches, --force or --seed to redo); the texts say how; each gate runs once per item.
const CACHE = 'scripts/reference-cache.mjs';
describe('PortLessons slice 10: the reference run\'s cache, a stamp per result (AC-50)', () => {
  let dir;
  let cache;
  before(async () => {
    const kit = kitCopy();
    dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting');
    assert.equal(run.status, 0, run.output);
    cache = await import(pathToFileURL(join(dir, CACHE)).href);
  });
  after(cleanup);
  const cli = (...args) => spawnSync(process.execPath, [CACHE, ...args], { cwd: dir, encoding: 'utf8' });

  test('PortLessons AC-50: the porting pack installs scripts/reference-cache.mjs beside port.mjs and records it', () => {
    assert.deepEqual(readPack(KIT, 'porting').scripts, ['port.mjs', 'reference-cache.mjs']);
    assert.equal(read(dir, CACHE), textOf(`packs/porting/${CACHE}`).replace(/\r\n/g, '\n'));
    assert.ok(Object.keys(record(dir).files ?? {}).includes(CACHE), 'the module is not in the install record');
  });

  test('PortLessons AC-50: the module names no stack', () => {
    assert.deepEqual(stackHits(textOf(`packs/porting/${CACHE}`)), []);
  });

  test('PortLessons AC-50: a stamp is the hash of its parts: the same parts give the same stamp, another commit or option another', () => {
    const a = cache.stampOf({ commit: 'abc', options: ['-x'] });
    assert.match(a, /^[0-9a-f]{64}$/);
    assert.equal(cache.stampOf({ commit: 'abc', options: ['-x'] }), a);
    assert.notEqual(cache.stampOf({ commit: 'abd', options: ['-x'] }), a);
    assert.notEqual(cache.stampOf({ commit: 'abc', options: ['-y'] }), a);
  });

  test('PortLessons AC-50: a result is fresh only with its stamp written, the same stamp, every needed path there and no force; forget takes the stamp away', () => {
    const work = tempDir('reference-cache');
    const file = join(work, '.reference', 'build.stamp');
    const output = join(work, 'bin', 'App.dll');
    const stamp = cache.stampOf({ commit: 'abc' });
    assert.deepEqual(cache.cached(file, stamp), { fresh: false, why: 'no stamp' });
    cache.record(file, stamp);
    assert.ok(existsSync(file), 'record wrote no stamp');
    assert.deepEqual(cache.cached(file, stamp), { fresh: true, why: 'up to date' });
    assert.deepEqual(cache.cached(file, cache.stampOf({ commit: 'abd' })), { fresh: false, why: 'the stamp differs' });
    assert.deepEqual(cache.cached(file, stamp, { force: true }), { fresh: false, why: 'forced' });
    assert.deepEqual(cache.cached(file, stamp, { needs: [output] }), { fresh: false, why: `missing ${output}` });
    mkdirSync(dirname(output), { recursive: true });
    writeFileSync(output, 'built');
    assert.deepEqual(cache.cached(file, stamp, { needs: [output] }), { fresh: true, why: 'up to date' });
    cache.forget(file);
    assert.ok(!existsSync(file));
    assert.deepEqual(cache.cached(file, stamp), { fresh: false, why: 'no stamp' });
    cache.forget(file);
  });

  test('PortLessons AC-50: the hash of files and folders changes with a file\'s content or a new file, not with a skipped folder; a missing path gives none', () => {
    const work = tempDir('reference-cache');
    mkdirSync(join(work, 'scripts', 'obj'), { recursive: true });
    writeFileSync(join(work, 'scripts', '1.sql'), 'one');
    writeFileSync(join(work, 'scripts', 'obj', 'cache'), 'a');
    writeFileSync(join(work, 'runner.bin'), 'build 1');
    const paths = [join(work, 'scripts'), join(work, 'runner.bin')];
    const first = cache.hashFiles(paths, { skip: ['obj'] });
    assert.match(first, /^[0-9a-f]{64}$/);
    writeFileSync(join(work, 'scripts', 'obj', 'cache'), 'b');
    assert.equal(cache.hashFiles(paths, { skip: ['obj'] }), first, 'a skipped folder changed the hash');
    writeFileSync(join(work, 'scripts', '2.sql'), 'two');
    const second = cache.hashFiles(paths, { skip: ['obj'] });
    assert.notEqual(second, first);
    writeFileSync(join(work, 'runner.bin'), 'build 2');
    assert.notEqual(cache.hashFiles(paths, { skip: ['obj'] }), second);
    assert.equal(cache.hashFiles([join(work, 'missing')]), null);
  });

  test('PortLessons AC-50: the local date is yyyy-mm-dd, for a seed whose data takes its dates from the clock', () => {
    assert.equal(cache.localDate(new Date(2026, 11, 10, 23, 30)), '2026-12-10');
    assert.match(cache.localDate(), /^\d{4}-\d{2}-\d{2}$/);
  });

  test('PortLessons AC-50 (outer test): from the command line, check exits 1 with why until record, then 0; --force exits 1; forget takes the stamp away', () => {
    const file = '.reference/demo.stamp';
    const stamp = cache.stampOf({ commit: 'abc', settings: ['demo'], date: '2026-12-10' });
    const none = cli('check', file, stamp);
    assert.equal(none.status, 1, none.stdout + none.stderr);
    assert.match(none.stdout, /^reference-cache: not up to date \(no stamp\)$/m);
    assert.equal(cli('record', file, stamp).status, 0);
    const fresh = cli('check', file, stamp);
    assert.equal(fresh.status, 0, fresh.stdout + fresh.stderr);
    assert.match(fresh.stdout, /^reference-cache: up to date$/m);
    assert.match(cli('check', file, stamp, '--force').stdout, /not up to date \(forced\)/);
    assert.equal(cli('check', file, stamp, '--needs', 'missing.bak').status, 1);
    assert.equal(cli('forget', file).status, 0);
    assert.equal(cli('check', file, stamp).status, 1);
    assert.equal(cli('stamp', '{"commit":"abc","settings":["demo"],"date":"2026-12-10"}').stdout.trim(), stamp);
    const usage = cli('nonsense');
    assert.equal(usage.status, 2);
    assert.match(usage.stderr, /Usage: node scripts\/reference-cache\.mjs/);
  });
});

describe('PortLessons slice 10: the reference run keeps its build and its data, and each gate runs once per item (AC-51, AC-52)', () => {
  let dir;
  before(() => {
    const kit = kitCopy();
    dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting,dotnet-shared,porting-dotnet');
    assert.equal(run.status, 0, run.output);
  });
  after(cleanup);
  const BUILD_CACHE = [/`scripts\/reference-cache\.mjs`/, /Build writes a stamp[^.]*recorded commit[^.]*options/, /skips? its clean and its build/, /`--force` builds again/,
    /stamp is removed before a build starts, so a build that fails leaves none/];
  const SNAPSHOT = [/snapshot of the seeded data/, /stamp[^.]*commit[^.]*settings[^.]*seeding's version/, /local date/, /restores the snapshot in place of the seeding/,
    /seeds as before and replaces the snapshot/, /`--seed` always seeds/, /Seeded data[^.]*either way/];

  test('PortLessons AC-51: run-reference § 4 states the build cache and the data snapshot, naming no stack', () => {
    const four = sectionOf(read(dir, '.claude/skills/run-reference/SKILL.md'), '## 4. ');
    mustSay(four, [...BUILD_CACHE, ...SNAPSHOT], 'run-reference § 4');
    assert.deepEqual(stackHits(four), []);
  });

  test('PortLessons AC-51: the .NET guideline\'s reference run states them for .NET: MSBuild skipped on its stamp, a SQL Server backup restored WITH REPLACE, the data folder copied beside it', () => {
    mustSay(sectionOf(read(dir, DOTNET_RULE_TARGET), '## What the original needs to run'), [/`scripts\/reference-cache\.mjs`/, /MSBuild/, /`--force`/,
      /`BACKUP DATABASE[^`]*COPY_ONLY`/, /`RESTORE DATABASE[^`]*WITH REPLACE[^`]*`/, /`App_Data`/, /`--seed`/, /date/], 'the guideline\'s reference run');
  });

  test('PortLessons AC-51: the .NET guideline\'s testing section names --parallel and its lanes, the Parity tests left out by default, and the disable comment with its reason', () => {
    mustSay(sectionOf(read(dir, DOTNET_RULE_TARGET), '## The testing rules'), [/`--parallel <n>`/, /`TEST_DATABASE_LANE`/, /passes `--test-filter "FullyQualifiedName!~Parity"` itself/, /left out by default/,
      /`\/\/ Stryker disable once all : <reason>`/, /`\/\/ Stryker restore all`/, /not scored/], 'the guideline\'s testing section');
  });

  test('PortLessons AC-52: the porting rule states that each gate runs once per item, naming no stack', () => {
    const row = ruleRow('BR-31');
    mustSay(row, [/[Ee]ach gate once per item/, /reference gate and the item gate run once per item/, /again only when the code or a test changed after (its|their) green run/,
      /The feature gate \(`node \.claude\/hooks\/verify\.mjs --feature`[^)]*\) runs once per item, at the end, after the mutation check and before the parity review/], 'BR-31');
    assert.deepEqual(stackHits(row), []);
  });

  test('PortLessons AC-52: port-item § 3 runs each gate once and the feature gate before the review', () => {
    const three = sectionOf(read(dir, '.claude/skills/port-item/SKILL.md'), '## 3. ');
    mustSay(three, [/BR-31/, /once per item/, /again only when the code or a test changed after/, /`node \.claude\/hooks\/verify\.mjs --feature`/, /before the parity review/], 'port-item § 3');
  });
});

// PortLessons slice 11 (AC-53 to AC-58), the owner's request of 2026-12-10: port-item builds an item test-driven as
// build-slice does, by reference, on Opus 5.5 at low effort; a note lists its tests, and its Seen red line names each
// test's failure in exactly the forms of BR-48; build-slice comes into a port with the porting pack.
// Integration: the installed port.mjs in a temporary port, the installer of a kit copy, the installed texts.
const PARITY_1 = 'Ticket_StoredAndRead_KeepsTitleAndState';
const TWIN_1 = 'TicketViewModelTests.Stored_ticket_keeps_title_and_state';
const PARITY_2 = 'Ticket_Comments_KeepTheirOrder';
const TWIN_2 = 'TicketApiTests.Comments_keep_their_order';
const TESTS_HEADER = '| Parity test | In-process twin | Behaviour |\n|---|---|---|';
const testsRow = (parity, twin, behaviour) => `| ${parity ? `\`${parity}\`` : ''} | ${twin ? `\`${twin}\`` : ''} | ${behaviour} |`;
const TESTS_ROWS = [testsRow(PARITY_1, TWIN_1, 'A stored ticket is read back with its title and state'), testsRow(PARITY_2, TWIN_2, 'A ticket keeps its comments in the order they were written')];
/** Adds the Tests section after Behaviour, with the given rows (or header and rows). */
const withTests = (rows = TESTS_ROWS, header = TESTS_HEADER) => (t) => t.replace(/^## Flows$/m, `## Tests\n\n${header}\n${rows.join('\n')}\n\n## Flows`);
const ENTRIES = {
  parity1: `\`${PARITY_1}\` red because the page is missing: Expected element #ticket-title, found none`,
  twin1: `\`${TWIN_1}\` assertion failed: Assert.Equal() Failure: Expected: Open; Actual: (null)`,
  parity2: `\`${PARITY_2}\` red because the route is missing: 404 Not Found`,
  twin2: `\`${TWIN_2}\` assertion failed: expected [1, 2], got []`,
};
const seenRed = (entries) => proofLine('Seen red on the port', entries.join('; '));
const SEEN_RED_FAULT = (text) => new RegExp(`Proof line Seen red on the port: ${text}`);
const fieldOf = (text, name) => frontmatterField(text, name);

describe('PortLessons slice 11: a port item built test-driven as a slice, its tests listed, Seen red test by test (AC-53 to AC-58)', () => {
  let kit;
  let dir;
  before(() => { kit = kitCopy(); ({ dir } = portTarget(kit)); });
  after(cleanup);
  const portItem = () => read(dir, '.claude/skills/port-item/SKILL.md');
  const step = (n) => sectionOf(portItem(), '## 3. ').split(/\r?\n/).find((line) => line.startsWith(`${n}. `)) ?? '';

  test('PortLessons AC-53: port-item § 3 step 3 reads build-slice § "Test-driven without exception" and applies it by reference, with the mapping', () => {
    mustSay(step(3), [/`build-slice` § "Test-driven without exception"/, /by reference/, /never by copy/], 'port-item § 3 step 3');
    const three = sectionOf(portItem(), '## 3. ');
    for (const [from, to] of [['Integration test', /parity test's in-process twin/], ['Acceptance criterion id', /behaviour, and its `DEV-<n>` when it carries one/], ['Slice base', /item's base commit/], ['Slice gate, mutation evidence, record', /[Ss]tay `port-item`'s own/]]) {
      const row = three.split(/\r?\n/).find((line) => line.trimStart().startsWith(`| ${from} |`)) ?? '';
      assert.match(row, to, `the mapping has no row ${from}`);
    }
  });

  test('PortLessons AC-53: port-item step 2 asks an assertion failure of each in-process twin and a missing page or route only of the out-of-process parity test', () => {
    mustSay(step(2), [/each in-process twin[^.]*assertion failure/, /out-of-process parity test[^.]*(browser|HTTP)[^.]*page or (the )?route is missing/, /`build-slice` § "Test-driven without exception"/], 'port-item § 3 step 2');
    assert.doesNotMatch(step(2), /had no run on the port before its code; its in-process twin/, 'step 2 still offers the twin form');
  });

  test('PortLessons AC-53: no sentence of build-slice\'s section stands copied in port-item', () => {
    const section = sectionOf(readFileSync(join(KIT, '.claude/skills/build-slice/SKILL.md'), 'utf8'), '## Test-driven without exception');
    const sentences = section.split(/(?<=[.:;])\s+|\r?\n/).map((s) => s.replace(/^\d+\.\s*/, '').trim()).filter((s) => s.length > 40);
    for (const sentence of sentences) assert.ok(!portItem().includes(sentence), `port-item copies: ${sentence}`);
  });

  test('PortLessons AC-54: build-slice holds the heading "Test-driven without exception" and port-item names it by that exact name', () => {
    const buildSlice = readFileSync(join(KIT, '.claude/skills/build-slice/SKILL.md'), 'utf8');
    assert.match(buildSlice, /^## Test-driven without exception$/m, 'build-slice lost its heading; port-item refers to it');
    const kitPortItem = readFileSync(join(KIT, 'packs/porting/skills/port-item/SKILL.md'), 'utf8');
    assert.ok(kitPortItem.includes('`build-slice` § "Test-driven without exception"'), 'port-item does not name the section by its exact name');
  });

  test('PortLessons AC-54: port-item runs on Opus 5.5 at low effort, installed too; the parity reviewer and the other porting skills set no model and no effort', () => {
    for (const text of [readFileSync(join(KIT, 'packs/porting/skills/port-item/SKILL.md'), 'utf8'), portItem()]) {
      assert.equal(fieldOf(text, 'model'), 'claude-opus-5-5');
      assert.equal(fieldOf(text, 'effort'), 'low');
    }
    for (const rel of ['agents/parity-reviewer.md', 'skills/run-reference/SKILL.md', 'skills/analyse-source/SKILL.md', 'skills/plan-roadmap/SKILL.md']) {
      const text = readFileSync(join(KIT, 'packs/porting', rel), 'utf8');
      assert.ok(!fieldOf(text, 'model'), `${rel} sets a model`);
      assert.ok(!fieldOf(text, 'effort'), `${rel} sets an effort`);
    }
  });

  for (const [what, change] of [
    ['each twin on an assertion and each parity test on a missing page or route', seenRed([ENTRIES.parity1, ENTRIES.twin1, ENTRIES.parity2, ENTRIES.twin2])],
    ['a parity test on an assertion, in another order', seenRed([ENTRIES.twin2, `\`${PARITY_2}\` assertion failed: expected 2 comments, got 0`, ENTRIES.twin1, ENTRIES.parity1])],
    ['a deviation form covering a parity test and its twin', then(
      (t) => t.replace(/## Deviations(\r?\n)\r?\nnone/, '## Deviations$1$1DEV-2'),
      seenRed([ENTRIES.parity1, ENTRIES.twin1, `not seen red: DEV-2 keeps behaviour the port already has (\`${PARITY_2}\`, \`${TWIN_2}\`)`]))],
  ]) {
    test(`PortLessons AC-55 (outer test): a ported note with a Tests section whose Seen red line holds ${what} is green`, () => {
      const { dir: port } = portTarget(kit);
      edit(port, NOTE, then(withTests(), change));
      const run = portRun(port, 'check');
      assert.equal(run.status, 0, run.output);
      assert.doesNotMatch(run.output, /no ## Tests section/, 'a note with Tests is named as an older note');
    });
  }

  for (const [what, change, fault] of [
    ['a twin red because a page is missing', seenRed([ENTRIES.parity1, `\`${TWIN_1}\` red because the page is missing: not found`, ENTRIES.parity2, ENTRIES.twin2]),
      SEEN_RED_FAULT(`the in-process twin \`${TWIN_1}\` must fail on an assertion, not on a missing page or route`)],
    ['a twin left out', seenRed([ENTRIES.parity1, ENTRIES.parity2, ENTRIES.twin2]), SEEN_RED_FAULT(`the in-process twin \`${TWIN_1}\` was not seen red`)],
    ['a parity test left out', seenRed([ENTRIES.twin1, ENTRIES.parity2, ENTRIES.twin2]), SEEN_RED_FAULT(`the parity test \`${PARITY_1}\` was not seen red`)],
    ['a test not in the Tests table', seenRed([ENTRIES.parity1, ENTRIES.twin1, ENTRIES.parity2, ENTRIES.twin2, '`Other_Test` assertion failed: expected 1, got 0']), SEEN_RED_FAULT('`Other_Test` is not in the note\'s Tests')],
    ['a test twice', seenRed([ENTRIES.parity1, ENTRIES.twin1, ENTRIES.parity2, ENTRIES.twin2, ENTRIES.twin2]), SEEN_RED_FAULT(`\`${TWIN_2}\` stands twice`)],
    ['an empty message', seenRed([ENTRIES.parity1, `\`${TWIN_1}\` assertion failed: `, ENTRIES.parity2, ENTRIES.twin2]), SEEN_RED_FAULT(`\`${TWIN_1}\`: the message is empty or claims no failure`)],
    ['a message that claims no failure', seenRed([ENTRIES.parity1, `\`${TWIN_1}\` assertion failed: none, it was never red`, ENTRIES.parity2, ENTRIES.twin2]), SEEN_RED_FAULT(`\`${TWIN_1}\`: the message is empty or claims no failure`)],
    ['the twin form of 3.25.0', seenRed([ENTRIES.parity1, ENTRIES.twin1, `not seen red: \`${PARITY_2}\` had no run on the port before its code; its in-process twin \`${TWIN_2}\` failed with expected [1, 2], got []`]),
      SEEN_RED_FAULT('"not seen red: `Ticket_Comments_KeepTheirOrder` had no run on the port before its code; its in-process twin .*" is none of its forms \\(BR-48\\)')],
    ['a bare message', proofLine('Seen red on the port', 'Ticket_StoredAndRead_KeepsTitleAndState: expected state Open, got null'),
      SEEN_RED_FAULT('"Ticket_StoredAndRead_KeepsTitleAndState: expected state Open, got null" is none of its forms \\(BR-48\\)')],
    ['a build error as the failure', seenRed([ENTRIES.parity1, `\`${TWIN_1}\` red because the type is missing: error CS0246`, ENTRIES.parity2, ENTRIES.twin2]),
      SEEN_RED_FAULT(`"\`${TWIN_1}\` red because the type is missing: error CS0246" is none of its forms \\(BR-48\\)`)],
  ]) {
    test(`PortLessons AC-56: a ported note with a Tests section whose Seen red line holds ${what} is red`, () => {
      const { dir: port } = portTarget(kit);
      edit(port, NOTE, then(withTests(), change));
      assertRed(port, NOTE, fault);
    });
  }

  for (const [what, tests, fault] of [
    ['a row without its twin', withTests([testsRow(PARITY_1, null, 'A stored ticket is read back'), TESTS_ROWS[1]]), /Tests: row 1 has no in-process twin/],
    ['a row without its parity test', withTests([testsRow(null, TWIN_1, 'A stored ticket is read back'), TESTS_ROWS[1]]), /Tests: row 1 has no parity test/],
    ['a row without its behaviour', withTests([testsRow(PARITY_1, TWIN_1, ''), TESTS_ROWS[1]]), /Tests: row 1 has no behaviour/],
    ['another header', withTests(TESTS_ROWS, '| Parity test | Twin | Behaviour |\n|---|---|---|'), /Tests: the table's header is not \| Parity test \| In-process twin \| Behaviour \|/],
    ['a behaviour whose DEV is not under Deviations', withTests([testsRow(PARITY_1, TWIN_1, 'A stored ticket is read back (DEV-2)'), TESTS_ROWS[1]]), /Tests: row 1 names DEV-2, which is not in the note's Deviations/],
  ]) {
    test(`PortLessons AC-56: a note whose Tests section has ${what} is red`, () => {
      const { dir: port } = portTarget(kit);
      edit(port, NOTE, then(tests, seenRed([ENTRIES.parity1, ENTRIES.twin1, ENTRIES.parity2, ENTRIES.twin2])));
      assertRed(port, NOTE, fault);
    });
  }

  test('PortLessons AC-56: a ported note without a Tests section is read in the older forms, green, and named on one line', () => {
    const { dir: port } = portTarget(kit);
    const run = portRun(port, 'check');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: _port\/items\/P-001\/note\.md: no ## Tests section \(a note from before kit 3\.28\.0\): its Seen red line is read in the older forms$/m);
  });

  test('PortLessons AC-57: the note template holds the Tests section and the Seen red forms; the rule states them naming no stack', () => {
    const template = read(dir, '.claude/templates/port-note-template.md');
    assert.ok(template.indexOf('## Behaviour') < template.indexOf('## Tests') && template.indexOf('## Tests') < template.indexOf('## Flows'), 'the template has no Tests section between Behaviour and Flows');
    mustSay(sectionOf(template, '## Tests'), [/\| Parity test \| In-process twin \| Behaviour \|/, /DEV-/], 'the template\'s Tests');
    const line = template.split(/\r?\n/).find((l) => l.startsWith('- **Seen red on the port**:')) ?? '';
    mustSay(line, [/`test` assertion failed: message/, /`test` red because the page is missing: message/, /`test` red because the route is missing: message/, /not seen red: DEV-n keeps behaviour the port already has/, /each in-process twin/], 'the template\'s Seen red line');
    assert.doesNotMatch(line, /had no run on the port before its code/, 'the template still offers the twin form');
    const rule = read(dir, RULE);
    const forms = rule.split(/\r?\n/).find((l) => l.startsWith('The note\'s Seen red Proof line')) ?? '';
    mustSay(forms, [/Tests section/, /`<test>` assertion failed: <message>/, /`<test>` red because the page is missing: <message>/, /`<test>` red because the route is missing: <message>/, /in-process twin[^.]*assertion/, /out-of-process/, /before kit 3\.28\.0[^.]*older forms/], 'the rule\'s Seen red paragraph');
    assert.deepEqual(stackHits(forms), []);
  });

  test('PortLessons AC-57: port-item § 4 names the Tests section and § 7 lists the item\'s tests with their twins, behaviours and failures', () => {
    mustSay(sectionOf(portItem(), '## 4. '), [/\*\*Tests\*\*[^\n]*parity test[^\n]*in-process twin[^\n]*behaviour/], 'port-item § 4');
    mustSay(sectionOf(portItem(), '## 7. '), [/the item's tests: each parity test and its in-process twin, with the behaviour \(and `DEV-<n>`\) each pins, and the failure each was seen red with/], 'port-item § 7');
  });

  test('PortLessons AC-58: a level 2 install with porting writes build-slice, the kit\'s text, and records it; without porting no skill of the kit', () => {
    const SKILL = '.claude/skills/build-slice/SKILL.md';
    const lf = (text) => text.replace(/\r\n/g, '\n');
    const kitText = lf(readFileSync(join(kit, SKILL), 'utf8'));
    for (const packs of ['porting', 'porting,dotnet-shared,porting-dotnet']) {
      const target = project();
      const run = install(kit, 'apply', target, '--level', '2', '--packs', packs);
      assert.equal(run.status, 0, run.output);
      assert.equal(lf(read(target, SKILL)), kitText, `${packs}: build-slice is not the kit's`);
      assert.ok(SKILL in record(target).files, `${packs}: build-slice is not recorded`);
      const kitSkills = readdirSync(join(target, '.claude/skills')).filter((name) => existsSync(join(kit, '.claude/skills', name)));
      assert.deepEqual(kitSkills, ['build-slice'], `${packs}: more of the kit's skills came with it`);
      const dropped = install(kit, 'apply', target, '--level', '2', '--packs', 'none');
      assert.equal(dropped.status, 0, dropped.output);
      assert.ok(!existsSync(join(target, SKILL)), `${packs}: build-slice stays after the pack is dropped`);
    }
    const plain = project();
    assert.equal(install(kit, 'apply', plain, '--level', '2', '--packs', 'dotnet-shared').status, 0);
    assert.ok(!existsSync(join(plain, SKILL)), 'a level 2 install without porting writes build-slice');
  });
});

// PortLessons slice 12 (kit 3.30.0): faster and cheaper items, the owner's plan of 2026-12-12 (E-1, E-2, E-3, E-8).
// Integration: the installed `scripts/port.mjs preflight` and `check --close` on the fixtures (AC-59, AC-62), and
// `check` on a roadmap with Class rulings (AC-60). Unit: the installed texts (AC-59 to AC-62).
describe('PortLessons slice 12: decisions before the build, rulings by class, a browser that fails fast, costs from the job reports (AC-59 to AC-62)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('PortLessons AC-59: preflight lists for the next todo rows every open deviation and undecided question with its recommendation, each wait and each L to split', () => {
    const { dir } = portTarget(kit, { roadmaps: 'none-free' });
    edit(dir, ROADMAP, item('P-004', 'Size', 'L'));
    const run = portRun(dir, 'preflight', '3');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^preflight: P-002, P-003, P-004$/m);
    assert.match(run.output, /^- DEV-1: open, holds back P-003; recommended: approve: the observable behaviour stays the same$/m);
    assert.match(run.output, /^- Q-2: undecided; recommended: Yes, as a column of their own$/m);
    assert.match(run.output, /^- P-002: dependency P-001 is ported$/m);
    assert.match(run.output, /^- P-004: size L: split it before it is built$/m);
  });

  test('PortLessons AC-59: preflight 1 reads only the first todo row; a deviation of a later row is not listed', () => {
    const { dir } = portTarget(kit, { roadmaps: 'none-free' });
    const run = portRun(dir, 'preflight', '1');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^preflight: P-002$/m);
    assert.doesNotMatch(run.output, /DEV-1/);
  });

  test('PortLessons AC-59: preflight with a count that is not a whole number is a usage error', () => {
    const { dir } = portTarget(kit, { roadmaps: 'none-free' });
    const run = portRun(dir, 'preflight', 'x');
    assert.equal(run.status, 2, run.output);
    assert.match(run.output, /preflight \[<n>\]/);
  });

  test('PortLessons AC-59: plan-roadmap and the rule describe the pre-flight of a batch', () => {
    const skill = textOf(SKILL_OF('plan-roadmap'));
    mustSay(sectionOf(skill, '## Pre-flight of a batch'), [/`node scripts\/port\.mjs preflight/, /one sitting/i, /scope/i, /recommend/i, /before the items are built/i], 'plan-roadmap\'s pre-flight');
    mustSay(ruleRow('BR-32'), [/pre-flight/i, /`node scripts\/port\.mjs preflight/, /one sitting/i], 'BR-32');
  });

  test('PortLessons AC-60: the rule records the owner\'s class rulings of 2026-12-12 and where a port keeps its own', () => {
    mustSay(ruleRow('BR-33'), [/2026-12-12/, /null-guard/i, /EF Core mapping/i, /other survivors[^|]*classif/i, /401/, /fallback policy/i,
      /re-run the reference gate and the mutation check/i, /only under `artifacts\/`/, /## Class rulings/, /never asked again/i], 'BR-33');
  });

  test('PortLessons AC-60: the roadmap template has a Class rulings section; port-item reads it before asking', () => {
    const template = textOf(ROADMAP_TEMPLATE_SRC);
    assert.match(sectionOf(template, '## Class rulings'), /^\| Class \| Ruling \| Date \|$/m);
    mustSay(textOf(SKILL_OF('port-item')), [/Class rulings/, /BR-33/], 'port-item');
  });

  test('PortLessons AC-60: a roadmap with a Class rulings table is green; with another header it is red', () => {
    const { dir } = portTarget(kit);
    const add = (header) => (t) => t.replace(/^## Status/m, `## Class rulings\n\n${header}\n|---|---|---|\n| survivor | accepted | 2026-12-12 |\n\n## Status`);
    edit(dir, ROADMAP, add('| Class | Ruling | Date |'));
    checkGreen(dir, 'a roadmap with Class rulings');
    const other = portTarget(kit).dir;
    edit(other, ROADMAP, add('| Kind | Ruling | Date |'));
    assertRed(other, ROADMAP, /Class rulings: the table's header is not \| Class \| Ruling \| Date \|/);
  });

  test('PortLessons AC-61: port-item checks the browser in its first step and reports failure without it or on NOT WALKED', () => {
    const skill = textOf(SKILL_OF('port-item'));
    mustSay(sectionOf(skill, '## 1. Start'), [/^\*\*The browser first\*\*/m, /Browser tool/, /FAILED/, /failed, not done/i, /each (written )?in full/i, /wildcard/i], 'port-item § 1');
    mustSay(sectionOf(skill, '## 5. The state and the parity review'), [/NOT WALKED[^\n]*FAILED/], 'port-item § 5');
    mustSay(ruleRow('BR-34'), [/first step/i, /failed, not done/i, /NOT WALKED/, /in full/i, /wildcard/i], 'BR-34');
  });

  test('PortLessons AC-62: an item\'s owner time pending does not hold the close; a phase\'s still does', () => {
    const dir = portTarget(kit, { review: 'reviewed', close: 'closed' }).dir;
    edit(dir, ROADMAP, item('P-004', 'Owner time', 'pending'));
    closeGreen(dir, 'an item\'s owner time pending');
    edit(dir, ROADMAP, phaseCost('close', 'Owner time', 'pending'));
    assertCloseRed(dir, /close Owner time is pending/);
  });

  test('PortLessons AC-62: BR-9 and port-item say whoever accepts the item fills agent cost and job time from the job reports', () => {
    mustSay(ruleRow('BR-9'), [/job reports/i, /whoever accepts the item/i, /Central/, /does not hold the close/i], 'BR-9');
    mustSay(textOf(SKILL_OF('port-item')), [/job reports/i, /whoever accepts the item/i], 'port-item');
  });
});

// PortLessons slice 13 (kit 3.31.0): the lessons of Deskizr P-011 and P-012 (the owner's batch of 2026-12-12).
// Integration: the installed `scripts/port.mjs preflight` and `check` (AC-64, AC-65, AC-68) and the filled run script's
// start against a held address (AC-66). Unit: the installed texts (AC-63, AC-66, AC-67).
describe('PortLessons slice 13: the walk by hand, scope in the pre-flight, walk findings, busy addresses and culture, job habits, flaky gates (AC-63 to AC-68)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const AGENT_TEXT = () => textOf('packs/porting/agents/parity-reviewer.md');

  test('PortLessons AC-63: port-item and the parity reviewer walk by hand; a refused script runner is never a reason to stop; NOT WALKED needs the blocking step', () => {
    for (const [what, text] of [['port-item', textOf(SKILL_OF('port-item'))], ['the parity reviewer', AGENT_TEXT()]]) {
      mustSay(text, [/by hand/i, /click/i, /typ/i, /fill/i, /snapshot/i, /`browser_run_code_unsafe`/, /never a reason to stop/i, /blocking step/i, /NOT WALKED[^.]*without[^.]*blocking step/i], what);
    }
    mustSay(ruleRow('BR-35'), [/by hand/i, /`browser_run_code_unsafe`/, /never a reason to stop/i, /blocking step/i], 'BR-35');
  });

  test('PortLessons AC-64: preflight names a row whose Covers a later row also claims, and a count its own list does not reach', () => {
    const { dir } = portTarget(kit, { roadmaps: 'none-free' });
    edit(dir, ROADMAP, then(item('P-004', 'Covers', 'X-1, F-1'), item('P-002', 'Item', 'a user submits a ticket in 3 steps')));
    const run = portRun(dir, 'preflight', '1');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^- P-002: covers F-1, which the later row P-004 also claims: decide which row owns it$/m);
    assert.match(run.output, /^- P-002: names 3 steps, its Covers lists 2: decide the scope before the build$/m);
    const plain = portTarget(kit, { roadmaps: 'none-free' }).dir;
    assert.doesNotMatch(portRun(plain, 'preflight', '3').output, /also claims|decide the scope/);
    mustSay(ruleRow('BR-32'), [/later row/i, /scope/i], 'BR-32');
  });

  const WALK = (rows) => (t) => t.replace(/^## Deviations/m, `## Walk findings\n\n| Finding | Flow | Covered by |\n|---|---|---|\n${rows}\n\n## Deviations`);
  const reviewedNote = (rows) => {
    const { dir } = portTarget(kit, { review: 'reviewed' });
    edit(dir, ROADMAP, item('P-001', 'State', 'reviewed'));
    edit(dir, NOTE, WALK(rows));
    return dir;
  };

  test('PortLessons AC-65: a reviewed note whose walk findings each name a test or why none can is green', () => {
    checkGreen(reviewedNote('| the date picker drops the time | W-1 | `Ticket_DueDate_KeepsTime` |\n| leaving the page asks nothing | W-2 | none: the prompt is the browser\'s own dialog |'), 'walk findings covered');
  });

  test('PortLessons AC-65: check refuses reviewed while a walk finding has neither a test nor why none can', () => {
    for (const cell of ['', 'later', 'none:']) {
      assertRed(reviewedNote(`| the Markdown tabs lose the text | W-1 | ${cell} |`), NOTE, /Walk findings: row 1 has neither a test that covers it nor why none can/);
    }
  });

  test('PortLessons AC-65: the note template, the rule and port-item carry the walk findings', () => {
    assert.match(sectionOf(textOf('packs/porting/templates/port-note-template.md'), '## Walk findings'), /^\| Finding \| Flow \| Covered by \|$/m);
    mustSay(ruleRow('BR-37'), [/Walk findings/, /parity test/i, /`reviewed`/, /why none can/i], 'BR-37');
    mustSay(textOf(SKILL_OF('port-item')), [/Walk findings/, /BR-37/], 'port-item');
  });

  test('PortLessons AC-66: the run script\'s start names the process that holds a busy address and the command to end it', { timeout: 90_000 }, async () => {
    const { dir } = portTarget(kit, { packs: 'porting,dotnet-shared,porting-dotnet' });
    const at = { apiHttps: await freePort(), apiHttp: await freePort(), clientHttps: await freePort(), clientHttp: await freePort() };
    const script = read(dir, '.claude/templates/porting-dotnet/port-run.mjs.txt')
      .split('<Port.Database>').join('Demo_Port')
      .split('<Api.Project>').join('missing/Api.csproj').split('<Client.Project>').join('missing/Client.csproj')
      .split('<Api.Address>').join(`https://127.0.0.1:${at.apiHttps}/`).split('<Client.Address>').join(`https://127.0.0.1:${at.clientHttps}/`)
      .split('<Api.Health>').join(`http://127.0.0.1:${at.apiHttp}/health/live`).split('<Client.Http.Address>').join(`http://127.0.0.1:${at.clientHttp}/`);
    const work = tempDir('port-run');
    writeFileSync(join(work, 'port.mjs'), script);
    const listener = createServer((socket) => { socket.on('error', () => {}); socket.end(); });
    await new Promise((resolve) => listener.listen(at.apiHttps, '127.0.0.1', resolve));
    try {
      const r = await runNodeAsync('port.mjs', ['start'], work, 60_000);
      assert.equal(r.status, 1, r.output);
      assert.match(r.output, new RegExp(`already answers at https://127\\.0\\.0\\.1:${at.apiHttps}/`));
      const end = process.platform === 'win32' ? `taskkill /PID ${process.pid} /T /F` : `kill ${process.pid}`;
      assert.match(r.output, new RegExp(`held by pid ${process.pid} \\(`), r.output);
      assert.ok(r.output.includes(`end it with: ${end}`), r.output);
    } finally {
      await new Promise((resolve) => listener.close(resolve));
    }
  });

  test('PortLessons AC-66: walks run the browser in the original\'s culture, set before the first flow, failing fast', () => {
    for (const [what, text] of [['port-item', textOf(SKILL_OF('port-item'))], ['the parity reviewer', AGENT_TEXT()], ['BR-38', ruleRow('BR-38')]]) {
      mustSay(text, [/culture/i, /en-US/, /before the first flow/i, /fail/i], what);
    }
    mustSay(ruleRow('BR-38'), [/process id/i, /command line/i, /the exact command to end it/i], 'BR-38');
  });

  test('PortLessons AC-67: port-item, the parity reviewer and the rules state how a job works in the checkout', () => {
    const texts = [['port-item', textOf(SKILL_OF('port-item'))], ['the parity reviewer', AGENT_TEXT()], ['BR-39', ruleRow('BR-39')], ['the spec-driven rules', textOf('.claude/rules/spec-driven.md')]];
    for (const [what, text] of texts) {
      mustSay(text, [/one shell command per call/i, /no chains/i, /`\$`/, /`~`/, /worktree/i, /never switch/i, /`artifacts\/`[^.]*never committed/i], what);
    }
  });

  test('PortLessons AC-68: a gate that failed and passed on an immediate re-run, recorded as Flaky with its tests, is a notice of check, not a fault', () => {
    const { dir } = portTarget(kit);
    edit(dir, NOTE, (t) => t.replace(/^(- \*\*Mutation\*\*:.*)$/m, '$1\n- **Flaky**: feature gate failed and passed on an immediate re-run: `SignIn_ByCode_Works`, `SignIn_Expired_Refused`'));
    const run = portRun(dir, 'check');
    assert.equal(run.status, 0, run.output);
    assert.match(run.output, /^port check: notice: _port\/items\/P-001\/note\.md: flaky gate: feature gate failed and passed on an immediate re-run: `SignIn_ByCode_Works`, `SignIn_Expired_Refused`$/m);
    const bare = portTarget(kit).dir;
    edit(bare, NOTE, (t) => t.replace(/^(- \*\*Mutation\*\*:.*)$/m, '$1\n- **Flaky**: the feature gate once'));
    assertRed(bare, NOTE, /Proof line Flaky names no test: write each test in backticks/);
    mustSay(ruleRow('BR-40'), [/flaky/i, /immediate re-run/i, /notice/i, /equivalent/i, /misclassified/i, /--verify/], 'BR-40');
    mustSay(textOf(SKILL_OF('port-item')), [/Flaky/, /immediate re-run/i], 'port-item');
  });

  // 3.31.0 correction: the refusal holds in the state accepted too, not only reviewed.
  test('PortLessons AC-65 (3.31.0 correction): check refuses accepted while a walk finding has neither a test nor why none can', () => {
    const { dir } = portTarget(kit, { review: 'reviewed' });
    edit(dir, ROADMAP, item('P-001', 'State', 'accepted'));
    checkGreen(dir, 'accepted without walk findings');
    edit(dir, NOTE, WALK('| the Markdown tabs lose the text | W-1 | later |'));
    assertRed(dir, NOTE, /Walk findings: row 1 has neither a test that covers it nor why none can/);
  });

  // 3.31.0 correction: copying by markers broke check in Deskizr; every changed place is marked, and the note says take the whole diff.
  test('PortLessons 3.31.0 correction: every place of port.mjs that 3.31.0 changed carries its marker, and the upgrade note says to take the whole diff', () => {
    const script = textOf('packs/porting/scripts/port.mjs').split(/\r?\n/);
    for (const needle of ['const flakyNotes = [];', 'for (const line of flakyNotes) console.log(line);', "{ name: 'Walk findings'", "const covers = idList(at(row, 'Covers'));"]) {
      // The last such line: preflight's scope check is the last place that reads a row's Covers.
      const at = script.findLastIndex((line) => line.includes(needle));
      assert.ok(at > 0, `port.mjs lacks ${needle}`);
      assert.match(script[at - 1], /Kit 3\.31\.0/, `the line before ${needle} is no Kit 3.31.0 marker: ${script[at - 1]}`);
    }
    const older = script.findIndex((line) => line.includes('Kit 3.28.0 (PortLessons BR-48): a note without a Tests section'));
    assert.match(script[older + 1], /olderNotes/, 'the Kit 3.28.0 comment is not above the olderNotes line');
    const entry = textOf('CHANGELOG.md').split(/^## /m).find((part) => part.startsWith('3.31.0 ')) ?? '';
    mustSay(entry, [/whole diff/i, /not by the markers|never by the markers|rather than copy by (the )?markers/i, /git -C <kit> diff [0-9a-f]{7} [0-9a-f]{7} -- packs\/porting\/scripts\/port\.mjs/], 'CHANGELOG 3.31.0');
  });
});

describe('PortLessons 3.31.0 correction: the browser in the original\'s culture, by the project\'s Playwright server configuration (BR-38)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const json = (dir, rel) => JSON.parse(read(dir, rel));
  const CONFIG = '.claude/browser-server.json';
  const port = () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '2', '--packs', 'porting');
    assert.equal(run.status, 0, run.output);
    return dir;
  };

  test('BR-38 (outer test): browser --locale en-US writes the server with its configuration, the configuration holds the locale, and a second run adds nothing', () => {
    const dir = port();
    const run = install(kit, 'browser', dir, '--locale', 'en-US');
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(json(dir, '.mcp.json').mcpServers.playwright, { command: 'npx', args: ['@playwright/mcp@latest', '--headless', '--isolated', '--config', CONFIG] });
    assert.deepEqual(json(dir, CONFIG), { browser: { contextOptions: { locale: 'en-US' } } });
    assert.match(run.stdout, /^browser culture: en-US, in \.claude\/browser-server\.json; every walk starts in it$/m, run.stdout);
    const before = [read(dir, '.mcp.json'), read(dir, CONFIG), read(dir, '.claude/settings.json')];
    const again = install(kit, 'browser', dir, '--locale', 'en-US');
    assert.equal(again.status, 0, again.output);
    assert.match(again.stdout, /^browser tool: nothing to add/m, again.stdout);
    assert.deepEqual([read(dir, '.mcp.json'), read(dir, CONFIG), read(dir, '.claude/settings.json')], before);
  });

  test('BR-38: a server the kit wrote before (3.25) gets the configuration added; another locale is changed and the configuration\'s other keys stay', () => {
    const dir = port();
    assert.equal(install(kit, 'browser', dir).status, 0);
    assert.deepEqual(json(dir, '.mcp.json').mcpServers.playwright.args, ['@playwright/mcp@latest', '--headless', '--isolated']);
    assert.ok(!existsSync(join(dir, CONFIG)), 'without --locale a configuration was written');
    const run = install(kit, 'browser', dir, '--locale', 'en-US');
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(json(dir, '.mcp.json').mcpServers.playwright.args, ['@playwright/mcp@latest', '--headless', '--isolated', '--config', CONFIG]);
    writeFileSync(join(dir, CONFIG), JSON.stringify({ browser: { browserName: 'chromium', contextOptions: { locale: 'nl-BE', viewport: { width: 1280, height: 800 } } } }));
    assert.equal(install(kit, 'browser', dir, '--locale', 'en-GB').status, 0);
    assert.deepEqual(json(dir, CONFIG), { browser: { browserName: 'chromium', contextOptions: { locale: 'en-GB', viewport: { width: 1280, height: 800 } } } });
  });

  test('BR-38: the project\'s own server entry is never changed: the command names the step by hand; a locale that is no culture name writes nothing', () => {
    const dir = port();
    const own = { mcpServers: { browser: { command: 'npx', args: ['@playwright/mcp@0.0.40', '--browser', 'msedge'] } } };
    writeFileSync(join(dir, '.mcp.json'), JSON.stringify(own));
    const run = install(kit, 'browser', dir, '--locale', 'en-US');
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(json(dir, '.mcp.json'), own);
    assert.equal(json(dir, CONFIG).browser.contextOptions.locale, 'en-US');
    assert.match(run.stdout, /^browser culture: add `--config \.claude\/browser-server\.json` to the args of the server browser in \.mcp\.json by hand/m, run.stdout);
    const bad = port();
    const wrong = install(kit, 'browser', bad, '--locale', 'english');
    assert.equal(wrong.status, 1, wrong.output);
    assert.match(wrong.output, /--locale english is no culture name/);
    assert.ok(!existsSync(join(bad, '.mcp.json')) && !existsSync(join(bad, CONFIG)), 'a wrong locale wrote a file');
  });

  test('BR-38: port-item, the parity reviewer and the rule check the language first, set it by the configuration, and fail only when it differs and cannot be changed', () => {
    for (const [what, text] of [['port-item', textOf(SKILL_OF('port-item'))], ['the parity reviewer', textOf('packs/porting/agents/parity-reviewer.md')], ['BR-38', ruleRow('BR-38')]]) {
      mustSay(text, [/snapshot/i, /date or (a )?number/i, /already matches[^.]*go(es)? on/i, /`\.claude\/browser-server\.json`/, /--locale/, /differs and cannot be changed/i, /what (it|was) found/i], what);
    }
    mustSay(textOf('.claude/skills/setup/SKILL.md'), [/--locale/, /`\.claude\/browser-server\.json`/], 'setup');
    mustSay(textOf('.claude/templates/project-settings.md'), [/--locale/], 'the Project settings template');
  });
});
