// Kit 3.0.1: the mutation check finds a single-file spec as well as a spec folder, picks Stryker.NET's runner from the test
// projects (mtp for testing platform applications and for xunit.v3 and TUnit, vstest otherwise; --runner overrides) and lets
// the caller choose the test projects (--test-project) and the tests (--test-filter). Ported from the zyggy project's fix
// (981f2f2): Stryker.NET's VSTest runner cannot activate mutants in xunit.v3's own test process, which gave false 9% scores.
// Unit tests of the pure parts, then the installed script end to end with a fake dotnet.

import assert from 'node:assert/strict';
import { execFileSync, spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { after, describe, test } from 'node:test';
import { KIT, cleanup, project } from './helpers.mjs';
import { MAX_PARALLEL, PARITY_EXCLUDED, lanesFor, parseArgs, pickRunner, pool, projectProbe, score, specLocation, strykerConfig } from '../packs/dotnet-shared/scripts/mutation-check.mjs';

const base = ['--slice', '5', '--base', 'abc123'];

describe('mutation check 3.0.1: the pure parts', () => {
  test('parseArgs: keeps the original options', () => {
    const o = parseArgs([...base, '--feature', '62-x', '--files', 'src/A.cs', 'src/B.cs']);
    assert.equal(o.slice, '5');
    assert.equal(o.base, 'abc123');
    assert.equal(o.feature, '62-x');
    assert.deepEqual(o.files, ['src/A.cs', 'src/B.cs']);
    assert.equal(o.runner, undefined);
    assert.equal(o.testProjects, null);
    assert.equal(o.testFilter, undefined);
    assert.throws(() => parseArgs([...base, '--unknown']), /unknown option --unknown/);
    assert.throws(() => parseArgs(['--base', 'abc']), /--slice/);
    assert.throws(() => parseArgs(['--slice', '1']), /--base/);
  });

  test('parseArgs: --runner takes vstest or mtp', () => {
    assert.equal(parseArgs([...base, '--runner', 'vstest']).runner, 'vstest');
    assert.equal(parseArgs([...base, '--runner', 'mtp']).runner, 'mtp');
    assert.throws(() => parseArgs([...base, '--runner', 'nunit']), /--runner/);
  });

  test('parseArgs: --test-project takes one or more .csproj paths', () => {
    const o = parseArgs([...base, '--test-project', 'tests/A/A.csproj', 'tests\\B\\B.csproj', '--runner', 'vstest']);
    assert.deepEqual(o.testProjects, ['tests/A/A.csproj', 'tests/B/B.csproj']);
    assert.equal(o.runner, 'vstest');
    assert.throws(() => parseArgs([...base, '--test-project']), /--test-project/);
    assert.throws(() => parseArgs([...base, '--test-project', 'tests/A/A.dll']), /--test-project/);
  });

  test('PortLessons AC-40: a repeated --test-project (and --files) keeps every path, once each, in the order given', () => {
    const o = parseArgs([...base, '--test-project', 'src/Test/Unit/U.csproj', '--test-project', 'src/Test/Integration/I.csproj', 'src/Test/Unit/U.csproj',
      '--files', 'src/A.cs', '--files', 'src/B.cs']);
    assert.deepEqual(o.testProjects, ['src/Test/Unit/U.csproj', 'src/Test/Integration/I.csproj']);
    assert.deepEqual(o.files, ['src/A.cs', 'src/B.cs']);
  });

  test('parseArgs: --test-filter takes a dotnet test filter expression', () => {
    assert.equal(parseArgs([...base, '--test-filter', 'FullyQualifiedName~WorkTests']).testFilter, 'FullyQualifiedName~WorkTests');
    assert.throws(() => parseArgs([...base, '--test-filter']), /--test-filter/);
  });

  test('Porting AC-28: parseArgs: --evidence takes a folder; --slice takes an item id', () => {
    const o = parseArgs(['--slice', 'P-001', '--base', 'abc123', '--evidence', '_port/items/P-001']);
    assert.equal(o.slice, 'P-001');
    assert.equal(o.evidence, '_port/items/P-001');
    assert.equal(parseArgs(base).evidence, undefined);
    assert.throws(() => parseArgs([...base, '--evidence']), /--evidence/);
  });

  test('parseArgs: --feature accepts a single-file spec name with its .md', () => {
    assert.equal(parseArgs([...base, '--feature', '62-job-round-trip-friction.md']).feature, '62-job-round-trip-friction');
    assert.throws(() => parseArgs([...base, '--feature', 'a/b']), /--feature/);
  });

  test('specLocation: the folder layout <specs>/<F>/spec.md', () => {
    const exists = (p) => p === '_specs/62-x/spec.md';
    assert.deepEqual(specLocation('_specs', '62-x', exists), { spec: '_specs/62-x/spec.md', evidenceDir: '_specs/62-x' });
  });

  test('specLocation: the single-file layout <specs>/<F>.md keeps evidence in <specs>/<F>/', () => {
    const exists = (p) => p === '_specs/62-x.md';
    assert.deepEqual(specLocation('_specs', '62-x', exists), { spec: '_specs/62-x.md', evidenceDir: '_specs/62-x' });
  });

  test('specLocation: the folder layout wins when both exist; null when neither does', () => {
    assert.equal(specLocation('_specs', '62-x', () => true).spec, '_specs/62-x/spec.md');
    assert.equal(specLocation('_specs', '62-x', () => false), null);
  });

  const testProject = (isTestingPlatform, ...packages) => ({ isTestingPlatform, packages });

  test('projectProbe: reads dotnet msbuild -getProperty -getItem JSON, after any restore output', () => {
    const output = 'Determining projects to restore...\n  All projects are up-to-date for restore.\n{\n  "Properties": { "IsTestingPlatformApplication": "false" },\n  "Items": { "PackageReference": [ { "Identity": "xunit.v3", "Version": "4.0.1" }, { "Identity": "NSubstitute" } ] }\n}\n';
    assert.deepEqual(projectProbe(output), { isTestingPlatform: 'false', packages: ['xunit.v3', 'NSubstitute'] });
    assert.equal(projectProbe('no json here'), null);
    assert.equal(projectProbe('{ not json'), null);
  });

  test('pickRunner: the option wins', () => {
    assert.deepEqual(pickRunner('vstest', [testProject('true', 'xunit.v3')]), { runner: 'vstest' });
  });

  test('pickRunner: vstest for VSTest-only projects (xunit 2, NUnit, MSTest without the testing platform)', () => {
    assert.equal(pickRunner(undefined, [testProject('false', 'xunit', 'xunit.runner.visualstudio'), testProject('', 'NUnit')]).runner, 'vstest');
  });

  test('pickRunner: mtp when the projects are testing platform applications', () => {
    assert.equal(pickRunner(undefined, [testProject('true', 'MSTest'), testProject('True', 'NUnit')]).runner, 'mtp');
  });

  test('pickRunner: mtp for xunit.v3 and TUnit even when IsTestingPlatformApplication is false', () => {
    // xunit.v3 runs its tests in the test executable, out of the VSTest host, where Stryker.NET's VSTest runner cannot activate mutants
    assert.equal(pickRunner(undefined, [testProject('false', 'xunit.v3', 'xunit.runner.visualstudio', 'Microsoft.NET.Test.Sdk')]).runner, 'mtp');
    assert.equal(pickRunner(undefined, [testProject('false', 'xunit.v3.core')]).runner, 'mtp');
    assert.equal(pickRunner(undefined, [testProject('', 'TUnit')]).runner, 'mtp');
  });

  test('pickRunner: a mix of runners is an error naming --runner', () => {
    assert.match(pickRunner(undefined, [testProject('false', 'xunit.v3'), testProject('false', 'xunit')]).error, /--runner/);
  });

  test('strykerConfig: the test filter goes into the config', () => {
    assert.deepEqual(strykerConfig({ testFilter: 'FullyQualifiedName~X|FullyQualifiedName~Y' }), {
      'stryker-config': { 'test-case-filter': 'FullyQualifiedName~X|FullyQualifiedName~Y' },
    });
  });
});

// End to end: the script as installed in a project, with a fake dotnet that logs its calls, answers `msbuild -getProperty`
// with the JSON in FAKE_MSBUILD (keyed by the project path; absent: exit 1) and writes FAKE_REPORT as Stryker's report.

const SCRIPT = 'packs/dotnet-shared/scripts/mutation-check.mjs';
const FAKE_DOTNET = String.raw`import { appendFileSync, existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
const args = process.argv.slice(2);
const started = Date.now();
if (args[0] === 'tool' && args[1] === 'run' && process.env.FAKE_STRYKER_MS) await new Promise((r) => setTimeout(r, Number(process.env.FAKE_STRYKER_MS)));
const testProjects = args.flatMap((a, i) => (a === '--test-project' ? [args[i + 1]] : []));
appendFileSync(process.env.FAKE_DOTNET_LOG, JSON.stringify({ cwd: process.cwd(), args, lane: process.env.TEST_DATABASE_LANE ?? null, started, ended: Date.now(),
  testProjectsFound: testProjects.map((p) => existsSync(join(process.cwd(), p))) }) + '\n');
if (args[0] === 'tool' && args[1] === 'restore') process.exit(0);
if (args[0] === 'msbuild') {
  const answer = JSON.parse(process.env.FAKE_MSBUILD || '{}')[args[1]];
  if (!answer) process.exit(1);
  console.log('  Determining projects to restore...');
  console.log(JSON.stringify(answer, null, 2));
  process.exit(0);
}
if (args[0] === 'tool' && args[1] === 'run' && args[2] === 'dotnet-stryker') {
  const out = args[args.indexOf('--output') + 1];
  mkdirSync(join(out, 'reports'), { recursive: true });
  // FAKE_REPORTS: one report per --project (its file paths relative to the project's folder), else FAKE_REPORT for every run.
  const per = process.env.FAKE_REPORTS ? JSON.parse(process.env.FAKE_REPORTS)[args[args.indexOf('--project') + 1]] : null;
  writeFileSync(join(out, 'reports', 'mutation-report.json'), per ? JSON.stringify(per) : readFileSync(process.env.FAKE_REPORT, 'utf8'));
  process.exit(0);
}
process.exit(1);
`;
const UNIT = 'tests/App.Tests/App.Tests.csproj';
const INTEGRATION = 'tests/App.Integration.Tests/App.Integration.Tests.csproj';
const git = (dir, args) => execFileSync('git', ['-c', 'user.name=kit', '-c', 'user.email=kit@example.org', ...args], { cwd: dir, encoding: 'utf8', stdio: ['ignore', 'pipe', 'pipe'] });

function put(dir, rel, text) {
  mkdirSync(join(dir, rel, '..'), { recursive: true });
  writeFileSync(join(dir, rel), text);
}

/** A git project on branch feature/export with two test projects and the given spec files; the slice changes src/App/Export.cs. */
function mutationProject(specs) {
  const dir = project();
  put(dir, 'CLAUDE.md', ['# App', '', '## Project settings', '', '- **Specs folder**: `_specs/`', '', '### Pack values', '',
    `- **Test projects**: \`${UNIT}\`, \`${INTEGRATION}\``, '- **Mutation threshold**: `80`', ''].join('\n'));
  put(dir, '.config/dotnet-tools.json', JSON.stringify({ version: 1, isRoot: true, tools: { 'dotnet-stryker': { version: '5.1.0', commands: ['dotnet-stryker'] } } }));
  put(dir, '.gitignore', 'artifacts/\nreport.json\ndotnet-log.txt\n');
  for (const [path, text] of Object.entries(specs)) put(dir, path, text);
  put(dir, 'src/App/App.csproj', '<Project Sdk="Microsoft.NET.Sdk" />\n');
  put(dir, 'src/App/Export.cs', 'namespace App;\n\npublic static class Export\n{\n}\n');
  put(dir, UNIT, '<Project Sdk="Microsoft.NET.Sdk" />\n');
  put(dir, INTEGRATION, '<Project Sdk="Microsoft.NET.Sdk" />\n');
  put(dir, 'tools/dotnet.mjs', FAKE_DOTNET);
  put(dir, 'scripts/mutation-check.mjs', readFileSync(join(KIT, SCRIPT), 'utf8'));
  git(dir, ['init', '-q', '-b', 'feature/export']);
  git(dir, ['add', '-A']);
  git(dir, ['commit', '-q', '-m', 'base']);
  const baseCommit = git(dir, ['rev-parse', 'HEAD']).trim();
  put(dir, 'src/App/Export.cs', 'namespace App;\n\npublic static class Export\n{\n    public static string Csv(int n) => n > 0 ? "a" : "b";\n}\n');
  return { dir, base: baseCommit };
}

const SPEC = '# Spec: Export\n\n## Status\n\n- branch `feature/export` from `main`\n';
const REPORT = (dir) => JSON.stringify({ schemaVersion: '2', files: { [join(dir, 'src/App/Export.cs')]: { language: 'cs', source: '', mutants: [
  { id: '1', mutatorName: 'Conditional (true) mutation', status: 'Killed', location: { start: { line: 5, column: 5 }, end: { line: 5, column: 9 } } },
] } } });
const probe = (isTestingPlatform, ...packages) => ({ Properties: { IsTestingPlatformApplication: isTestingPlatform }, Items: { PackageReference: packages.map((Identity) => ({ Identity })) } });

function run(dir, args, msbuild = {}, report = REPORT, extraEnv = {}) {
  writeFileSync(join(dir, 'report.json'), report(dir));
  const log = join(dir, 'dotnet-log.txt');
  writeFileSync(log, '');
  const env = { ...process.env, MUTATION_CHECK_DOTNET: join(dir, 'tools/dotnet.mjs'), FAKE_DOTNET_LOG: log, FAKE_REPORT: join(dir, 'report.json'), FAKE_MSBUILD: JSON.stringify(msbuild), ...extraEnv };
  delete env.TEST_DATABASE_LANE;
  const r = spawnSync(process.execPath, [join(dir, 'scripts/mutation-check.mjs'), ...args], { cwd: dir, encoding: 'utf8', env });
  const calls = readFileSync(log, 'utf8').split('\n').filter(Boolean).map((l) => JSON.parse(l));
  const strykerCalls = calls.filter((c) => c.args[2] === 'dotnet-stryker');
  const stryker = strykerCalls.map((c) => c.args);
  return { status: r.status, stdout: r.stdout ?? '', output: `${r.stdout ?? ''}${r.stderr ?? ''}`, calls, stryker, strykerCalls };
}

const runnerOf = (args) => args[args.indexOf('-t') + 1];
const testProjectsOf = (args) => args.flatMap((a, i) => (a === '--test-project' ? [args[i + 1]] : []));

describe('mutation check 3.0.1: end to end with a fake dotnet', () => {
  after(cleanup);

  test('a single-file spec <specs>/<F>.md is found by --feature (with or without .md) and from the branch; the evidence goes to <specs>/<F>/', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export.md': SPEC });
    for (const args of [['--feature', 'Export'], ['--feature', 'Export.md'], []]) {
      const r = run(dir, ['--slice', '1', '--base', b, ...args]);
      assert.equal(r.status, 0, `${args.join(' ')}: ${r.output}`);
      assert.ok(existsSync(join(dir, '_specs/Export/mutation-1.md')), `${args.join(' ')}: no evidence in _specs/Export/`);
      assert.match(r.stdout, /^Evidence: _specs\/Export\/mutation-1\.md /m);
    }
  });

  test('the folder layout still works and wins over a single file of the same name; without a spec the usage error stays exit 2', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC, '_specs/Export.md': '# old\n' });
    const r = run(dir, ['--slice', '1', '--base', b]);
    assert.equal(r.status, 0, r.output);
    assert.match(r.stdout, /^mutation: score 100% \(killed 1, survived 0, no coverage 0, timeout 0\)$/m, 'the score line changed');
    assert.ok(existsSync(join(dir, '_specs/Export/mutation-1.md')));
    const none = run(dir, ['--slice', '1', '--base', b, '--feature', 'Missing']);
    assert.equal(none.status, 2);
    assert.match(none.output, /_specs\/<FeatureName>\/spec\.md or _specs\/<FeatureName>\.md must exist/);
  });

  test('the runner comes from the test projects: mtp for xunit.v3 with IsTestingPlatformApplication false, vstest for xunit 2', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    const v3 = run(dir, ['--slice', '1', '--base', b], { [UNIT]: probe('false', 'xunit.v3', 'xunit.runner.visualstudio'), [INTEGRATION]: probe('false', 'xunit.v3') });
    assert.equal(v3.status, 0, v3.output);
    assert.equal(runnerOf(v3.stryker[0]), 'mtp');
    assert.match(v3.output, /runner mtp \(from the test projects\)/);
    const v2 = run(dir, ['--slice', '1', '--base', b], { [UNIT]: probe('false', 'xunit', 'xunit.runner.visualstudio'), [INTEGRATION]: probe('', 'NUnit') });
    assert.equal(runnerOf(v2.stryker[0]), 'vstest');
  });

  test('a mix of runners is a usage error (exit 2) and runs no Stryker; --runner overrides and skips the evaluation', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    const mix = { [UNIT]: probe('false', 'xunit.v3'), [INTEGRATION]: probe('false', 'xunit') };
    const mixed = run(dir, ['--slice', '1', '--base', b], mix);
    assert.equal(mixed.status, 2, mixed.output);
    assert.match(mixed.output, /--runner vstest\|mtp/);
    assert.equal(mixed.stryker.length, 0);
    const forced = run(dir, ['--slice', '1', '--base', b, '--runner', 'vstest'], mix);
    assert.equal(forced.status, 0, forced.output);
    assert.equal(runnerOf(forced.stryker[0]), 'vstest');
    assert.ok(!forced.calls.some((c) => c.args[0] === 'msbuild'), 'the projects were evaluated despite --runner');
  });

  test('a project that cannot be evaluated keeps the former default, mtp, with a warning', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    const r = run(dir, ['--slice', '1', '--base', b]);
    assert.equal(r.status, 0, r.output);
    assert.equal(runnerOf(r.stryker[0]), 'mtp');
    assert.match(r.output, /cannot evaluate .*runner mtp assumed/);
  });

  test('--test-project replaces the Pack values\' test projects; a missing one is a usage error', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    const r = run(dir, ['--slice', '1', '--base', b, '--test-project', INTEGRATION, '--runner', 'mtp']);
    assert.equal(r.status, 0, r.output);
    assert.deepEqual(testProjectsOf(r.stryker[0]), ['../../tests/App.Integration.Tests/App.Integration.Tests.csproj']);
    const missing = run(dir, ['--slice', '1', '--base', b, '--test-project', 'tests/Nope/Nope.csproj']);
    assert.equal(missing.status, 2);
    assert.match(missing.output, /test project not found: tests\/Nope\/Nope\.csproj/);
  });

  test('--test-filter goes to Stryker.NET as test-case-filter in a config file of the run; without it no config file is passed', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    const r = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp', '--test-filter', 'FullyQualifiedName~ExportTests']);
    assert.equal(r.status, 0, r.output);
    const args = r.stryker[0];
    const file = args[args.indexOf('--config-file') + 1];
    assert.ok(args.includes('--config-file'), `no --config-file: ${args.join(' ')}`);
    const config = JSON.parse(readFileSync(join(dir, 'src/App', file), 'utf8'));
    assert.deepEqual(config, { 'stryker-config': { 'test-case-filter': 'FullyQualifiedName~ExportTests' } });
    assert.ok(!run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp']).stryker[0].includes('--config-file'));
  });
});

// Porting slice 8 (BR-21): --evidence <folder> writes the evidence there as mutation-<slice>.md and looks for no spec;
// for a port --slice takes the item id. Without it the check behaves as before.
const SURVIVOR = (dir) => JSON.stringify({ schemaVersion: '2', files: { [join(dir, 'src/App/Export.cs')]: { language: 'cs', source: '', mutants: [
  { id: '1', mutatorName: 'Conditional (true) mutation', status: 'Survived', location: { start: { line: 5, column: 5 }, end: { line: 5, column: 9 } } },
] } } });

describe('Porting AC-28: the mutation check for a roadmap item, with --evidence and no spec', () => {
  after(cleanup);
  const ITEM = '_port/items/P-001';

  test('Porting AC-28: with --evidence, --slice P-001, no --feature and no spec the evidence lands in the item\'s folder and the score decides the exit code', () => {
    const { dir, base: b } = mutationProject({});
    const green = run(dir, ['--slice', 'P-001', '--base', b, '--evidence', ITEM, '--runner', 'mtp']);
    assert.equal(green.status, 0, green.output);
    assert.match(green.stdout, /^mutation: score 100% \(killed 1, survived 0, no coverage 0, timeout 0\)$/m);
    assert.match(green.stdout, /^Evidence: _port\/items\/P-001\/mutation-P-001\.md /m);
    assert.match(readFileSync(join(dir, ITEM, 'mutation-P-001.md'), 'utf8'), /^# Mutation check: P-001$/m);
    assert.ok(!existsSync(join(dir, '_specs')), 'a specs folder was written');
    const red = run(dir, ['--slice', 'P-001', '--base', b, '--evidence', ITEM, '--runner', 'mtp'], {}, SURVIVOR);
    assert.equal(red.status, 1, red.output);
    assert.match(red.stdout, /^mutation: score 0% \(killed 0, survived 1/m);
    assert.match(readFileSync(join(dir, ITEM, 'mutation-P-001.md'), 'utf8'), /Conditional \(true\) mutation` \| survived/);
  });

  test('Porting AC-28: without --evidence and without a spec the usage error is today\'s', () => {
    const { dir, base: b } = mutationProject({});
    const r = run(dir, ['--slice', 'P-001', '--base', b, '--runner', 'mtp']);
    assert.equal(r.status, 2, r.output);
    assert.match(r.output, /mutation-check: name the feature whose spec the slice builds: --feature <FeatureName> \(_specs\/<FeatureName>\/spec\.md or _specs\/<FeatureName>\.md must exist\)/);
    assert.ok(!existsSync(join(dir, ITEM)), 'evidence was written without --evidence');
  });

  test('Porting AC-28: with a spec and without --evidence the output and the evidence are today\'s', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    const r = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp']);
    assert.equal(r.status, 0, r.output);
    assert.match(r.stdout, /^Evidence: _specs\/Export\/mutation-1\.md \(commit it with the slice; classify each survivor there\)\.$/m);
    assert.ok(existsSync(join(dir, '_specs/Export/mutation-1.md')));
    assert.ok(!existsSync(join(dir, '_port')), 'evidence went to the port folder');
  });
});

// PortLessons slice 10 (AC-47, AC-48), from Deskizr's fast gates (a2140e5): the Stryker.NET runs of the production projects
// run side by side, each in a copy of its own with its own database lane, and the summary is merged as before; the Parity
// tests of a browser-driven port are left out unless --test-filter says otherwise; mutants a `// Stryker disable` comment
// leaves out (status Ignored) are not scored.
const LIB = 'src/Lib/Lib.csproj';
const KILLED = (line) => ({ id: String(line), mutatorName: 'Equality mutation', status: 'Killed', location: { start: { line, column: 5 }, end: { line, column: 9 } } });
const REPORTS = JSON.stringify({
  'App.csproj': { schemaVersion: '2', files: { 'Export.cs': { language: 'cs', source: '', mutants: [KILLED(5)] } } },
  'Lib.csproj': { schemaVersion: '2', files: { 'Tax.cs': { language: 'cs', source: '', mutants: [KILLED(3), { ...KILLED(3), id: '9', mutatorName: 'String mutation', status: 'Survived' }] } } },
});
/** The project of mutationProject with a second production project, src/Lib, whose Tax.cs the slice adds. */
function twoProjects() {
  const made = mutationProject({ '_specs/Export/spec.md': SPEC });
  put(made.dir, LIB, '<Project Sdk="Microsoft.NET.Sdk" />\n');
  put(made.dir, 'src/Lib/Tax.cs', 'namespace Lib;\n\npublic static class Tax { public static int Of(int n) => n == 0 ? 0 : n / 5; }\n');
  put(made.dir, 'src/Lib/bin/Debug/Lib.dll', 'built\n');
  put(made.dir, 'docs/readme.md', 'not needed by a build\n');
  return made;
}
const overlap = ([a, b]) => a.started < b.ended && b.started < a.ended;

describe('PortLessons slice 10: the mutation check\'s runs side by side (AC-47)', () => {
  after(cleanup);

  test('PortLessons AC-47: --parallel takes a whole number of runs, 1 or more', () => {
    assert.equal(parseArgs([...base, '--parallel', '2']).parallel, 2);
    assert.equal(parseArgs(base).parallel, undefined);
    for (const bad of [['--parallel', '0'], ['--parallel', 'two'], ['--parallel', '1.5'], ['--parallel']]) {
      assert.throws(() => parseArgs([...base, ...bad]), /--parallel takes a whole number of runs, 1 or more/, bad.join(' '));
    }
  });

  test('PortLessons AC-47: the runs at a time are --parallel, else one per production project up to MAX_PARALLEL when the tests read the lane and one when not, never more than the projects, never none', () => {
    assert.equal(MAX_PARALLEL, 3);
    assert.equal(lanesFor(undefined, 5, true), 3);
    assert.equal(lanesFor(undefined, 2, true), 2);
    assert.equal(lanesFor(undefined, 5, false), 1);
    assert.equal(lanesFor(1, 4, true), 1);
    assert.equal(lanesFor(4, 2, false), 2);
    assert.equal(lanesFor(undefined, 0, true), 1);
  });

  test('PortLessons AC-47: the pool runs at most n works at a time on lanes 0 to n-1 and gives the results in the jobs\' order', async () => {
    let running = 0;
    let most = 0;
    const lanes = new Set();
    const results = await pool([30, 5, 20, 1, 10], 2, async (ms, lane) => {
      running += 1;
      most = Math.max(most, running);
      lanes.add(lane);
      await new Promise((r) => setTimeout(r, ms));
      running -= 1;
      return ms * 2;
    });
    assert.deepEqual(results, [60, 10, 40, 2, 20]);
    assert.equal(most, 2);
    assert.deepEqual([...lanes].sort(), [0, 1]);
  });

  test('PortLessons AC-47 (outer test): two production projects run side by side, each in a lane copy with its own TEST_DATABASE_LANE, and the summary and the evidence are merged', () => {
    const { dir, base: b } = twoProjects();
    const r = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp', '--parallel', '2'], {}, REPORT, { FAKE_REPORTS: REPORTS, FAKE_STRYKER_MS: '1500' });
    assert.equal(r.status, 1, r.output);
    assert.match(r.output, /^mutation-check: 2 production projects, 2 runs at a time$/m);
    assert.equal(r.strykerCalls.length, 2);
    const lanesRoot = join(dir, 'artifacts/mutation/1');
    const cwds = r.strykerCalls.map((c) => c.cwd).sort();
    assert.ok(cwds.every((c) => c.startsWith(join(lanesRoot, 'lane-'))), `a run worked outside its lane copy: ${cwds.join(', ')}`);
    assert.deepEqual(r.strykerCalls.map((c) => c.lane).sort(), ['mutation1', 'mutation2']);
    assert.ok(overlap(r.strykerCalls), 'the two runs did not run at the same time');
    for (const c of r.strykerCalls) assert.ok(c.testProjectsFound.every(Boolean), `a lane copy lacks a test project: ${c.cwd}`);
    for (const lane of ['lane-1', 'lane-2']) {
      assert.ok(existsSync(join(lanesRoot, lane, 'src/Lib/Tax.cs')) && existsSync(join(lanesRoot, lane, UNIT)), `${lane} lacks the code`);
      assert.ok(!existsSync(join(lanesRoot, lane, 'src/Lib/bin')), `${lane} holds build output`);
      assert.ok(!existsSync(join(lanesRoot, lane, 'docs')), `${lane} holds a folder no build needs`);
      assert.ok(!existsSync(join(lanesRoot, lane, '.git')), `${lane} holds the history`);
    }
    assert.match(r.stdout, /^mutation: score 66\.7% \(killed 2, survived 1, no coverage 0, timeout 0\)$/m, r.stdout);
    assert.match(r.stdout, /^ {2}src\/Lib\/Tax\.cs:3 String mutation \(survived\)$/m, r.stdout);
    const evidence = readFileSync(join(dir, '_specs/Export/mutation-1.md'), 'utf8');
    assert.match(evidence, /- `src\/App\/Export\.cs` lines/);
    assert.match(evidence, /- `src\/Lib\/Tax\.cs` \(whole file, new in the slice\)/);
    assert.match(evidence, /`src\/Lib\/Tax\.cs:3 String mutation` \| survived/);
  });

  test('PortLessons AC-47: without --parallel, two runs at a time only when a test project reads TEST_DATABASE_LANE; otherwise one, saying why', () => {
    const { dir, base: b } = twoProjects();
    const unaware = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp'], {}, REPORT, { FAKE_REPORTS: REPORTS });
    assert.equal(unaware.status, 1, unaware.output);
    assert.match(unaware.output, /^mutation-check: 2 production projects, 1 run at a time$/m, unaware.output);
    assert.match(unaware.output, /^mutation-check: no test project reads TEST_DATABASE_LANE, so its databases are shared: one run at a time \(pass --parallel <n> to run more\)$/m);
    put(dir, 'tests/App.Integration.Tests/ApiFixture.cs', 'private const string LaneVariable = "TEST_DATABASE_LANE";\n');
    const aware = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp'], {}, REPORT, { FAKE_REPORTS: REPORTS });
    assert.match(aware.output, /^mutation-check: 2 production projects, 2 runs at a time$/m, aware.output);
    assert.doesNotMatch(aware.output, /no test project reads TEST_DATABASE_LANE/);
  });

  test('PortLessons AC-47: with --parallel 1 two projects run one after the other in the project itself, with no lane', () => {
    const { dir, base: b } = twoProjects();
    const one = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp', '--parallel', '1'], {}, REPORT, { FAKE_REPORTS: REPORTS, FAKE_STRYKER_MS: '300' });
    assert.match(one.output, /^mutation-check: 2 production projects, 1 run at a time$/m, one.output);
    assert.deepEqual(one.strykerCalls.map((c) => c.cwd).sort(), [join(dir, 'src/App'), join(dir, 'src/Lib')]);
    assert.deepEqual(one.strykerCalls.map((c) => c.lane), [null, null]);
    assert.ok(!overlap(one.strykerCalls), 'two runs overlapped with --parallel 1');
    assert.ok(!existsSync(join(dir, 'artifacts/mutation/1/lane-1')), 'a lane copy was made for one run at a time');
    assert.match(one.stdout, /^mutation: score 66\.7% \(killed 2, survived 1, no coverage 0, timeout 0\)$/m, one.stdout);
  });

  test('PortLessons AC-47: one production project runs in the project itself, as before, with no lane and no copy', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    const r = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp']);
    assert.equal(r.status, 0, r.output);
    assert.equal(r.strykerCalls[0].cwd, join(dir, 'src/App'));
    assert.equal(r.strykerCalls[0].lane, null);
    assert.ok(!existsSync(join(dir, 'artifacts/mutation/1/lane-1')));
  });

  test('PortLessons AC-47: the scaffold\'s ApiFixture ends its database\'s name with the lane TEST_DATABASE_LANE names, letters and digits only, and with nothing without one', () => {
    const fixture = readFileSync(join(KIT, 'packs/dotnet-scaffold/templates/dotnet-scaffold/ApiFixture.cs.txt'), 'utf8');
    assert.match(fixture, /private const string LaneVariable = "TEST_DATABASE_LANE";/);
    const name = /private static readonly string s_databaseName =\s*([^;]+);/.exec(fixture)?.[1] ?? '';
    assert.match(name, /\$"<Solution>_Test_\{Clean\(typeof\(TTestClass\)\.Name\)\}\{\(Environment\.GetEnvironmentVariable\(LaneVariable\) is \{ Length: > 0 \} lane \? \$"_\{Clean\(lane\)\}" : string\.Empty\)\}"/, name);
    assert.match(fixture, /private static string Clean\(string name\) => new\(name\.Where\(c => char\.IsLetterOrDigit\(c\) \|\| c == '_'\)\.ToArray\(\)\);/);
    assert.match(fixture.split(/\r?\n/).slice(0, 12).join('\n'), /TEST_DATABASE_LANE/, 'the header does not name the lane');
  });

  test('PortLessons AC-47: a failed run of either lane is exit 4 naming its project', () => {
    const { dir, base: b } = twoProjects();
    const reports = JSON.parse(REPORTS);
    delete reports['Lib.csproj'];
    const r = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp', '--parallel', '2'], {}, REPORT, { FAKE_REPORTS: JSON.stringify(reports), FAKE_REPORT: join(dir, 'missing.json') });
    assert.equal(r.status, 4, r.output);
    assert.match(r.output, /Stryker\.NET failed for Lib\.csproj/);
  });
});

describe('PortLessons slice 10: the Parity tests left out, and mutants a disable comment leaves out (AC-48)', () => {
  after(cleanup);
  const filterOf = (dir, args) => (args.includes('--config-file') ? JSON.parse(readFileSync(join(dir, 'src/App', args[args.indexOf('--config-file') + 1]), 'utf8'))['stryker-config']['test-case-filter'] : null);

  test('PortLessons AC-48: with a Parity folder in a test project and no --test-filter, the Parity tests are left out and the check says so; a --test-filter given replaces it', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    put(dir, 'tests/App.Integration.Tests/Parity/HomeParityTests.cs', 'namespace App.Integration.Tests.Parity;\n');
    assert.equal(PARITY_EXCLUDED, 'FullyQualifiedName!~Parity');
    const left = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp']);
    assert.equal(left.status, 0, left.output);
    assert.equal(filterOf(dir, left.stryker[0]), 'FullyQualifiedName!~Parity');
    assert.match(left.output, /mutation-check: the Parity tests are left out \(--test-filter FullyQualifiedName!~Parity; pass --test-filter to choose\)/);
    const chosen = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp', '--test-filter', 'FullyQualifiedName~ExportTests']);
    assert.equal(filterOf(dir, chosen.stryker[0]), 'FullyQualifiedName~ExportTests');
    assert.doesNotMatch(chosen.output, /Parity tests are left out/);
  });

  test('PortLessons AC-48: without a Parity folder no filter is added', () => {
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    const r = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp']);
    assert.ok(!r.stryker[0].includes('--config-file'));
    assert.doesNotMatch(r.output, /Parity tests are left out/);
  });

  test('PortLessons AC-48: a mutant a `// Stryker disable` comment leaves out (status Ignored) is neither scored nor listed', () => {
    const at = (line, status) => ({ mutatorName: 'String mutation', status, location: { start: { line, column: 1 }, end: { line, column: 9 } } });
    assert.deepEqual(score([at(5, 'Killed'), at(5, 'Ignored'), at(5, 'Ignored')]), { killed: 1, survived: 0, noCoverage: 0, timeout: 0, valid: 1, value: 100 });
    const IGNORED = (dir) => JSON.stringify({ schemaVersion: '2', files: { [join(dir, 'src/App/Export.cs')]: { language: 'cs', source: '', mutants: [
      { id: '1', ...at(5, 'Killed') }, { id: '2', ...at(5, 'Ignored'), statusReason: 'Removed by comment: culture names no test can tell apart' },
    ] } } });
    const { dir, base: b } = mutationProject({ '_specs/Export/spec.md': SPEC });
    const r = run(dir, ['--slice', '1', '--base', b, '--runner', 'mtp'], {}, IGNORED);
    assert.equal(r.status, 0, r.output);
    assert.match(r.stdout, /^mutation: score 100% \(killed 1, survived 0, no coverage 0, timeout 0\)$/m);
    assert.doesNotMatch(readFileSync(join(dir, '_specs/Export/mutation-1.md'), 'utf8'), /Ignored|ignored/);
  });
});

// PortLessons slice 13 (kit 3.31.0, BR-40): --verify re-runs the check against the committed evidence: a survivor the
// evidence classifies 'equivalent' that this run kills is misclassified, and the verify is red; the evidence is not rewritten.
describe('PortLessons AC-68: mutation-check --verify reports an equivalent survivor its run kills as misclassified', () => {
  after(cleanup);
  const ITEM = '_port/items/P-011';
  const FILE = join(ITEM, 'mutation-P-011.md');

  const classified = (classification) => {
    const { dir, base: b } = mutationProject({});
    const build = run(dir, ['--slice', 'P-011', '--base', b, '--evidence', ITEM, '--runner', 'mtp'], {}, SURVIVOR);
    assert.match(readFileSync(join(dir, FILE), 'utf8'), /\| survived \| unclassified \|/, build.output);
    writeFileSync(join(dir, FILE), readFileSync(join(dir, FILE), 'utf8').replace(/\| survived \| unclassified \| *\|/, `| survived | ${classification} | no test can observe it |`));
    assert.match(readFileSync(join(dir, FILE), 'utf8'), new RegExp(`\\| survived \\| ${classification} \\|`));
    return { dir, b };
  };

  test('PortLessons AC-68: an equivalent survivor killed by the verify run is misclassified: exit 1, the evidence left as written', () => {
    const { dir, b } = classified('equivalent');
    const before = readFileSync(join(dir, FILE), 'utf8');
    const r = run(dir, ['--slice', 'P-011', '--base', b, '--evidence', ITEM, '--runner', 'mtp', '--verify'], {}, REPORT);
    assert.equal(r.status, 1, r.output);
    assert.match(r.stdout, /^misclassified: `src\/App\/Export\.cs:5 Conditional \(true\) mutation` is classified equivalent, but this run killed it$/m);
    assert.equal(readFileSync(join(dir, FILE), 'utf8'), before, 'the verify rewrote the evidence');
  });

  test('PortLessons AC-68: an accepted survivor killed, or an equivalent one that still survives, is no misclassification', () => {
    const accepted = classified('accepted');
    const r = run(accepted.dir, ['--slice', 'P-011', '--base', accepted.b, '--evidence', ITEM, '--runner', 'mtp', '--verify'], {}, REPORT);
    assert.equal(r.status, 0, r.output);
    assert.doesNotMatch(r.output, /misclassified/);
    const still = classified('equivalent');
    const s = run(still.dir, ['--slice', 'P-011', '--base', still.b, '--evidence', ITEM, '--runner', 'mtp', '--verify'], {}, SURVIVOR);
    // 3.31.0 correction: the exit code too, not only the absence of the word. The survivor still counts in the score, so
    // this run is red for its threshold (0% below 80%), never for a misclassification.
    assert.equal(s.status, 1, s.output);
    assert.match(s.output, /Mutation check red: the score is below the threshold 80%/);
    assert.doesNotMatch(s.output, /misclassified/);
  });
});
