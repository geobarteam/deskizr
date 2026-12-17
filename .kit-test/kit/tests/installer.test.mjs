// Integration tests of the installer: a copy of the kit, run as a child process against a temporary project folder.
// Kit 3.0.0: the sample pack is dotnet-shared; a pack that needs another and a pack the kit retired are planted in a
// copy of the kit.

import assert from 'node:assert/strict';
import { existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { after, before, describe, test } from 'node:test';
import { br5Violations, frontmatterList, references } from '../tools/pack-checks.mjs';
import { packFiles, readPack } from '../tools/packs.mjs';
import { RECORD, cleanup, install, kitCopy, project, record, sha, tree } from './helpers.mjs';

/** The kit's current version, and the same as the source of a regular expression. Slice 21 of the porting pack moved it to 3.7.1, slice 23 to 3.8.0, slice 22 to 3.9.0, slice 24 to 3.10.0; slice 1 of the scaffold pack to 3.11.0, slice 2 to 3.12.0, slice 3 to 3.13.0, slice 4 to 3.14.0, slice 5 to 3.15.0; slice 1 of the owner grants to 3.16.0; slice 1 of the port lessons to 3.17.0, slice 2 to 3.18.0, slice 3 to 3.19.0, slice 4 to 3.20.0, its correction to 3.20.1; slice 5 to 3.21.0; slice 6 to 3.22.0; build-slice on Sonnet to 3.23.0; slice 7 of the port lessons to 3.24.0; slice 8 to 3.25.0, its corrections to 3.25.1 and 3.25.2; slice 9 to 3.26.0; slice 10 to 3.27.0, the correction of slice 9 to 3.27.1; build-slice on Opus 5.5 at low effort to 3.27.2; slice 11 of the port lessons to 3.28.0; the fix of a partial Drop to 3.28.1; the dev branch flow to 3.29.0; slice 12 of the port lessons to 3.30.0; slice 13 to 3.31.0. */
const KIT_NOW = '3.32.0';
const NOW = KIT_NOW.replace(/\./g, '\\.');
const RULES = '.claude/rules/spec-driven.md';
const TEMPLATE = '.claude/templates/project-settings.md';
/** The rule of the dotnet-shared pack, and its script. */
const RULE = '.claude/rules/testing-for-agents.md';
/** Unreleased (2026-12-16): the coding guideline of dotnet-shared, for every C# repository. */
const CODING_RULE = '.claude/rules/coding-csharp.md';
const SCRIPT = 'scripts/mutation-check.mjs';
const PACK_RULE = 'packs/dotnet-shared/rules/testing-for-agents.md';
const OWN_TEXT = "# The project's own testing rule\n";
/** The installer's output rows as { path: action }, e.g. { '.claude/rules/x.md': 'collision, kept' }. */
const rows = (stdout) =>
  Object.fromEntries(stdout.split(/\r?\n/).flatMap((line) => {
    const match = /^([a-z]+(?:, [a-z]+)?)\s+((?:\.claude|scripts)\/\S+)/.exec(line);
    return match ? [[match[2], match[1]]] : [];
  }));
const read = (dir, rel) => readFileSync(join(dir, rel), 'utf8');
const write = (dir, rel, content) => {
  mkdirSync(dirname(join(dir, rel)), { recursive: true });
  writeFileSync(join(dir, rel), content);
};
const append = (dir, rel, line) => writeFileSync(join(dir, rel), read(dir, rel) + line);
/** Plants a pack in a kit copy: one path-scoped rule, the given needs. */
const plantPack = (kit, name, needs = []) => {
  write(kit, `packs/${name}/pack.json`, JSON.stringify({ name, description: `the ${name} pack`, needs, rules: [name] }));
  write(kit, `packs/${name}/rules/${name}.md`, `---\npaths:\n  - "src/**"\n---\n# ${name}\n`);
};

describe('packs: install, record, keep', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('AC-1: on a 2.1.0 project at level 3 without packs, apply changes the kit texts, adds nothing, removes the retired files, records 3.0.0 and no pack', () => {
    const dir = project('project-2.1.0');
    assert.equal(record(dir).kitVersion, '2.1.0', 'the fixture is a 2.1.0 install');
    const before = tree(dir);
    const run = install(kit, 'apply', dir);
    assert.equal(run.status, 0, run.output);
    const after = tree(dir);
    const changed = Object.keys(after).filter((p) => p in before && before[p] !== after[p] && p !== RECORD);
    const added = Object.keys(after).filter((p) => !(p in before));
    const removed = Object.keys(before).filter((p) => !(p in after));
    const expected = [
      RULES, TEMPLATE, '.claude/skills/bugfix/SKILL.md', '.claude/skills/build-slice/SKILL.md', '.claude/skills/investigate/SKILL.md',
      '.claude/skills/write-spec/SKILL.md', '.claude/skills/amend-spec/SKILL.md', '.claude/skills/new-feature/SKILL.md',
      '.claude/agents/spec-critic.md', '.claude/agents/spec-reviewer.md', '.claude/templates/spec-template.md',
      '.claude/hooks/guard.mjs', '.claude/hooks/verify.mjs', '.claude/templates/settings-fragment.json', '.claude/settings.json',
      // Porting slice 3: the config template gained `process: null`.
      '.claude/templates/spec-driven.json',
    ];
    assert.deepEqual(changed.sort(), expected.sort(), 'files changed by the update');
    assert.deepEqual(added, [], 'files added by the update');
    assert.deepEqual(removed.sort(), ['.claude/agents/slice-verifier.md', '.claude/templates/slice-recap-template.md'], 'files removed by the update');
    assert.equal(record(dir).kitVersion, KIT_NOW);
    assert.deepEqual(record(dir).packs, []);
  });

  for (const level of [1, 3]) {
    test(`AC-2: apply --packs dotnet-shared at level ${level} installs the rules (testing and, since the Unreleased entry of 2026-12-16, coding) and the script, records the pack with a hash per file and names it`, () => {
      const dir = project();
      const run = install(kit, 'apply', dir, '--level', String(level), '--packs', 'dotnet-shared');
      assert.equal(run.status, 0, run.output);
      const rec = record(dir);
      assert.deepEqual(rec.packs, ['dotnet-shared']);
      assert.equal(rec.level, level);
      const expected = packFiles(kit, ['dotnet-shared']);
      assert.deepEqual(Object.keys(expected).sort(), [CODING_RULE, RULE, SCRIPT].sort());
      assert.match(read(dir, CODING_RULE), /^<!-- guideline: coding -->$/m, 'the installed coding guideline carries no coding role');
      for (const [rel, content] of Object.entries(expected)) {
        assert.equal(sha(read(dir, rel)), sha(content), `${rel} differs from the kit's copy`);
        assert.equal(rec.files[rel], sha(content), `${rel} not recorded with its hash`);
      }
      assert.match(run.stdout, new RegExp(`level ${level}.*dotnet-shared`), 'the output names the pack next to the level');
      if (level === 1) assert.ok(!existsSync(join(dir, '.claude/skills')), 'level 1 installs no skills');
    });
  }

  test('AC-3: after an install with dotnet-shared, apply without --packs keeps the pack and reports its files as same', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--packs', 'dotnet-shared').status, 0);
    const run = install(kit, 'apply', dir);
    assert.equal(run.status, 0, run.output);
    assert.deepEqual(record(dir).packs, ['dotnet-shared']);
    assert.equal(rows(run.stdout)[RULE], 'same', run.stdout);
    assert.equal(rows(run.stdout)[SCRIPT], 'same', run.stdout);
  });

  test('AC-4: an unknown pack gives BR-1 with the kit\'s pack names, writes nothing and exits non-zero', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--packs', 'bogus');
    assert.notEqual(run.status, 0);
    assert.match(run.stderr, /install: unknown pack bogus; the kit has: azure-deploy, blazor-wasm-azure, dotnet-scaffold, dotnet-shared, porting, porting-dotnet$/m);
    assert.deepEqual(tree(dir), {}, 'something was written');
  });

  for (const [label, args] of [
    ['empty', ['--packs']],
    ['an empty value', ['--packs', '']],
    ['none with a name', ['--packs', 'none,dotnet-shared']],
  ]) {
    test(`AC-4: --packs ${label} gives BR-6, writes nothing and exits non-zero`, () => {
      const dir = project();
      const run = install(kit, 'apply', dir, ...args);
      assert.notEqual(run.status, 0);
      assert.match(run.stderr, /install: --packs takes pack names, or none/);
      assert.deepEqual(tree(dir), {}, 'something was written');
    });
  }

  for (const level of [1, 2, 3]) {
    test(`AC-5: apply at level ${level} without --packs installs no pack file`, () => {
      const dir = project();
      const run = install(kit, 'apply', dir, '--level', String(level));
      assert.equal(run.status, 0, run.output);
      for (const rel of [RULE, SCRIPT]) assert.ok(!existsSync(join(dir, rel)), `${rel} installed without --packs`);
      assert.deepEqual(record(dir).packs, []);
    });
  }

  test('AC-6: every installed pack file passes the pack checks: path-scoped rules, resolved references, no secret', () => {
    const dir = project('project-2.1.0');
    assert.equal(install(kit, 'apply', dir, '--packs', 'dotnet-shared').status, 0);
    const known = new Set([...readPack(kit, 'dotnet-shared').agents, ...readPack(kit, 'dotnet-shared').skills]);
    for (const rel of [RULE, SCRIPT]) {
      const text = read(dir, rel);
      assert.deepEqual(br5Violations(text), [], `BR-5 violated in ${rel}`);
      assert.deepEqual(references(text).filter((ref) => !known.has(ref.name)), [], `BR-4 violated in ${rel}`);
    }
    assert.ok(frontmatterList(read(dir, RULE), 'paths').length > 0, 'the rule has no paths scope');
  });
});

describe("a project's own files and its edits to pack files survive install, update and removal", () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test("AC-8: the project's own file at a pack path is collision, kept and unchanged; with --overwrite it is replaced and recorded", () => {
    const dir = project();
    write(dir, RULE, OWN_TEXT);
    const run = install(kit, 'apply', dir, '--level', '1', '--packs', 'dotnet-shared');
    assert.equal(run.status, 0, run.output);
    assert.equal(sha(read(dir, RULE)), sha(OWN_TEXT), "the project's own file was replaced");
    assert.equal(rows(run.stdout)[RULE], 'collision, kept', run.stdout);
    assert.equal(record(dir).files[RULE], undefined, 'a kept file was recorded');
    assert.match(run.stdout, /1 file\(s\) kept/); // PortLessons BR-20 (3.21.0): one term, kept

    const kitText = packFiles(kit, ['dotnet-shared'])[RULE];
    const force = install(kit, 'apply', dir, '--overwrite', RULE);
    assert.equal(force.status, 0, force.output);
    assert.equal(rows(force.stdout)[RULE], 'collision, overwritten', force.stdout);
    assert.equal(sha(read(dir, RULE)), sha(kitText), "the file is not the kit's copy");
    assert.equal(record(dir).files[RULE], sha(kitText), 'the replaced file is not recorded');
  });

  test("AC-9: a pack file changed in the project is modified, kept when the kit's pack changes, and the unchanged pack file is replaced", () => {
    const changingKit = kitCopy();
    const dir = project();
    assert.equal(install(changingKit, 'apply', dir, '--level', '1', '--packs', 'dotnet-shared').status, 0);
    append(dir, RULE, "\n<!-- the project's edit -->\n");
    const edited = read(dir, RULE);
    append(changingKit, PACK_RULE, '\n<!-- changed in the kit -->\n');
    append(changingKit, `packs/dotnet-shared/${SCRIPT}`, '\n// changed in the kit\n');

    const run = install(changingKit, 'apply', dir);
    assert.equal(run.status, 0, run.output);
    assert.equal(sha(read(dir, RULE)), sha(edited), "the project's edit was lost");
    assert.equal(rows(run.stdout)[RULE], 'modified, kept', run.stdout);
    assert.match(run.stdout, new RegExp(`kept, differs from kit ${NOW}: ${RULE.replace(/\./g, '\\.')}`));
    assert.equal(rows(run.stdout)[SCRIPT], 'update', run.stdout);
    assert.equal(sha(read(dir, SCRIPT)), sha(read(changingKit, `packs/dotnet-shared/${SCRIPT}`)), 'the unchanged pack file was not replaced');
  });

  test('AC-10: apply --packs none removes the unchanged pack files, keeps and lists the changed ones, and records no pack', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '1', '--packs', 'dotnet-shared').status, 0);
    append(dir, RULE, "\n<!-- the project's edit -->\n");
    const edited = read(dir, RULE);

    const run = install(kit, 'apply', dir, '--packs', 'none');
    assert.equal(run.status, 0, run.output);
    assert.ok(!existsSync(join(dir, SCRIPT)), 'the unchanged pack file was not removed');
    assert.equal(rows(run.stdout)[SCRIPT], 'remove', run.stdout);
    assert.equal(sha(read(dir, RULE)), sha(edited), 'the edited pack file was replaced');
    assert.equal(rows(run.stdout)[RULE], 'modified, kept', run.stdout);
    assert.match(run.stdout, /packs: none/);
    assert.deepEqual(record(dir).packs, []);
    assert.ok(existsSync(join(dir, '.claude/agents/spec-reviewer.md')), "the kit's own files stay");
  });

  test('AC-10: the command remove removes the unchanged pack files and keeps the changed ones', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '1', '--packs', 'dotnet-shared').status, 0);
    append(dir, RULE, "\n<!-- the project's edit -->\n");
    const edited = read(dir, RULE);

    const run = install(kit, 'remove', dir);
    assert.equal(run.status, 0, run.output);
    assert.ok(!existsSync(join(dir, SCRIPT)), 'the unchanged pack file was not removed');
    assert.equal(rows(run.stdout)[SCRIPT], 'removed', run.stdout);
    assert.equal(sha(read(dir, RULE)), sha(edited), 'the edited pack file was replaced');
    assert.equal(rows(run.stdout)[RULE], 'kept', run.stdout);
    assert.equal(record(dir), null, 'the record was not removed');
    assert.ok(!existsSync(join(dir, '.claude/agents/spec-reviewer.md')), "the kit's own files are removed too");
  });
});

describe('packs that need another, and packs the kit no longer has', () => {
  after(cleanup);

  test('AC-15: a pack that needs another is refused alone (BR-2), writes nothing, and installs with it', () => {
    const kit = kitCopy();
    plantPack(kit, 'extra', ['dotnet-shared']);
    const dir = project();
    const alone = install(kit, 'apply', dir, '--level', '1', '--packs', 'extra');
    assert.notEqual(alone.status, 0);
    assert.match(alone.stderr, /install: pack extra needs pack dotnet-shared; add it to --packs/);
    assert.deepEqual(tree(dir), {}, 'something was written');
    const both = install(kit, 'apply', dir, '--level', '1', '--packs', 'dotnet-shared,extra');
    assert.equal(both.status, 0, both.output);
    assert.deepEqual(record(dir).packs, ['dotnet-shared', 'extra']);
  });

  test('3.0.0: an update of a project that recorded a pack the kit no longer has drops the pack, removes its unchanged files and keeps its changed ones', () => {
    const kit = kitCopy();
    plantPack(kit, 'retired-one');
    plantPack(kit, 'retired-two');
    const dir = project('project-2.1.0');
    assert.equal(install(kit, 'apply', dir, '--packs', 'dotnet-shared,retired-one,retired-two').status, 0);
    append(dir, '.claude/rules/retired-two.md', "\n<!-- the project's edit -->\n");
    rmSync(join(kit, 'packs/retired-one'), { recursive: true });
    rmSync(join(kit, 'packs/retired-two'), { recursive: true });

    const run = install(kit, 'apply', dir);
    assert.equal(run.status, 0, run.output);
    assert.match(run.stdout, new RegExp(`pack retired-one is no longer in kit ${NOW}: dropped`));
    assert.match(run.stdout, new RegExp(`pack retired-two is no longer in kit ${NOW}: dropped`));
    assert.ok(!existsSync(join(dir, '.claude/rules/retired-one.md')), 'the unchanged file of a retired pack was not removed');
    assert.equal(rows(run.stdout)['.claude/rules/retired-one.md'], 'remove', run.stdout);
    assert.ok(existsSync(join(dir, '.claude/rules/retired-two.md')), 'the changed file of a retired pack was removed');
    assert.equal(rows(run.stdout)['.claude/rules/retired-two.md'], 'modified, kept', run.stdout);
    assert.deepEqual(record(dir).packs, ['dotnet-shared']);
    assert.ok(existsSync(join(dir, RULE)), 'the kept pack lost its file');
  });

  test('3.0.0: naming a pack the kit no longer has on --packs is still refused as unknown', () => {
    const kit = kitCopy();
    const dir = project();
    const run = install(kit, 'apply', dir, '--packs', 'operations');
    assert.notEqual(run.status, 0);
    assert.match(run.stderr, /install: unknown pack operations; the kit has: azure-deploy, blazor-wasm-azure, dotnet-scaffold, dotnet-shared/);
  });
});

// PortingPack slice 23 (kit 3.8.0, AC-98): the azure-deploy pack installs alone, at two levels, with its rule and every
// template in place, the folders of the templates kept. The outer test of the slice.
describe('Porting slice 23: the azure-deploy pack installs alone (AC-98)', () => {
  const AZURE_RULE = '.claude/rules/deployment-azure.md';
  // Slice 24 (AC-105): the pack's skill arrives with it.
  const AZURE_SKILL = '.claude/skills/setup-azure-deploy/SKILL.md';
  const AZURE_TEMPLATES = [
    'infrastructure/main.bicep',
    ...['app-service-plan', 'app-service', 'static-web-app', 'sql-database', 'storage', 'application-insights'].map((name) => `infrastructure/modules/${name}.bicep`),
    'infrastructure/parameters/environment.bicepparam',
    ...['build', 'deploy-infrastructure', 'deploy', 'deploy-environment'].map((name) => `workflows/${name}.yml`),
  ].map((rel) => `.claude/templates/azure-deploy/${rel}`);
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  for (const level of [1, 3]) {
    test(`Porting AC-98 (outer test): apply --packs azure-deploy alone at level ${level} puts the rule and every template in place, folders kept, each with the content the kit has`, () => {
      const dir = project();
      const run = install(kit, 'apply', dir, '--level', String(level), '--packs', 'azure-deploy');
      assert.equal(run.status, 0, run.output);
      const rec = record(dir);
      assert.deepEqual(rec.packs, ['azure-deploy']);
      assert.equal(rec.level, level);
      assert.equal(rec.process ?? null, null, 'the pack brought a process');
      const expected = packFiles(kit, ['azure-deploy']);
      assert.deepEqual(Object.keys(expected).sort(), [AZURE_RULE, AZURE_SKILL, ...AZURE_TEMPLATES].sort());
      for (const [rel, content] of Object.entries(expected)) {
        assert.equal(sha(read(dir, rel)), sha(content), `${rel} differs from the kit's copy`);
        assert.equal(rec.files[rel], sha(content), `${rel} not recorded with its hash`);
      }
      // The content is the pack's, not a stand-in: the rule states the sign-in and the entry point is a template.
      assert.match(read(dir, AZURE_RULE), /OIDC federation/, 'the installed rule does not state the sign-in');
      assert.match(read(dir, '.claude/templates/azure-deploy/infrastructure/main.bicep'), /^targetScope = 'resourceGroup'$/m, 'the installed main.bicep is not the entry point');
      assert.ok(!Object.keys(tree(dir)).some((rel) => /port/.test(rel)), 'a porting file arrived');
    });
  }

  test('Porting AC-98: an unknown pack is refused with the kit\'s packs listed, azure-deploy first', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--packs', 'azure-deploy,bogus');
    assert.notEqual(run.status, 0);
    assert.match(run.stderr, /install: unknown pack bogus; the kit has: azure-deploy, /);
    assert.deepEqual(tree(dir), {}, 'something was written');
  });

  test('Porting AC-98: a project that has its own file at a template\'s path keeps it and sees the collision', () => {
    const dir = project();
    const own = '.claude/templates/azure-deploy/infrastructure/main.bicep';
    write(dir, own, '// the project\'s own template\n');
    const run = install(kit, 'apply', dir, '--level', '1', '--packs', 'azure-deploy');
    assert.equal(run.status, 0, run.output);
    assert.equal(read(dir, own), '// the project\'s own template\n', 'the project\'s own file was replaced');
    assert.equal(rows(run.stdout)[own], 'collision, kept', run.stdout);
    assert.equal(record(dir).files[own], undefined, 'a kept file was recorded');
    assert.ok(existsSync(join(dir, '.claude/templates/azure-deploy/workflows/deploy.yml')), 'the other templates were not installed');
  });
});

// PortingPack slice 22 (kit 3.9.0, AC-90): the blazor-wasm-azure pack installs with azure-deploy, at two levels, and is
// refused without it. The outer test of the slice.
describe('Porting slice 22: the blazor-wasm-azure pack installs with azure-deploy (AC-90)', () => {
  const WASM_RULE = '.claude/rules/architecture-blazor-wasm-azure.md';
  const WASM_TEMPLATES = ['staticwebapp.config.json', 'service-worker.published.js', 'index-service-worker.html', 'CookieHandler.cs.txt', 'ApiCrossSiteSetup.cs.txt', 'SessionTokens.cs.txt', 'ISessionTokenValidator.cs.txt', 'SessionTokenAuthenticationHandler.cs.txt', 'ISessionTokenStore.cs.txt']
    .map((name) => `.claude/templates/blazor-wasm-azure/${name}`);
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  for (const level of [1, 3]) {
    test(`Porting AC-90 (outer test): apply --packs azure-deploy,blazor-wasm-azure at level ${level} puts the rule and every template in place, each with the content the kit has, and no porting file arrives`, () => {
      const dir = project();
      const run = install(kit, 'apply', dir, '--level', String(level), '--packs', 'azure-deploy,blazor-wasm-azure');
      assert.equal(run.status, 0, run.output);
      const rec = record(dir);
      assert.deepEqual([...rec.packs].sort(), ['azure-deploy', 'blazor-wasm-azure']);
      assert.equal(rec.level, level);
      const expected = packFiles(kit, ['blazor-wasm-azure']);
      assert.deepEqual(Object.keys(expected).sort(), [WASM_RULE, ...WASM_TEMPLATES].sort());
      for (const [rel, content] of Object.entries(expected)) {
        assert.equal(sha(read(dir, rel)), sha(content), `${rel} differs from the kit's copy`);
        assert.equal(rec.files[rel], sha(content), `${rel} not recorded with its hash`);
      }
      // The content is the pack's, not a stand-in: the guideline carries its role and the handler sets the credentials mode.
      assert.match(read(dir, WASM_RULE), /^<!-- guideline: architecture -->$/m, 'the installed guideline carries no architecture role');
      assert.match(read(dir, WASM_RULE), /Two deployables/, 'the installed guideline does not state what runs where');
      assert.match(read(dir, '.claude/templates/blazor-wasm-azure/CookieHandler.cs.txt'), /SetBrowserRequestCredentials\(BrowserRequestCredentials\.Include\)/, 'the installed handler is not the template');
      assert.ok(existsSync(join(dir, '.claude/rules/deployment-azure.md')), 'the pack it needs was not installed with it');
      assert.deepEqual(Object.keys(tree(dir)).filter((rel) => /port/.test(rel)), [], 'a porting file arrived');
    });
  }

  test('Porting AC-90: --packs blazor-wasm-azure alone is refused naming the pack it needs, and nothing is written', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '1', '--packs', 'blazor-wasm-azure');
    assert.notEqual(run.status, 0, run.output);
    assert.match(run.stderr, /install: pack blazor-wasm-azure needs pack azure-deploy; add it to --packs/);
    assert.deepEqual(tree(dir), {}, 'something was written');
  });

  test('Porting AC-90: a project that has its own file at a template\'s path keeps it and sees the collision', () => {
    const dir = project();
    const own = '.claude/templates/blazor-wasm-azure/staticwebapp.config.json';
    write(dir, own, '{ "own": true }\n');
    const run = install(kit, 'apply', dir, '--level', '1', '--packs', 'azure-deploy,blazor-wasm-azure');
    assert.equal(run.status, 0, run.output);
    assert.equal(read(dir, own), '{ "own": true }\n', 'the project\'s own file was replaced');
    assert.equal(rows(run.stdout)[own], 'collision, kept', run.stdout);
    assert.equal(record(dir).files[own], undefined, 'a kept file was recorded');
    assert.ok(existsSync(join(dir, '.claude/templates/blazor-wasm-azure/CookieHandler.cs.txt')), 'the other templates were not installed');
  });
});

// PortingPack slice 24 (kit 3.10.0, AC-105): the azure-deploy pack's skill arrives with the pack. The outer test of the
// slice: what the skill does cannot run without a model, so its text is checked in pack-sources.test.mjs (AC-104).
describe('Porting slice 24: the azure-deploy pack installs its skill (AC-105)', () => {
  const SKILL = '.claude/skills/setup-azure-deploy/SKILL.md';
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Porting AC-105 (outer test): apply --packs azure-deploy at level 1 puts the skill setup-azure-deploy in place, with the content the kit has, and records it', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '1', '--packs', 'azure-deploy');
    assert.equal(run.status, 0, run.output);
    assert.ok(existsSync(join(dir, SKILL)), `${SKILL} is not installed`);
    const kitText = packFiles(kit, ['azure-deploy'])[SKILL];
    assert.equal(sha(read(dir, SKILL)), sha(kitText), 'the installed skill differs from the kit\'s copy');
    assert.equal(record(dir).files[SKILL], sha(kitText), 'the skill is not recorded with its hash');
    // The content is the skill, not a stand-in: it says what it never does and where it reads the rule.
    assert.match(read(dir, SKILL), /never signs in to Azure/, 'the installed skill does not say what it never does');
    assert.match(read(dir, SKILL), /`\.claude\/rules\/deployment-azure\.md`/, 'the installed skill does not name the rule it reads');
    assert.ok(existsSync(join(dir, '.claude/rules/deployment-azure.md')), 'the rule the skill reads was not installed with it');
    assert.deepEqual(Object.keys(tree(dir)).filter((rel) => rel.startsWith('.claude/skills/') && rel !== SKILL), [], 'level 1 installed another skill');
  });

  test('Porting AC-105: a second run keeps the skill and reports it as same', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '1', '--packs', 'azure-deploy').status, 0);
    const run = install(kit, 'apply', dir);
    assert.equal(run.status, 0, run.output);
    assert.equal(rows(run.stdout)[SKILL], 'same', run.stdout);
  });
});

// ScaffoldPack slice 1 (kit 3.11.0, AC-2): the dotnet-scaffold pack installs with the packs it needs, at two levels, and
// is refused without one of them. The outer test of the slice.
describe('Scaffold slice 1: the dotnet-scaffold pack installs with the packs it needs (AC-2)', () => {
  const GUIDELINE = '.claude/rules/architecture-dotnet-solution.md';
  const WITH_NEEDS = 'azure-deploy,blazor-wasm-azure,dotnet-scaffold,dotnet-shared';
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  for (const level of [1, 3]) {
    test(`Scaffold AC-2 (outer test): apply --packs ${WITH_NEEDS} at level ${level} in an empty project puts the guideline in place unchanged, beside the guidelines of the packs it needs`, () => {
      const dir = project();
      const run = install(kit, 'apply', dir, '--level', String(level), '--packs', WITH_NEEDS);
      assert.equal(run.status, 0, run.output);
      const rec = record(dir);
      assert.deepEqual([...rec.packs].sort(), WITH_NEEDS.split(','));
      assert.equal(rec.level, level);
      const kitText = packFiles(kit, ['dotnet-scaffold'])[GUIDELINE];
      assert.equal(sha(read(dir, GUIDELINE)), sha(kitText), 'the installed guideline differs from the kit\'s copy');
      assert.equal(rec.files[GUIDELINE], sha(kitText), 'the guideline is not recorded with its hash');
      // The content is the guideline, not a stand-in: it carries its role and states the onion and the sign-in.
      assert.match(read(dir, GUIDELINE), /^<!-- guideline: architecture -->$/m, 'the installed guideline carries no architecture role');
      assert.match(read(dir, GUIDELINE), /^## BR-4: The onion, inside one project$/m, 'the installed guideline does not state the onion');
      assert.match(read(dir, GUIDELINE), /^### BR-15: The challenge ⚠️$/m, 'the installed guideline does not state the sign-in');
      for (const needed of ['.claude/rules/architecture-blazor-wasm-azure.md', '.claude/rules/deployment-azure.md', RULE]) assert.ok(existsSync(join(dir, needed)), `${needed}, of a pack it needs, was not installed with it`);
    });
  }

  for (const [packs, needs] of [['dotnet-scaffold', 'dotnet-shared'], ['dotnet-scaffold,dotnet-shared', 'blazor-wasm-azure'], ['azure-deploy,blazor-wasm-azure,dotnet-scaffold', 'dotnet-shared']]) {
    test(`Scaffold AC-2: --packs ${packs} is refused naming ${needs}, the pack it needs, and nothing is written`, () => {
      const dir = project();
      const run = install(kit, 'apply', dir, '--level', '1', '--packs', packs);
      assert.notEqual(run.status, 0, run.output);
      assert.match(run.stderr, new RegExp(`install: pack dotnet-scaffold needs pack ${needs}; add it to --packs`));
      assert.deepEqual(tree(dir), {}, 'something was written');
    });
  }

  // ScaffoldPack slice 2 (kit 3.12.0, AC-22 in part): the pack's script lands in the project's scripts/ folder, its templates under .claude/templates/dotnet-scaffold/.
  test('Scaffold AC-22 (slice 2): the install puts scripts/scaffold.mjs and every template of the pack in place, each with the content the kit has, and records them', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '1', '--packs', WITH_NEEDS);
    assert.equal(run.status, 0, run.output);
    const expected = packFiles(kit, ['dotnet-scaffold']);
    assert.ok('scripts/scaffold.mjs' in expected, 'the kit\'s pack has no script');
    assert.ok(Object.keys(expected).filter((rel) => rel.startsWith('.claude/templates/dotnet-scaffold/')).length >= 20, 'the kit\'s pack has not its templates');
    for (const [rel, content] of Object.entries(expected)) {
      assert.equal(sha(read(dir, rel)), sha(content), `${rel} differs from the kit's copy`);
      assert.equal(record(dir).files[rel], sha(content), `${rel} not recorded with its hash`);
    }
    assert.match(read(dir, 'scripts/scaffold.mjs'), /SCAFFOLD_DOTNET/, 'the installed script is not the scaffold');
    assert.match(rows(run.stdout)['scripts/scaffold.mjs'], /^add/, run.stdout);
  });

  // ScaffoldPack slice 5 (kit 3.15.0, AC-22): the outer test of the slice. What the skill does cannot run without a model,
  // so its text is checked in pack-sources.test.mjs (AC-21).
  const SKILL = '.claude/skills/scaffold-solution/SKILL.md';
  for (const level of [1, 3]) {
    test(`Scaffold AC-22 (outer test, slice 5): apply --packs ${WITH_NEEDS} at level ${level} in an empty project puts the skill scaffold-solution and scripts/scaffold.mjs in place, with the content the kit has, and records them`, () => {
      const dir = project();
      const run = install(kit, 'apply', dir, '--level', String(level), '--packs', WITH_NEEDS);
      assert.equal(run.status, 0, run.output);
      const expected = packFiles(kit, ['dotnet-scaffold']);
      for (const rel of [SKILL, 'scripts/scaffold.mjs']) {
        assert.ok(rel in expected, `the kit's pack has no ${rel}`);
        assert.equal(sha(read(dir, rel)), sha(expected[rel]), `${rel} differs from the kit's copy`);
        assert.equal(record(dir).files[rel], sha(expected[rel]), `${rel} not recorded with its hash`);
      }
      // The content is the skill, not a stand-in: it names the guideline it reads and the script it runs.
      assert.match(read(dir, SKILL), /^name: scaffold-solution$/m, 'the installed skill is not scaffold-solution');
      assert.match(read(dir, SKILL), /`\.claude\/rules\/architecture-dotnet-solution\.md`/, 'the installed skill does not name the guideline it reads');
      assert.ok(existsSync(join(dir, '.claude/rules/architecture-dotnet-solution.md')), 'the guideline the skill reads was not installed with it');
      assert.ok(existsSync(join(dir, '.claude/skills/setup-azure-deploy/SKILL.md')), 'the skill it names as the next step was not installed with it');
    });
  }

  // PortLessons slice 3 (kit 3.19.0, AC-11, BR-15): the script lists the missing .gitignore lines; the skill adds them after it.
  test('PortLessons AC-11: the installed scaffold-solution adds the .gitignore lines the script lists as missing to the end of the existing .gitignore, after the script, and names them in its final answer', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '1', '--packs', WITH_NEEDS);
    assert.equal(run.status, 0, run.output);
    const skill = read(dir, SKILL);
    const step3 = skill.slice(skill.indexOf('## 3. Plan, then apply'), skill.indexOf('## 4. Prove the result'));
    assert.match(step3, /After `apply`[^\n]*`\.gitignore` lines the script lists as missing[^\n]*added to the end of the existing `\.gitignore`/, 'step 3 does not add the missing lines after the script');
    const final = skill.slice(skill.indexOf('## 6. Final answer'));
    assert.match(final, /`\.gitignore` lines it listed as missing[^\n]*added to the end of the existing `\.gitignore`/, 'the final answer does not name the lines it added');
  });

  // PortLessons slice 4 (kit 3.20.0, AC-13): in a port, step 5 writes verify.reference from the porting-dotnet template.
  test('PortLessons AC-13: the installed scaffold-solution step 5 writes verify.reference from the porting-dotnet template in a port', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '1', '--packs', WITH_NEEDS);
    assert.equal(run.status, 0, run.output);
    const skill = read(dir, SKILL);
    const step5 = skill.slice(skill.indexOf('## 5. Write the Project settings'), skill.indexOf('## 6. Final answer'));
    assert.match(step5, /\*\*In a port\*\*[^\n]*`verify\.reference`[^\n]*`\.claude\/templates\/porting-dotnet\/verify-reference\.json`/, 'step 5 does not write verify.reference from the template in a port');
    assert.match(step5, /\*\*In a port\*\*[^\n]*`PARITY_TARGET`[^\n]*`original`/, 'step 5 does not name PARITY_TARGET original');
  });

  test('Scaffold AC-22 (slice 5): a second run keeps the skill and reports it as same', () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '1', '--packs', WITH_NEEDS).status, 0);
    const run = install(kit, 'apply', dir);
    assert.equal(run.status, 0, run.output);
    assert.equal(rows(run.stdout)[SKILL], 'same', run.stdout);
  });
});

// OwnerGrants slice 1 (kit 3.16.0, AC-11): the config template carries the owner's grants, all false, and the base branch.
describe('OwnerGrants AC-11: the installed config template holds ownerGrants all false and baseBranch main', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('AC-11: the template installed at level 2 parses, with the three grants false and baseBranch main', () => {
    const dir = project();
    const run = install(kit, 'apply', dir, '--level', '2');
    assert.equal(run.status, 0, run.output);
    const config = JSON.parse(read(dir, '.claude/templates/spec-driven.json'));
    assert.deepEqual(config.ownerGrants, { commit: false, push: false, mergeByPullRequest: false });
    assert.equal(config.baseBranch, 'main');
  });
});

// OneTypePerFile slice 1 (kit 3.32.0, AC-3): a project that installed the grouped templates of 3.31.0 and did not change them
// gets the split ones on update, and the grouped ones are removed; one it changed is kept and listed.
describe('OneTypePerFile AC-3: the update replaces the grouped templates with the split ones', () => {
  const PACKS = 'azure-deploy,blazor-wasm-azure,dotnet-scaffold,dotnet-shared';
  const GROUPED = ['dotnet-scaffold/SharedDomain.cs.txt', 'dotnet-scaffold/SharedInfrastructure.cs.txt', 'dotnet-scaffold/sample/SampleContracts.cs.txt'].map((name) => `.claude/templates/${name}`);
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  /** A project that has 3.31.0's grouped templates installed by the kit: planted and recorded with their hashes. */
  const projectWithGrouped = () => {
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '1', '--packs', PACKS).status, 0);
    const file = join(dir, RECORD);
    const rec = JSON.parse(readFileSync(file, 'utf8'));
    for (const rel of GROUPED) {
      const text = `// Goes to: grouped (3.31.0)\npublic interface I${rel.length} {}\n`;
      write(dir, rel, text);
      rec.files[rel] = sha(text);
    }
    writeFileSync(file, JSON.stringify(rec, null, 2));
    return dir;
  };

  test('AC-3: the grouped templates the project did not change are removed and the split ones installed', () => {
    const dir = projectWithGrouped();
    for (const rel of ['.claude/templates/dotnet-scaffold/shared/IClock.cs.txt', '.claude/templates/dotnet-scaffold/sample/SampleDto.cs.txt', '.claude/templates/blazor-wasm-azure/SessionTokens.cs.txt']) rmSync(join(dir, rel), { force: true });
    const run = install(kit, 'apply', dir);
    assert.equal(run.status, 0, run.output);
    for (const rel of GROUPED) {
      assert.equal(rows(run.stdout)[rel], 'remove', `${rel}: ${run.stdout}`);
      assert.ok(!existsSync(join(dir, rel)), `${rel} is left`);
      assert.equal(record(dir).files[rel], undefined, `${rel} is still recorded`);
    }
    for (const rel of ['.claude/templates/dotnet-scaffold/shared/IClock.cs.txt', '.claude/templates/dotnet-scaffold/sample/SampleDto.cs.txt', '.claude/templates/blazor-wasm-azure/SessionTokens.cs.txt']) {
      assert.equal(rows(run.stdout)[rel], 'add', `${rel}: ${run.stdout}`);
      assert.ok(existsSync(join(dir, rel)), `${rel} was not installed`);
    }
  });

  test('AC-3: a grouped template the project changed is kept and listed, and the split ones still arrive', () => {
    const dir = projectWithGrouped();
    append(dir, GROUPED[0], '// the project\'s edit\n');
    const run = install(kit, 'apply', dir);
    assert.equal(run.status, 0, run.output);
    assert.equal(rows(run.stdout)[GROUPED[0]], 'modified, kept', run.stdout);
    assert.ok(existsSync(join(dir, GROUPED[0])), 'the changed template was removed');
    assert.ok(existsSync(join(dir, '.claude/templates/dotnet-scaffold/shared/IClock.cs.txt')), 'the split template was not installed');
  });
});
