// ScaffoldPack slice 2 (kit 3.12.0, AC-6 to AC-11, AC-13, AC-20): the script scaffold.mjs of the dotnet-scaffold pack.
// Unit tests of its pure parts; then the script as installed in a project, end to end with a fake dotnet that logs its
// calls and writes what the SDK's templates would (a project file with package versions, the sample files the layout
// does not have); every refusal of AC-9 and AC-10; and, opt-in (SCAFFOLD_REAL_DOTNET=1 with a .NET 10 SDK), the real run.
// Slice 3 (kit 3.13.0, AC-12): the sample slice, written unless --no-sample. Slice 4 (kit 3.14.0, AC-14 to AC-19): the
// sign-in by e-mail and code, written unless --no-auth.

import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { join, relative } from 'node:path';
import { after, before, describe, test } from 'node:test';
import { KIT, cleanup, install, kitCopy, project, tempDir, topLevelTypes, tree } from './helpers.mjs';
import { applySignIn, fill, missingIgnoreLines, parseArgs, planFor, sortUsings, strippedVersions, templateBody, vulnerableTransitives } from '../packs/dotnet-scaffold/scripts/scaffold.mjs';

const must = (text, terms, what) => { for (const term of terms) assert.match(text, term, `${what} does not hold ${term}`); };
const PACKS = 'azure-deploy,blazor-wasm-azure,dotnet-scaffold,dotnet-shared';
const ONE = ['--name', 'Demo', '--subsystems', 'Shop'];
const csproj = (path, name) => `${path}/${name}.csproj`;
/** The eight projects of one subsystem, Shop, of the solution Demo: the paths of Behavior. */
const PROJECTS = {
  Contracts: csproj('src/Contracts', 'Demo.Contracts'),
  Application: csproj('src/Application', 'Demo.Application'),
  Migrations: csproj('src/Migrations', 'Demo.Migrations'),
  Api: csproj('src/Host/Shop/Api', 'Demo.Host.Shop.Api'),
  Client: csproj('src/Host/Shop/Client', 'Demo.Host.Shop.Client'),
  Unit: csproj('src/Test/Unit', 'Demo.Test.Unit'),
  Integration: csproj('src/Test/Integration', 'Demo.Test.Integration'),
  Architecture: csproj('src/Test/Architecture', 'Demo.Test.Architecture'),
};
const BUILD_FILES = ['Directory.Build.props', 'Directory.Packages.props', 'global.json', '.editorconfig', '.gitignore'];

describe('Scaffold slice 2: the pure parts of scaffold.mjs', () => {
  test('Scaffold AC-9: parseArgs takes a solution name of segments joined by dots and one-segment subsystem names, and refuses every other value with BR-11\'s message', () => {
    const o = parseArgs(['plan', '--name', 'My.Shop2', '--subsystems', 'Shop,Back', '--api-only', 'Back', '--no-auth', '--no-sample', '--dir', 'out']);
    assert.equal(o.command, 'plan');
    assert.equal(o.name, 'My.Shop2');
    assert.deepEqual(o.subsystems, ['Shop', 'Back']);
    assert.deepEqual(o.apiOnly, ['Back']);
    assert.equal(o.auth, false);
    assert.equal(o.sample, false);
    assert.equal(o.dir, 'out');
    const defaults = parseArgs(['apply', ...ONE]);
    assert.equal(defaults.auth, true);
    assert.equal(defaults.sample, true);
    assert.equal(defaults.dir, null);
    for (const bad of ['', 'My Shop', 'a..b', 'a/b', 'a\\b', "a'b", 'a;b', 'a&b', 'a$(b)', '1abc', '-abc', 'a.']) {
      assert.throws(() => parseArgs(['plan', '--name', bad, '--subsystems', 'Shop']), { message: `scaffold: \`${bad}\` is not a valid name` }, `the solution name ${JSON.stringify(bad)} passed`);
    }
    assert.throws(() => parseArgs(['plan', '--name', 'Demo', '--subsystems', 'Shop.Web']), { message: 'scaffold: `Shop.Web` is not a valid name' }, 'a subsystem name with a dot passed');
    assert.throws(() => parseArgs(['plan', '--name', 'Demo', '--subsystems', 'Shop', '--api-only', 'Other']), /--api-only names a subsystem that is not in --subsystems: Other/);
    assert.throws(() => parseArgs(['build', ...ONE]), /plan or apply/);
    assert.throws(() => parseArgs(['plan', '--subsystems', 'Shop']), /--name/);
    assert.throws(() => parseArgs(['plan', '--name', 'Demo']), /--subsystems/);
  });

  test('Scaffold AC-6: planFor one subsystem lists, in order, the solution, the eight projects at the paths of Behavior, each added to the solution, the references of Behavior and no other, the packages per project', () => {
    const plan = planFor(parseArgs(['plan', ...ONE]));
    const commands = plan.commands.map((c) => c.args);
    assert.deepEqual(commands[0], ['new', 'sln', '-n', 'Demo']);
    const news = commands.filter((c) => c[0] === 'new' && c[1] !== 'sln');
    assert.deepEqual(news.map((c) => c[c.indexOf('-o') + 1]), ['src/Contracts', 'src/Application', 'src/Migrations', 'src/Host/Shop/Api', 'src/Host/Shop/Client', 'src/Test/Unit', 'src/Test/Integration', 'src/Test/Architecture']);
    assert.deepEqual(news.map((c) => c[c.indexOf('-n') + 1]), Object.values(PROJECTS).map((p) => p.split('/').pop().replace(/\.csproj$/, '')));
    assert.deepEqual(news.map((c) => c[1]), ['classlib', 'classlib', 'console', 'webapi', 'blazorwasm', 'xunit', 'xunit', 'xunit']);
    assert.ok(news[3].includes('--use-controllers'), 'the API is not on controllers');
    assert.ok(news[4].includes('--pwa') && news[4].includes('--empty'), 'the client is not the empty PWA template');
    const adds = commands.filter((c) => c[0] === 'sln' && c[1] === 'add').map((c) => c[2]);
    assert.deepEqual(adds, Object.values(PROJECTS));
    assert.ok(commands.indexOf(commands.find((c) => c[0] === 'sln')) > commands.lastIndexOf(news.at(-1)), 'a project is added to the solution before every project exists');
    const references = Object.fromEntries(commands.filter((c) => c[0] === 'add' && c[2] === 'reference').map((c) => [c[1], c.slice(3).sort()]));
    assert.deepEqual(references, {
      [PROJECTS.Application]: [PROJECTS.Contracts],
      [PROJECTS.Api]: [PROJECTS.Application, PROJECTS.Contracts].sort(),
      [PROJECTS.Client]: [PROJECTS.Contracts],
      [PROJECTS.Unit]: [PROJECTS.Application, PROJECTS.Contracts, PROJECTS.Migrations, PROJECTS.Client].sort(),
      [PROJECTS.Integration]: [PROJECTS.Application, PROJECTS.Contracts, PROJECTS.Migrations, PROJECTS.Api, PROJECTS.Client].sort(),
      [PROJECTS.Architecture]: [PROJECTS.Application, PROJECTS.Contracts, PROJECTS.Api].sort(),
    });
    const packages = {};
    for (const c of commands.filter((c) => c[0] === 'add' && c[2] === 'package')) (packages[c[1]] ??= []).push(c[3]);
    assert.deepEqual(packages[PROJECTS.Application].sort(), ['LanguageExt.Core', 'Microsoft.EntityFrameworkCore.SqlServer', 'Microsoft.Extensions.DependencyInjection.Abstractions']);
    assert.deepEqual(packages[PROJECTS.Migrations], ['dbup-sqlserver']);
    assert.deepEqual(packages[PROJECTS.Unit].sort(), ['NSubstitute', 'Shouldly']);
    assert.deepEqual(packages[PROJECTS.Integration].sort(), ['Microsoft.AspNetCore.Mvc.Testing', 'Microsoft.Data.SqlClient', 'NSubstitute', 'Shouldly', 'bunit']);
    assert.deepEqual(packages[PROJECTS.Architecture].sort(), ['Shouldly', 'TngTech.ArchUnitNET.xUnit']);
    assert.deepEqual(packages[PROJECTS.Api], ['Azure.Extensions.AspNetCore.DataProtection.Blobs'], 'with sign-in the API does not get the Data Protection keys\' package the cross-site setup needs (slice 4)');
    const withoutSignIn = {};
    for (const c of planFor(parseArgs(['plan', ...ONE, '--no-auth'])).commands.map((x) => x.args).filter((c) => c[0] === 'add' && c[2] === 'package')) (withoutSignIn[c[1]] ??= []).push(c[3]);
    assert.equal(withoutSignIn[PROJECTS.Api], undefined, 'without sign-in the API gets a package the skeleton does not need');
    const last = { new: 0, sln: 1, reference: 2, package: 3, list: 4 };
    const kinds = commands.map((c) => (c[0] === 'new' ? 'new' : c[0] === 'sln' ? 'sln' : c[0] === 'list' ? 'list' : c[2]));
    assert.deepEqual(kinds.map((k) => last[k]), [...kinds.map((k) => last[k])].sort((a, b) => a - b), 'the commands are not in the order new, sln add, reference, package, the audit');
    assert.deepEqual(commands.at(-1), ['list', 'package', '--vulnerable', '--include-transitive', '--format', 'json'], 'the audit is not the last command');
    assert.match(plan.audit, /direct reference/);
    for (const file of BUILD_FILES) assert.ok(plan.files.some((f) => f.path === file), `the plan does not write ${file}`);
    assert.ok(plan.files.some((f) => /^src\/Application\/Samples\//.test(f.path)), 'the plan does not write the sample (slice 3)');
    assert.equal(planFor(parseArgs(['plan', ...ONE, '--no-sample'])).files.filter((f) => /Sample/.test(f.path)).length, 0, 'the plan writes the sample with --no-sample');
    assert.ok(plan.files.some((f) => /^src\/Application\/Identity\//.test(f.path)), 'the plan does not write the sign-in (slice 4)');
    assert.equal(planFor(parseArgs(['plan', ...ONE, '--no-auth'])).files.filter((f) => /Identity|SignIn|Auth/.test(f.path)).length, 0, 'the plan writes the sign-in with --no-auth');
  });

  test('Scaffold AC-6: two subsystems, one without a client: two APIs, one client, the Unit project referencing no API', () => {
    const plan = planFor(parseArgs(['plan', '--name', 'Demo', '--subsystems', 'Shop,Back', '--api-only', 'Back']));
    const news = plan.commands.map((c) => c.args).filter((c) => c[0] === 'new' && c[1] !== 'sln');
    assert.deepEqual(news.filter((c) => c[1] === 'webapi').map((c) => c[c.indexOf('-o') + 1]), ['src/Host/Shop/Api', 'src/Host/Back/Api']);
    assert.deepEqual(news.filter((c) => c[1] === 'blazorwasm').map((c) => c[c.indexOf('-o') + 1]), ['src/Host/Shop/Client']);
    const unit = plan.commands.map((c) => c.args).find((c) => c[0] === 'add' && c[1] === PROJECTS.Unit && c[2] === 'reference');
    assert.ok(!unit.some((p) => /\/Api\//.test(p)), `the Unit project references an API: ${unit.join(' ')}`);
  });

  test('Scaffold AC-7: fill puts the names in every placeholder; strippedVersions moves the package versions out of a project file (BR-2)', () => {
    assert.equal(fill('namespace <Solution>.Host.<SubSystem>.Api; // <Api.Namespace>', { Solution: 'Demo', SubSystem: 'Shop', 'Api.Namespace': 'Demo.Host.Shop.Api' }), 'namespace Demo.Host.Shop.Api; // Demo.Host.Shop.Api');
    const project = '<Project Sdk="Microsoft.NET.Sdk">\n  <ItemGroup>\n    <PackageReference Include="xunit" Version="2.9.3" />\n    <PackageReference Include="coverlet.collector" Version="6.0.4" />\n  </ItemGroup>\n</Project>\n';
    const { text, versions } = strippedVersions(project);
    assert.deepEqual(versions, { xunit: '2.9.3', 'coverlet.collector': '6.0.4' });
    assert.doesNotMatch(text, /Version="/);
    assert.match(text, /<PackageReference Include="xunit" \/>/);
  });

  test('Scaffold AC-7: templateBody drops the header comment that says where a template goes; missingIgnoreLines lists the lines of BR-3 an existing .gitignore lacks', () => {
    assert.equal(templateBody('// Goes to: x. Replace: y\n// more\n\nusing System;\n', '.cs'), 'using System;\n');
    assert.equal(templateBody('# Goes to: .gitignore\n\nbin/\nobj/\n', '.gitignore'), 'bin/\nobj/\n');
    assert.equal(templateBody('<!-- Goes to: README.md -->\n\n# Specs\n', '.md'), '# Specs\n');
    assert.equal(templateBody('-- Goes to: Scripts/. Replace: nothing\n\nSELECT 1;\n', '.sql'), 'SELECT 1;\n');
    assert.deepEqual(missingIgnoreLines('bin/\nobj/\n*.user\n', 'artifacts/\nbin/\n'), ['obj/', '*.user']);
    assert.deepEqual(missingIgnoreLines('bin/\n# a comment\n\nobj/\n', 'bin/\r\nobj/\r\n'), []);
  });

  test('Scaffold AC-7: sortUsings puts the using directives in the order the format check wants once the names are filled in: System first, the rest alphabetically, then static usings, then aliases', () => {
    const text = ['// a comment', 'using Microsoft.EntityFrameworkCore;', 'using Zoo.Application.Shared.Domain;', 'using System.Text;', 'using Assembly = System.Reflection.Assembly;', 'using static ArchUnitNET.Fluent.ArchRuleDefinition;', 'using ArchUnitNET.xUnit;', 'using Demo.Contracts;', 'using System;', '', 'namespace X;', ''].join('\n');
    assert.equal(sortUsings(text), ['// a comment', 'using System;', 'using System.Text;', 'using ArchUnitNET.xUnit;', 'using Demo.Contracts;', 'using Microsoft.EntityFrameworkCore;', 'using Zoo.Application.Shared.Domain;', 'using static ArchUnitNET.Fluent.ArchRuleDefinition;', 'using Assembly = System.Reflection.Assembly;', '', 'namespace X;', ''].join('\n'));
    assert.equal(sortUsings('namespace X;\n'), 'namespace X;\n');
    assert.equal(sortUsings('using B;\nusing A;\n\nvar x = 1;\nusing var y = z;\n'), 'using A;\nusing B;\n\nvar x = 1;\nusing var y = z;\n');
  });

  test('Scaffold AC-7: vulnerableTransitives reads the audit\'s JSON after any log lines and names each vulnerable transitive package with its project, relative to the folder', () => {
    const output = 'info : X.509 certificate chain validation\n{\n  "version": 1,\n  "projects": [\n    { "path": "C:/out/src/Contracts/Demo.Contracts.csproj" },\n    { "path": "C:/out/src/Migrations/Demo.Migrations.csproj", "frameworks": [ { "framework": "net10.0", "transitivePackages": [\n      { "id": "System.Security.Cryptography.Pkcs", "resolvedVersion": "9.0.11", "vulnerabilities": [ { "severity": "High", "advisoryurl": "x" } ] },\n      { "id": "Fine.Package", "resolvedVersion": "1.0.0", "vulnerabilities": [] } ] } ] }\n  ]\n}\n';
    assert.deepEqual(vulnerableTransitives(output, 'C:\\out'), [{ project: 'src/Migrations/Demo.Migrations.csproj', id: 'System.Security.Cryptography.Pkcs' }]);
    assert.deepEqual(vulnerableTransitives('{"version":1,"projects":[]}', 'C:/out'), []);
    assert.deepEqual(vulnerableTransitives('no json', 'C:/out'), []);
  });

  test('Scaffold AC-7: applySignIn keeps the sign-in parts of a blazor-wasm-azure template with sign-in, and without it drops them and uncomments the lines marked without sign-in', () => {
    const text = ['using A;', '// <sign-in>', 'using B;', '// </sign-in>', 'class X(', '// <sign-in>', '    IStore store', '// <without sign-in>', '// ) : Y', '// </sign-in>', '    ) : Y', '{', '}', ''].join('\n');
    assert.equal(applySignIn(text, true), ['using A;', 'using B;', 'class X(', '    IStore store', '    ) : Y', '{', '}', ''].join('\n'));
    assert.equal(applySignIn(text, false), ['using A;', 'class X(', ') : Y', '    ) : Y', '{', '}', ''].join('\n'));
    assert.throws(() => applySignIn('// <sign-in>\nx\n', true), /marker/);
  });
});

// End to end: the kit's installer puts the pack and the packs it needs into a project; the script then runs there with a
// fake dotnet (SCAFFOLD_DOTNET) that logs each call as an argument list and writes what the SDK's templates would.
const FAKE_DOTNET = String.raw`import { appendFileSync, mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
const args = process.argv.slice(2);
appendFileSync(process.env.FAKE_DOTNET_LOG, JSON.stringify({ cwd: process.cwd(), args }) + '\n');
const fail = process.env.FAKE_DOTNET_FAIL;
if (fail && args.join(' ').includes(fail)) { console.log('fake dotnet: ' + fail + ' failed here'); process.exit(1); }
if (args[0] === '--version') { console.log(process.env.FAKE_DOTNET_VERSION || '10.0.100'); process.exit(0); }
if (args[0] === 'list') {
  const vulnerable = process.env.FAKE_VULNERABLE;
  const projects = vulnerable ? [{ path: process.cwd().split('\\').join('/') + '/' + vulnerable.split('|')[0], frameworks: [{ framework: 'net10.0', transitivePackages: [{ id: vulnerable.split('|')[1], resolvedVersion: '9.0.11', vulnerabilities: [{ severity: 'High', advisoryurl: 'x' }] }] }] }] : [];
  console.log('info : the audit');
  console.log(JSON.stringify({ version: 1, parameters: '--vulnerable --include-transitive', projects }, null, 2));
  process.exit(0);
}
const put = (rel, text) => { mkdirSync(join(rel, '..'), { recursive: true }); writeFileSync(rel, text); };
if (args[0] === 'new') {
  const template = args[1];
  const out = args[args.indexOf('-o') + 1];
  const name = args[args.indexOf('-n') + 1];
  if (template === 'sln') { writeFileSync(name + '.slnx', '<Solution>\n</Solution>\n'); process.exit(0); }
  const sdk = template === 'webapi' ? 'Microsoft.NET.Sdk.Web' : template === 'blazorwasm' ? 'Microsoft.NET.Sdk.BlazorWebAssembly' : 'Microsoft.NET.Sdk';
  const packages = template === 'xunit' ? '  <ItemGroup>\n    <PackageReference Include="xunit" Version="2.9.3" />\n    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />\n  </ItemGroup>\n'
    : template === 'blazorwasm' ? '  <ItemGroup>\n    <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly" Version="10.0.1" />\n  </ItemGroup>\n' : '';
  const worker = template === 'blazorwasm' ? '  <PropertyGroup>\n    <ServiceWorkerAssetsManifest>service-worker-assets.js</ServiceWorkerAssetsManifest>\n  </PropertyGroup>\n' : '';
  put(join(out, name + '.csproj'), '<Project Sdk="' + sdk + '">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n  </PropertyGroup>\n' + worker + packages + '</Project>\n');
  if (template === 'classlib') put(join(out, 'Class1.cs'), 'public class Class1 { }\n');
  if (template === 'console') put(join(out, 'Program.cs'), 'Console.WriteLine("Hello, World!");\n');
  if (template === 'xunit') put(join(out, 'UnitTest1.cs'), 'public class UnitTest1 { }\n');
  if (template === 'webapi') {
    put(join(out, 'Program.cs'), 'var app = builder.Build();\n');
    put(join(out, 'WeatherForecast.cs'), 'public record WeatherForecast;\n');
    put(join(out, 'Controllers/WeatherForecastController.cs'), 'public class WeatherForecastController { }\n');
    put(join(out, name + '.http'), '@HostAddress = http://localhost:5000\n');
    put(join(out, 'appsettings.json'), '{\n  "AllowedHosts": "*"\n}\n');
    put(join(out, 'appsettings.Development.json'), '{\n  "Logging": {\n    "LogLevel": {\n      "Default": "Information"\n    }\n  }\n}\n');
    // PortLessons BR-10: the SDK writes the launch settings with a UTF-8 byte order mark; FAKE_NO_HTTPS leaves out the https profile.
    const profiles = process.env.FAKE_NO_HTTPS ? { http: { applicationUrl: 'http://localhost:5001' } } : { http: { applicationUrl: 'http://localhost:5001' }, https: { applicationUrl: 'https://localhost:7001;http://localhost:5001' } };
    put(join(out, 'Properties/launchSettings.json'), '﻿' + JSON.stringify({ profiles }, null, 2));
  }
  if (template === 'blazorwasm') {
    put(join(out, 'Program.cs'), 'await builder.Build().RunAsync();\n');
    put(join(out, 'wwwroot/index.html'), '<html>\r\n<body>\r\n    <script src="_framework/blazor.webassembly.js"></script>\r\n    <script>navigator.serviceWorker.register(\'service-worker.js\', { updateViaCache: \'none\' });</script>\r\n</body>\r\n</html>\r\n');
    put(join(out, 'wwwroot/service-worker.js'), 'self.addEventListener(\'fetch\', () => { });\n');
    put(join(out, 'wwwroot/service-worker.published.js'), '// the SDK\'s worker\n');
    put(join(out, 'Layout/MainLayout.razor'), '﻿@inherits LayoutComponentBase\r\n\r\n@Body\r\n');
    put(join(out, 'Pages/Home.razor'), '@page "/"\r\n\r\n<h1>Hello, world!</h1>\r\n');
    put(join(out, 'Properties/launchSettings.json'), JSON.stringify({ profiles: { https: { applicationUrl: 'https://localhost:7002;http://localhost:5002' } } }, null, 2));
  }
  process.exit(0);
}
process.exit(0);
`;

const read = (dir, rel) => readFileSync(join(dir, rel), 'utf8');
const put = (dir, rel, text) => { mkdirSync(join(dir, rel, '..'), { recursive: true }); writeFileSync(join(dir, rel), text); };
/** A project with the pack and the packs it needs installed at level 1, and the fake dotnet beside it (outside the project, so the tree stays the pack's). */
function scaffoldProject(kit) {
  const dir = project();
  const run = install(kit, 'apply', dir, '--level', '1', '--packs', PACKS);
  assert.equal(run.status, 0, run.output);
  const tools = tempDir('fake-dotnet');
  put(tools, 'dotnet.mjs', FAKE_DOTNET);
  return { dir, fake: join(tools, 'dotnet.mjs'), log: join(tools, 'dotnet-log.txt') };
}
function runScaffold({ dir, fake, log }, args, env = {}) {
  writeFileSync(log, '');
  const r = spawnSync(process.execPath, [join(dir, 'scripts/scaffold.mjs'), ...args], {
    cwd: dir, encoding: 'utf8', env: { ...process.env, SCAFFOLD_DOTNET: fake, FAKE_DOTNET_LOG: log, FAKE_DOTNET_FAIL: '', FAKE_DOTNET_VERSION: '', FAKE_VULNERABLE: '', FAKE_NO_HTTPS: '', ...env },
  });
  const calls = readFileSync(log, 'utf8').split('\n').filter(Boolean).map((l) => JSON.parse(l));
  return { status: r.status, stdout: r.stdout ?? '', stderr: r.stderr ?? '', output: `${r.stdout ?? ''}${r.stderr ?? ''}`, calls };
}
const PLACEHOLDER = /<(?:Solution|SubSystem|Api\.Namespace|Client\.Namespace|Application\.Namespace|sdk-version|package-versions|cookie-name|application-name|session-days)>/;

describe('Scaffold slice 2: the installed script with a fake dotnet (AC-6, AC-7, AC-8, AC-11, AC-13)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Scaffold AC-6 (outer test): plan prints the commands and the files as JSON and writes nothing; it runs only the SDK\'s version check, whose major goes into the packages that follow the runtime', () => {
    const p = scaffoldProject(kit);
    const before = tree(p.dir);
    const r = runScaffold(p, ['plan', ...ONE], { FAKE_DOTNET_VERSION: '11.0.100' });
    assert.equal(r.status, 0, r.output);
    const plan = JSON.parse(r.stdout);
    assert.equal(plan.solution, 'Demo');
    assert.equal(plan.sdkMajor, 11);
    assert.deepEqual(plan.commands[0].args, ['new', 'sln', '-n', 'Demo']);
    assert.equal(plan.commands.filter((c) => c.args[0] === 'new').length, 9);
    assert.deepEqual(plan.commands.find((c) => c.args.includes('Microsoft.EntityFrameworkCore.SqlServer')).args.slice(-2), ['--version', '11.*']);
    assert.ok(!plan.commands.find((c) => c.args.includes('Shouldly')).args.includes('--version'), 'a package that does not follow the runtime got a version');
    assert.ok(plan.files.some((f) => f.path === 'Directory.Packages.props'));
    assert.deepEqual(tree(p.dir), before, 'plan wrote something');
    assert.deepEqual(r.calls.map((c) => c.args), [['--version']], 'plan ran more than the version check');
  });

  test('Scaffold AC-7 (outer test): apply --no-sample --no-auth runs exactly the commands plan listed, in that order, each as an argument list; the folders of BR-1 with their READMEs, the build files and .gitignore are written with every placeholder filled; the root-entries test is in the Architecture project', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const plan = JSON.parse(runScaffold(p, ['plan', ...ONE, '--no-sample', '--no-auth', '--dir', out]).stdout);
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    const commands = r.calls.filter((c) => c.args[0] !== '--version');
    assert.deepEqual(commands.map((c) => c.args), plan.commands.map((c) => c.args), 'apply ran other commands than plan listed');
    for (const c of commands) assert.equal(c.cwd.toLowerCase(), out.toLowerCase(), `a command ran outside the folder: ${c.args.join(' ')}`);
    assert.ok(r.calls.some((c) => c.args[0] === '--version'), 'the SDK version was not checked');
    for (const folder of ['_specs', '_docs', '_tools']) {
      assert.ok(existsSync(join(out, folder, 'README.md')), `${folder}/README.md was not written`);
      assert.match(read(out, `${folder}/README.md`), new RegExp(`\`${folder}/\``), `${folder}/README.md does not name its folder`);
    }
    for (const file of BUILD_FILES) {
      assert.ok(existsSync(join(out, file)), `${file} was not written`);
      assert.doesNotMatch(read(out, file), PLACEHOLDER, `${file} holds a placeholder`);
    }
    must(read(out, 'Directory.Build.props'), [/<Nullable>enable<\/Nullable>/, /<ImplicitUsings>enable<\/ImplicitUsings>/, /<AnalysisLevel>latest-recommended<\/AnalysisLevel>/, /<EnforceCodeStyleInBuild>true<\/EnforceCodeStyleInBuild>/, /<TreatWarningsAsErrors>true<\/TreatWarningsAsErrors>/], 'Directory.Build.props');
    const packages = read(out, 'Directory.Packages.props');
    must(packages, [/<ManagePackageVersionsCentrally>true<\/ManagePackageVersionsCentrally>/, /<PackageVersion Include="xunit" Version="2\.9\.3" \/>/, /<PackageVersion Include="Microsoft\.AspNetCore\.Components\.WebAssembly" Version="10\.0\.1" \/>/], 'Directory.Packages.props');
    assert.equal(JSON.parse(read(out, 'global.json')).sdk.version, '10.0.100', 'global.json does not pin the SDK the script found');
    for (const [, path] of Object.entries(PROJECTS)) assert.doesNotMatch(read(out, path), /Version="/, `${path} still holds a package version`);
    must(read(out, '.gitignore'), [/^bin\/$/m, /^obj\/$/m, /^\*\.user$/m, /^TestResults\/$/m, /^\*\.log$/m, /^__azurite_db\*__\.json$/m, /^appsettings\.\*\.local\.json$/m], '.gitignore');
    assert.ok(existsSync(join(out, 'src/Test/Architecture/RootEntriesTests.cs')), 'the root-entries test is not in the Architecture project');
    assert.ok(existsSync(join(out, 'src/Test/Architecture/ArchitectureTests.cs')), 'the architecture tests are not in the Architecture project');
    assert.ok(existsSync(join(out, 'Demo.slnx')), 'the fake solution file is missing');
    // The SDK's sample files the layout does not have are gone; what the layout keeps stays.
    for (const gone of ['src/Contracts/Class1.cs', 'src/Application/Class1.cs', 'src/Test/Unit/UnitTest1.cs', 'src/Test/Integration/UnitTest1.cs', 'src/Test/Architecture/UnitTest1.cs',
      'src/Host/Shop/Api/WeatherForecast.cs', 'src/Host/Shop/Api/Controllers/WeatherForecastController.cs', 'src/Host/Shop/Api/Demo.Host.Shop.Api.http']) {
      assert.ok(!existsSync(join(out, gone)), `${gone} was not removed`);
    }
    must(r.stdout, [/^Written:$/m, /^Prove it:$/m, /dotnet build/, /dotnet test/], 'the report');
    assert.doesNotMatch(r.stdout, /not in this version/i, 'the report still says something is not in this version (slices 3 and 4)');
    assert.match(r.stdout, /^Kept:\n {2}\(nothing\)$/m, 'something was kept in an empty folder');
  });

  test('Scaffold AC-8, AC-11, AC-13 (outer test): apply writes the registration method, the test projects\' files (the fixture, the resolve-everything test per subsystem, the script-name test), the migrations runner, program and first script, and the blazor-wasm-azure templates into the client and the API', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    const written = {
      'src/Application/ApplicationRegistration.cs': [/namespace Demo\.Application;/, /public static IServiceCollection AddApplication\(/],
            'src/Application/Shared/Domain/IClock.cs': [/namespace Demo\.Application\.Shared\.Domain;/, /interface IClock/],
      'src/Application/Shared/Domain/IUnitOfWork.cs': [/namespace Demo\.Application\.Shared\.Domain;/, /interface IUnitOfWork/],
      'src/Application/Shared/Domain/ICurrentUser.cs': [/namespace Demo\.Application\.Shared\.Domain;/, /interface ICurrentUser/],
      'src/Application/Shared/Domain/IMailSender.cs': [/namespace Demo\.Application\.Shared\.Domain;/, /interface IMailSender/],
      'src/Application/Shared/Infrastructure/DataStore.cs': [/namespace Demo\.Application\.Shared\.Infrastructure;/, /class DataStore/],
      'src/Application/Shared/Infrastructure/SystemClock.cs': [/namespace Demo\.Application\.Shared\.Infrastructure;/, /class SystemClock/],
      'src/Host/Shop/Api/Program.cs': [/namespace Demo\.Host\.Shop\.Api;/, /AddApplication\(/, /AddApiCrossSite\(\)/, /UseApiCrossSite\(\)/],
      'src/Host/Shop/Api/ApiErrorMapping.cs': [/namespace Demo\.Host\.Shop\.Api;/, /static int StatusOf\(/],
      'src/Host/Shop/Api/UnexpectedExceptionHandler.cs': [/namespace Demo\.Host\.Shop\.Api;/, /class UnexpectedExceptionHandler\(/],
      'src/Host/Shop/Api/CrossSite/ApiCrossSiteSetup.cs': [/namespace Demo\.Host\.Shop\.Api\.CrossSite;/, /AddCors/],
      'src/Host/Shop/Client/Program.cs': [/AddClient\(/],
      'src/Host/Shop/Client/ClientRegistration.cs': [/namespace Demo\.Host\.Shop\.Client;/, /public static IServiceCollection AddClient\(/],
      'src/Host/Shop/Client/ApiJsonContext.cs': [/namespace Demo\.Host\.Shop\.Client;/, /partial class ApiJsonContext : JsonSerializerContext/],
      'src/Host/Shop/Client/Shared/Services/CookieHandler.cs': [/namespace Demo\.Host\.Shop\.Client\.Shared\.Services;/, /SetBrowserRequestCredentials/],
      'src/Host/Shop/Client/wwwroot/staticwebapp.config.json': [/navigationFallback/],
      'src/Host/Shop/Client/wwwroot/service-worker.published.js': [/self\.importScripts\('\.\/service-worker-assets\.js'\);/],
      'src/Host/Shop/Client/wwwroot/index.html': [/updateViaCache: 'none'/, /controllerchange/, /<\/body>/],
      'src/Migrations/MigrationRunner.cs': [/namespace Demo\.Migrations;/, /public static class MigrationRunner/],
      'src/Migrations/Program.cs': [/namespace Demo\.Migrations;/, /MigrationRunner\.Run\(/],
      'src/Migrations/Scripts/2026120701_Initial.sql': [/^--/],
      'src/Test/Unit/MigrationScriptNameTests.cs': [/namespace Demo\.Test\.Unit;/, /BR-12/],
      'src/Test/Integration/ApiFixture.cs': [/namespace Demo\.Test\.Integration;/, /class ApiFixture<TEntryPoint, TTestClass> : WebApplicationFactory<TEntryPoint>, IAsyncLifetime/, /Demo_Test_/, /TEST_SQLSERVER/, /MigrationRunner\.Run\(/],
      'src/Test/Integration/ShopRegistrationTests.cs': [/namespace Demo\.Test\.Integration;/, /class ShopRegistrationTests\(ApiFixture<Demo\.Host\.Shop\.Api\.Program, ShopRegistrationTests> api\)/, /BR-7/],
      'src/Test/Architecture/ArchitectureTests.cs': [/namespace Demo\.Test\.Architecture;/],
      'src/Test/Architecture/RootEntriesTests.cs': [/namespace Demo\.Test\.Architecture;/],
    };
    for (const [path, terms] of Object.entries(written)) {
      assert.ok(existsSync(join(out, path)), `${path} was not written`);
      const text = read(out, path);
      must(text, terms, path);
      assert.doesNotMatch(text, PLACEHOLDER, `${path} holds a placeholder`);
      assert.doesNotMatch(text, /^(?:\/\/|--|#|<!--) Goes to: /m, `${path} starts with the template's header comment`);
    }
    const html = read(out, 'src/Host/Shop/Client/wwwroot/index.html');
    assert.equal((html.match(/serviceWorker\.register\(/g) ?? []).length, 1, 'the SDK\'s one-line registration was not replaced');
    assert.match(html, /^ {4}<script>\r\n {8}if \('serviceWorker' in navigator\) \{\r\n {12}\/\/ Reload once/m, 'the registration is not at the SDK line\'s indent with the file\'s line ends');
    assert.doesNotMatch(html, /\n\r?\n\r?\n|(?<!\r)\n/, 'the registration doubled the line breaks or mixed the line ends');
    // Without sign-in the cross-site setup has no authentication, session token or Data Protection; CORS, the origin check and health stay.
    const api = read(out, 'src/Host/Shop/Api/CrossSite/ApiCrossSiteSetup.cs');
    assert.doesNotMatch(api, /AddAuthentication|SessionTokens|ISessionTokenValidator|AddDataProtection|<sign-in>|<\/sign-in>|<without sign-in>/, 'ApiCrossSiteSetup holds a sign-in part without sign-in');
    must(api, [/AddCors/, /UseCors\(CorsPolicy\)/, /Status403Forbidden/, /MapHealthChecks\("\/health"/], 'ApiCrossSiteSetup without sign-in');
    const handler = read(out, 'src/Host/Shop/Client/Shared/Services/CookieHandler.cs');
    assert.doesNotMatch(handler, /ISessionTokenStore|Bearer|<sign-in>/, 'CookieHandler holds the bearer value without sign-in');
    must(handler, [/public sealed class CookieHandler : DelegatingHandler/, /SetBrowserRequestMode\(BrowserRequestMode\.Cors\)/], 'CookieHandler without sign-in');
    // The migrations project embeds its scripts; the client keeps the service worker items; the API's development settings name the database and the client's origin.
    must(read(out, PROJECTS.Migrations), [/<EmbeddedResource Include="Scripts\\\*\*\\\*\.sql" \/>/], 'the migrations project');
    must(read(out, PROJECTS.Client), [/ServiceWorkerAssetsManifest/], 'the client project');
    const settings = JSON.parse(read(out, 'src/Host/Shop/Api/appsettings.Development.json'));
    assert.match(settings.ConnectionStrings.Database, /^Server=\.;Database=Demo;/);
    assert.deepEqual(settings.AllowedOrigins, ['https://localhost:7002']);
    assert.deepEqual(JSON.parse(read(out, 'src/Host/Shop/Client/wwwroot/appsettings.Development.json')), { Api: { BaseAddress: 'https://localhost:7001' } });
    // The packages per project are the commands (the fake does not write them): xUnit from the SDK, Shouldly and NSubstitute in every test project, bUnit in Integration.
    const packages = (csproj) => r.calls.filter((c) => c.args[0] === 'add' && c.args[1] === csproj && c.args[2] === 'package').map((c) => c.args[3]);
    assert.deepEqual(packages(PROJECTS.Unit).sort(), ['NSubstitute', 'Shouldly']);
    assert.ok(packages(PROJECTS.Integration).includes('bunit'));
    assert.ok(!r.calls.some((c) => c.args[0] === 'add' && c.args[1] === PROJECTS.Unit && c.args[2] === 'reference' && c.args.some((a) => /\/Api\//.test(a))), 'the Unit project references the API');
  });

  test('Scaffold AC-14 (this slice): with two subsystems, one api-only, each API gets its program, error mapping and cross-site setup, the one client its files, and the Integration project a fixture and a registration test per subsystem', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', '--name', 'Demo', '--subsystems', 'Shop,Back', '--api-only', 'Back', '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    for (const s of ['Shop', 'Back']) {
      for (const file of ['Program.cs', 'ApiErrorMapping.cs', 'CrossSite/ApiCrossSiteSetup.cs']) assert.ok(existsSync(join(out, `src/Host/${s}/Api/${file}`)), `${s}: ${file} missing`);
      assert.ok(existsSync(join(out, `src/Test/Integration/${s}RegistrationTests.cs`)), `${s}: the registration test is missing`);
    }
    assert.ok(existsSync(join(out, 'src/Test/Integration/ApiFixture.cs')), 'the one fixture is missing');
    assert.ok(existsSync(join(out, 'src/Host/Shop/Client/ClientRegistration.cs')));
    assert.ok(!existsSync(join(out, 'src/Host/Back/Client')), 'the api-only subsystem got a client');
    assert.match(read(out, 'src/Test/Integration/BackRegistrationTests.cs'), /ApiFixture<Demo\.Host\.Back\.Api\.Program, BackRegistrationTests>/);
  });

  test('Scaffold AC-7: a vulnerable transitive package the audit reports gets a direct reference to its current version, after the plan\'s commands, and the report says so', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out], { FAKE_VULNERABLE: `${PROJECTS.Migrations}|System.Security.Cryptography.Pkcs` });
    assert.equal(r.status, 0, r.output);
    const commands = r.calls.filter((c) => c.args[0] !== '--version').map((c) => c.args);
    assert.deepEqual(commands.at(-1), ['add', PROJECTS.Migrations, 'package', 'System.Security.Cryptography.Pkcs', '--version', '10.*']);
    assert.deepEqual(commands.at(-2), ['list', 'package', '--vulnerable', '--include-transitive', '--format', 'json']);
    assert.match(r.stdout, /^Audit: a direct reference to the current version added for System\.Security\.Cryptography\.Pkcs \(src\/Migrations\/Demo\.Migrations\.csproj\)$/m);
    const none = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', tempDir('scaffold-out')]);
    assert.match(none.stdout, /^Audit: no vulnerable package reported$/m);
  });

  test('Scaffold AC-7: the edge cases: a kept README.md and .gitignore are listed as kept with the missing ignore lines; a file of the SDK the script does not know is listed as not expected', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    put(out, 'README.md', '# Demo\n');
    put(out, '.gitignore', 'bin/\nobj/\n');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    assert.equal(read(out, 'README.md'), '# Demo\n', 'README.md was overwritten');
    assert.equal(read(out, '.gitignore'), 'bin/\nobj/\n', '.gitignore was overwritten');
    const kept = r.stdout.slice(r.stdout.indexOf('Kept:'), r.stdout.indexOf('Not expected:'));
    must(kept, [/^ {2}README\.md$/m, /^ {2}\.gitignore \(lines of BR-3 missing: [^\n]*\*\.user[^\n]*\)$/m], 'the kept list');
    assert.doesNotMatch(kept, /bin\//, 'a line the .gitignore has is listed as missing');
  });
});

// PortLessons slice 3 (kit 3.19.0, AC-7 to AC-9, AC-11): the scaffold's local pair, the client's Program.Main, the .gitignore.
describe('PortLessons slice 3: the scaffold\'s local pair, Program.Main and the .gitignore, with a fake dotnet (AC-7, AC-8, AC-9, AC-11)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);
  const CLIENT_SETTINGS = ['src/Host/Shop/Client/wwwroot/appsettings.Development.json', 'src/Host/Shop/Client/wwwroot/appsettings.json'];
  const section = (stdout, name) => {
    const start = stdout.indexOf(`${name}:\n`);
    if (start < 0) return '';
    const rest = stdout.slice(start + name.length + 2);
    const end = rest.search(/^\S/m);
    return end < 0 ? rest : rest.slice(0, end);
  };

  test('PortLessons AC-7 (outer test): the API\'s launch settings start with a byte order mark; both client settings files name the API\'s https address under Api:BaseAddress, and the API\'s AllowedOrigins the client\'s https origin', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    assert.equal(read(out, 'src/Host/Shop/Api/Properties/launchSettings.json').charCodeAt(0), 0xfeff, 'the fake did not write a byte order mark');
    for (const rel of CLIENT_SETTINGS) {
      assert.ok(existsSync(join(out, rel)), `${rel} was not written`);
      assert.deepEqual(JSON.parse(read(out, rel)), { Api: { BaseAddress: 'https://localhost:7001' } }, rel);
    }
    assert.deepEqual(JSON.parse(read(out, 'src/Host/Shop/Api/appsettings.Development.json')).AllowedOrigins, ['https://localhost:7002']);
    assert.doesNotMatch(r.stdout, /^Not found:$/m, 'the report names an address as not found though both were found');
  });

  test('PortLessons AC-8: an existing client wwwroot/appsettings.json is kept and listed as kept', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    put(out, CLIENT_SETTINGS[1], '{ "Mine": true }\n');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    assert.equal(read(out, CLIENT_SETTINGS[1]), '{ "Mine": true }\n', 'the existing appsettings.json was overwritten');
    assert.match(section(r.stdout, 'Kept'), /^ {2}src\/Host\/Shop\/Client\/wwwroot\/appsettings\.json$/m, 'the existing appsettings.json is not listed as kept');
    assert.deepEqual(JSON.parse(read(out, CLIENT_SETTINGS[0])), { Api: { BaseAddress: 'https://localhost:7001' } }, 'the Development file was not written beside the kept one');
  });

  test('PortLessons AC-8: launch settings without an https profile: the client gets the fallback, and the report names the API\'s https address as not found', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out], { FAKE_NO_HTTPS: '1' });
    assert.equal(r.status, 0, r.output);
    for (const rel of CLIENT_SETTINGS) {
      assert.ok(existsSync(join(out, rel)), `${rel} was not written`);
      assert.deepEqual(JSON.parse(read(out, rel)), { Api: { BaseAddress: 'https://localhost:5001' } }, rel);
    }
    assert.match(section(r.stdout, 'Not found'), /^ {2}src\/Host\/Shop\/Api\/Properties\/launchSettings\.json: no https address in an https profile; the client's settings name https:\/\/localhost:5001$/m, r.stdout);
  });

  test('PortLessons AC-9: the client\'s Program.cs declares public static class Program with public static async Task Main(string[] args) and has no top-level statement', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    const program = read(out, 'src/Host/Shop/Client/Program.cs');
    must(program, [/^namespace Demo\.Host\.Shop\.Client;$/m, /^public static class Program$/m, /^ {4}public static async Task Main\(string\[\] args\)$/m, /builder\.Services\.AddClient\(builder\.Configuration\);/, /await builder\.Build\(\)\.RunAsync\(\);/], 'the client\'s Program.cs');
    // A top-level statement stands at the left margin: only usings, the namespace, the class and its braces may.
    for (const line of program.split('\n').filter((l) => /^\S/.test(l))) {
      assert.match(line, /^(?:using [\w.]+;|namespace [\w.]+;|public static class Program|\{|\})\s*$/, `a top-level statement in the client's Program.cs: ${line}`);
    }
  });

  test('PortLessons AC-11: the .gitignore the scaffold writes holds .playwright-mcp/; an existing one lacking it gets the line listed as missing, not added', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    assert.match(read(out, '.gitignore'), /^\.playwright-mcp\/$/m, 'the written .gitignore lacks .playwright-mcp/');
    const kept = tempDir('scaffold-out');
    put(kept, '.gitignore', 'bin/\n');
    const again = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', kept]);
    assert.equal(again.status, 0, again.output);
    assert.equal(read(kept, '.gitignore'), 'bin/\n', 'the script added lines to an existing .gitignore');
    assert.match(section(again.stdout, 'Kept'), /^ {2}\.gitignore \(lines of BR-3 missing: [^\n]*\.playwright-mcp\/[^\n]*\)$/m, again.stdout);
  });
});

describe('Scaffold slice 2: the refusals, each writing nothing (AC-9, AC-10)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  const BAD_NAMES = ['', 'My Shop', 'a..b', 'a/b', 'a\\b', "a'b", 'a;b', 'a&b', 'a$(b)', '1abc', '-abc'];
  for (const bad of BAD_NAMES) {
    test(`Scaffold AC-9 (outer test): --name ${JSON.stringify(bad)} is refused with BR-11's message, exit code 2, nothing written and nothing run`, () => {
      const p = scaffoldProject(kit);
      const before = tree(p.dir);
      const r = runScaffold(p, ['apply', '--name', bad, '--subsystems', 'Shop']);
      assert.equal(r.status, 2, r.output);
      assert.equal(r.stderr.trim(), `scaffold: \`${bad}\` is not a valid name`);
      assert.deepEqual(tree(p.dir), before, 'something was written');
      assert.deepEqual(r.calls, [], 'dotnet was run');
    });
  }

  test('Scaffold AC-9 (outer test): a subsystem name with a dot is refused the same way', () => {
    const p = scaffoldProject(kit);
    const before = tree(p.dir);
    const r = runScaffold(p, ['apply', '--name', 'Demo', '--subsystems', 'Shop.Web']);
    assert.equal(r.status, 2, r.output);
    assert.equal(r.stderr.trim(), 'scaffold: `Shop.Web` is not a valid name');
    assert.deepEqual(tree(p.dir), before);
    assert.deepEqual(r.calls, []);
  });

  test('Scaffold AC-10 (outer test): a folder with a solution file, or a project under src/, is refused and nothing is written; a second apply is refused the same way', () => {
    const p = scaffoldProject(kit);
    for (const [file, text] of [['Demo.sln', 'Microsoft Visual Studio Solution File\n'], ['src/Old/Old.csproj', '<Project />\n']]) {
      const out = tempDir('scaffold-out');
      put(out, file, text);
      const before = tree(out);
      const r = runScaffold(p, ['apply', ...ONE, '--dir', out]);
      assert.equal(r.status, 2, `${file}: ${r.output}`);
      assert.equal(r.stderr.trim(), 'scaffold: this folder already holds a solution; the script only starts one');
      assert.deepEqual(tree(out), before, `${file}: something was written`);
      assert.deepEqual(r.calls, []);
    }
    const out = tempDir('scaffold-out');
    assert.equal(runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]).status, 0);
    const again = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(again.status, 2, again.output);
    assert.match(again.stderr, /already holds a solution/);
    assert.deepEqual(again.calls, []);
  });

  test('Scaffold AC-10 (outer test): a dotnet that is missing or older than .NET 10 is refused with its message and nothing is written', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const missing = runScaffold(p, ['apply', ...ONE, '--dir', out], { SCAFFOLD_DOTNET: join(out, '..', 'no-such-dotnet-anywhere.exe') });
    assert.notEqual(missing.status, 0);
    assert.match(missing.stderr, /^scaffold: dotnet was not found[^\n]*\.NET 10 SDK or later/m);
    assert.deepEqual(tree(out), {}, 'something was written without dotnet');
    const old = runScaffold(p, ['apply', ...ONE, '--dir', out], { FAKE_DOTNET_VERSION: '8.0.404' });
    assert.notEqual(old.status, 0);
    assert.match(old.stderr, /^scaffold: dotnet 8\.0\.404 is too old[^\n]*\.NET 10 SDK or later/m);
    assert.deepEqual(tree(out), {}, 'something was written with an old dotnet');
    assert.deepEqual(old.calls.map((c) => c.args), [['--version']], 'more than the version check ran');
  });

  test('Scaffold AC-10 (outer test): a missing template folder is refused naming the pack; a missing blazor-wasm-azure template is refused when a subsystem has a client, and not for an api-only one', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    rmSync(join(p.dir, '.claude/templates/blazor-wasm-azure/CookieHandler.cs.txt'));
    const wasm = runScaffold(p, ['apply', ...ONE, '--dir', out]);
    assert.equal(wasm.status, 2, wasm.output);
    assert.match(wasm.stderr, /^scaffold: the blazor-wasm-azure pack is not installed \(no \.claude\/templates\/blazor-wasm-azure\/CookieHandler\.cs\.txt\); a subsystem with a client needs it$/m);
    assert.deepEqual(tree(out), {});
    assert.deepEqual(wasm.calls, []);
    const apiOnly = runScaffold(p, ['plan', '--name', 'Demo', '--subsystems', 'Back', '--api-only', 'Back', '--dir', out]);
    assert.equal(apiOnly.status, 0, apiOnly.output);
    rmSync(join(p.dir, '.claude/templates/dotnet-scaffold'), { recursive: true });
    const pack = runScaffold(p, ['apply', ...ONE, '--dir', out]);
    assert.equal(pack.status, 2, pack.output);
    assert.match(pack.stderr, /^scaffold: the dotnet-scaffold pack is not installed \(no \.claude\/templates\/dotnet-scaffold\/ folder\)$/m);
    assert.deepEqual(tree(out), {});
    assert.deepEqual(pack.calls, []);
  });

  test('Scaffold AC-10 (outer test): a dotnet command that fails stops the run with the command, its output and what was already written, exit code 1', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out], { FAKE_DOTNET_FAIL: 'package NSubstitute' });
    assert.equal(r.status, 1, r.output);
    must(r.stdout, [/^scaffold: dotnet add src\/Test\/Unit\/Demo\.Test\.Unit\.csproj package NSubstitute failed \(exit 1\)$/m, /fake dotnet: package NSubstitute failed here/, /^Already written:$/m, /^ {2}Directory\.Build\.props$/m], 'the failure report');
    assert.ok(!r.calls.some((c) => c.args.includes('bunit')), 'the run went on after the failure');
    assert.ok(!existsSync(join(out, 'src/Application/ApplicationRegistration.cs')), 'the templates were written after the failure');
  });

  test('Scaffold AC-10 (outer test): no file is written outside the given folder', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const before = tree(p.dir);
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    assert.deepEqual(tree(p.dir), before, 'the project folder changed');
    assert.ok(Object.keys(tree(out)).length > 20);
  });

  test('Scaffold AC-10 (outer test): without --dir the script writes into its own project, keeping the files the installer put there', () => {
    const p = scaffoldProject(kit);
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth']);
    assert.equal(r.status, 0, r.output);
    assert.ok(existsSync(join(p.dir, 'src/Application/ApplicationRegistration.cs')));
    for (const installed of ['scripts/mutation-check.mjs', 'scripts/scaffold.mjs', '.claude/rules/architecture-dotnet-solution.md', '.claude/templates/dotnet-scaffold/ApiFixture.cs.txt', '.claude/spec-driven.install.json']) {
      assert.ok(existsSync(join(p.dir, installed)), `${installed} is gone`);
    }
    assert.ok(existsSync(join(p.dir, 'Demo.slnx')));
  });
});

// ScaffoldPack slice 3 (kit 3.13.0, AC-12): the sample slice, one vertical slice from the page to the database, written by
// apply unless --no-sample: the module Samples in its four folders, its command and DTO in Contracts only, its controller,
// its migration script, the client's page with its view model and service delegate, and a test at each level.
const SAMPLE_FILES = {
  'src/Contracts/Samples/AddSampleCommand.cs': [/namespace Demo\.Contracts\.Samples;/, /record AddSampleCommand\(/],
  'src/Contracts/Samples/SampleDto.cs': [/namespace Demo\.Contracts\.Samples;/, /record SampleDto\(/],
  'src/Contracts/Samples/ISamplesApi.cs': [/namespace Demo\.Contracts\.Samples;/, /interface ISamplesApi/, /\[Post\("\/api\/samples"\)\]/],
  'src/Application/Samples/Domain/Sample.cs': [/namespace Demo\.Application\.Samples\.Domain;/, /class Sample\b/, /Either<Error, Sample> Create\(/],
  'src/Application/Samples/Domain/ISampleRepository.cs': [/namespace Demo\.Application\.Samples\.Domain;/, /interface ISampleRepository/],
  'src/Application/Samples/Handlers/AddSample/IAddSampleHandler.cs': [/namespace Demo\.Application\.Samples\.Handlers\.AddSample;/, /interface IAddSampleHandler/, /Task<Either<Error, SampleDto>> Handle\(AddSampleCommand command, CancellationToken cancellationToken\)/],
  'src/Application/Samples/Handlers/AddSample/AddSampleHandler.cs': [/namespace Demo\.Application\.Samples\.Handlers\.AddSample;/, /class AddSampleHandler\(/],
  'src/Application/Samples/Queries/GetSamples/IGetSamplesQuery.cs': [/namespace Demo\.Application\.Samples\.Queries\.GetSamples;/, /interface IGetSamplesQuery/, /Task<Either<Error, IReadOnlyList<SampleDto>>> Execute\(CancellationToken cancellationToken\)/],
  'src/Application/Samples/Queries/GetSamples/GetSamplesQuery.cs': [/namespace Demo\.Application\.Samples\.Queries\.GetSamples;/, /class GetSamplesQuery\(/],
  'src/Application/Samples/Queries/GetSampleById/IGetSampleByIdQuery.cs': [/namespace Demo\.Application\.Samples\.Queries\.GetSampleById;/, /interface IGetSampleByIdQuery/, /Task<Either<Error, SampleDto>> Execute\(Guid id, CancellationToken cancellationToken\)/],
  'src/Application/Samples/Queries/GetSampleById/GetSampleByIdQuery.cs': [/namespace Demo\.Application\.Samples\.Queries\.GetSampleById;/, /class GetSampleByIdQuery\(/, /Error\.NotFound\(/],
  'src/Application/Samples/Infrastructure/SampleConfiguration.cs': [/namespace Demo\.Application\.Samples\.Infrastructure;/, /IEntityTypeConfiguration<Sample>/],
  'src/Application/Samples/Infrastructure/SampleRepository.cs': [/namespace Demo\.Application\.Samples\.Infrastructure;/, /class SampleRepository\(DataStore store\) : ISampleRepository/],
  'src/Host/Shop/Api/Controllers/SamplesController.cs': [/namespace Demo\.Host\.Shop\.Api\.Controllers;/, /\[Route\("api\/samples"\)\]/, /class SamplesController\(IAddSampleHandler addSample, IGetSamplesQuery getSamples, IGetSampleByIdQuery getSampleById\) : ControllerBase/, /ToActionResult\(this, /, /CreatedAtAction\(nameof\(GetById\)/],
  'src/Migrations/Scripts/2026120702_Samples.sql': [/CREATE TABLE dbo\.Samples/, /Name nvarchar\(100\) NOT NULL/],
  'src/Host/Shop/Client/Samples/Pages/SamplesPage.razor': [/^@page "\/samples"/m, /ViewModel\./],
  'src/Host/Shop/Client/Samples/Pages/SamplesPage.razor.cs': [/namespace Demo\.Host\.Shop\.Client\.Samples\.Pages;/, /public partial class SamplesPage/, /ISamplesViewModel ViewModel/],
  'src/Host/Shop/Client/Samples/ISamplesViewModel.cs': [/namespace Demo\.Host\.Shop\.Client\.Samples;/, /interface ISamplesViewModel/],
  'src/Host/Shop/Client/Samples/SamplesViewModel.cs': [/namespace Demo\.Host\.Shop\.Client\.Samples;/, /class SamplesViewModel\(ISamplesServiceDelegate samples\) : ISamplesViewModel/],
  'src/Host/Shop/Client/Samples/ISamplesServiceDelegate.cs': [/namespace Demo\.Host\.Shop\.Client\.Samples;/, /interface ISamplesServiceDelegate/],
  'src/Host/Shop/Client/Samples/SamplesServiceDelegate.cs': [/namespace Demo\.Host\.Shop\.Client\.Samples;/, /class SamplesServiceDelegate\(ISamplesApi api\) : ISamplesServiceDelegate/, /ServiceCalls\.CallAsync\(/],
  'src/Test/Unit/Samples/SampleDomainTests.cs': [/namespace Demo\.Test\.Unit\.Samples;/, /class SampleDomainTests/, /\[Theory\]/],
  'src/Test/Unit/Samples/AddSampleHandlerTests.cs': [/namespace Demo\.Test\.Unit\.Samples;/, /class AddSampleHandlerTests/, /Substitute\.For<ISampleRepository>\(\)/],
  'src/Test/Integration/Samples/ShopSamplesApiTests.cs': [/namespace Demo\.Test\.Integration\.Samples;/, /class ShopSamplesApiTests\(ApiFixture<Demo\.Host\.Shop\.Api\.Program, ShopSamplesApiTests> api\)/, /HttpStatusCode\.Created/, /HttpStatusCode\.BadRequest/, /HttpStatusCode\.NotFound/, /HttpStatusCode\.InternalServerError/],
  'src/Test/Integration/Samples/ShopSamplesPageTests.cs': [/namespace Demo\.Test\.Integration\.Samples;/, /class ShopSamplesPageTests : BunitContext/, /Services\.AddClient\(/, /Render<SamplesPage>\(\)/, /Substitute\.For<ISamplesApi>\(\)/],
};
/** The sample's types in the client's JSON context (its own file since 3.32.0). */
const SAMPLE_JSON = [/\[JsonSerializable\(typeof\(SampleDto\)\)\]/, /\[JsonSerializable\(typeof\(AddSampleCommand\)\)\]/];
const SAMPLE_REGISTRATION = [/AddRefitGeneratedClient<ISamplesApi>\(ApiJsonContext\.Default\)/, /AddScoped<ISamplesServiceDelegate, SamplesServiceDelegate>\(\)/, /AddScoped<ISamplesViewModel, SamplesViewModel>\(\)/];

describe('Scaffold slice 3: the sample slice with a fake dotnet (AC-12)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Scaffold AC-12 (outer test): apply --no-auth writes the Samples module in its four folders, its command and DTO in Contracts, its controller, its script, the client\'s page, view model and service delegate, and a test at each level, each with every placeholder filled; the client\'s registration gains the Refit client, the delegate and the view model; the page\'s route is in the navigation', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const plan = JSON.parse(runScaffold(p, ['plan', ...ONE, '--no-auth', '--dir', out]).stdout);
    assert.equal(plan.sample, true);
    for (const path of Object.keys(SAMPLE_FILES)) assert.ok(plan.files.some((f) => f.path === path), `the plan does not list ${path}`);
    const r = runScaffold(p, ['apply', ...ONE, '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    assert.deepEqual(r.calls.filter((c) => c.args[0] !== '--version').map((c) => c.args), plan.commands.map((c) => c.args), 'the sample changed the commands');
    for (const [path, terms] of Object.entries(SAMPLE_FILES)) {
      assert.ok(existsSync(join(out, path)), `${path} was not written`);
      const text = read(out, path);
      must(text, terms, path);
      assert.doesNotMatch(text, PLACEHOLDER, `${path} holds a placeholder`);
      assert.doesNotMatch(text, /^(?:\/\/|--|#|<!--|@\*) Goes to: /m, `${path} starts with the template's header comment`);
      assert.doesNotMatch(text, /<\/?sample>|<\/?sign-in>|<without sign-in>/, `${path} holds a marker line`);
      assert.match(r.stdout, new RegExp(`^ {2}${path.replace(/[.*+?^${}()|[\]\\/]/g, '\\$&')}$`, 'm'), `the report does not list ${path} as written`);
    }
    // The command and the DTO live in Contracts only (BR-6): no record of theirs in Application.
    for (const path of Object.keys(SAMPLE_FILES).filter((x) => x.startsWith('src/Application/'))) assert.doesNotMatch(read(out, path), /record \w+(?:Command|Dto)\b/, `${path} defines a command or a DTO`);
    // The wiring: the registration method and the navigation.
    const registration = read(out, 'src/Host/Shop/Client/ClientRegistration.cs');
    must(registration, SAMPLE_REGISTRATION, 'ClientRegistration');
    must(read(out, 'src/Host/Shop/Client/ApiJsonContext.cs'), SAMPLE_JSON, 'ApiJsonContext');
    assert.doesNotMatch(registration, /<\/?sample>/, 'ClientRegistration holds a marker line');
    const layout = read(out, 'src/Host/Shop/Client/Layout/MainLayout.razor');
    must(layout, [/<NavLink href="samples">/, /@Body/], 'MainLayout');
    assert.ok(layout.indexOf('<NavLink href="samples">') < layout.indexOf('@Body'), 'the navigation is not before the body');
    assert.match(r.stdout, /^ {2}src\/Host\/Shop\/Client\/Layout\/MainLayout\.razor$/m, 'the report does not list the layout as written');
    // Without sign-in the controller is public (AC-14's part of this slice): no [Authorize].
    assert.doesNotMatch(read(out, 'src/Host/Shop/Api/Controllers/SamplesController.cs'), /\[Authorize\]|using Microsoft\.AspNetCore\.Authorization;/, 'the controller requires sign-in without sign-in');
    assert.doesNotMatch(r.stdout, /not in this version/i);
  });

  test('Scaffold AC-12 (outer test): apply --no-sample --no-auth writes none of the sample\'s files, the registration holds none of its lines, and the navigation is untouched', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    assert.equal(JSON.parse(runScaffold(p, ['plan', ...ONE, '--no-sample', '--dir', out]).stdout).sample, false);
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    for (const path of Object.keys(SAMPLE_FILES)) assert.ok(!existsSync(join(out, path)), `${path} was written with --no-sample`);
    assert.deepEqual(Object.keys(tree(out)).filter((path) => /Sample/i.test(path)), [], 'a sample file was written with --no-sample');
    const registration = read(out, 'src/Host/Shop/Client/ClientRegistration.cs');
    for (const term of SAMPLE_REGISTRATION) assert.doesNotMatch(registration, term, 'ClientRegistration registers the sample with --no-sample');
    for (const term of SAMPLE_JSON) assert.doesNotMatch(read(out, 'src/Host/Shop/Client/ApiJsonContext.cs'), term, 'ApiJsonContext lists the sample with --no-sample');
    assert.doesNotMatch(registration, /<\/?sample>|Samples/, 'ClientRegistration holds a marker or a sample name');
    assert.doesNotMatch(read(out, 'src/Host/Shop/Client/Layout/MainLayout.razor'), /NavLink/, 'the navigation links to the sample page with --no-sample');
  });

  test('Scaffold AC-12 (outer test): with two subsystems, one api-only, each API gets the controller and its API test, the one client the page, its files and its page test', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', '--name', 'Demo', '--subsystems', 'Shop,Back', '--api-only', 'Back', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    for (const s of ['Shop', 'Back']) {
      assert.ok(existsSync(join(out, `src/Host/${s}/Api/Controllers/SamplesController.cs`)), `${s}: the controller is missing`);
      assert.match(read(out, `src/Test/Integration/Samples/${s}SamplesApiTests.cs`), new RegExp(`class ${s}SamplesApiTests\\(ApiFixture<Demo\\.Host\\.${s}\\.Api\\.Program, ${s}SamplesApiTests> api\\)`));
    }
    assert.match(read(out, 'src/Host/Back/Api/Controllers/SamplesController.cs'), /namespace Demo\.Host\.Back\.Api\.Controllers;/);
    assert.ok(existsSync(join(out, 'src/Host/Shop/Client/Samples/Pages/SamplesPage.razor')));
    assert.ok(existsSync(join(out, 'src/Test/Integration/Samples/ShopSamplesPageTests.cs')));
    assert.ok(!existsSync(join(out, 'src/Host/Back/Client')), 'the api-only subsystem got a client');
    assert.ok(!existsSync(join(out, 'src/Test/Integration/Samples/BackSamplesPageTests.cs')), 'the api-only subsystem got a page test');
    assert.equal(Object.keys(tree(out)).filter((path) => path.endsWith('2026120702_Samples.sql')).length, 1, 'the sample script is not written once');
  });
});

// ScaffoldPack slice 4 (kit 3.14.0, AC-14 to AC-19): the sign-in by e-mail and code, written by apply unless --no-auth: the
// module Identity in its four folders, its contracts, one controller and one identity setup per API, its migration script,
// the client's sign-in page with its view model and authentication, and a test at each level. The sign-in templates as text
// (AC-15 to AC-19) are checked in pack-sources.test.mjs.
const IDENTITY_FILES = {
  'src/Contracts/Identity/IdentityContracts.cs': [/namespace Demo\.Contracts\.Identity;/, /record RequestSignInCodeCommand\(/, /record VerifySignInCodeCommand\(/, /record VerifySignInLinkCommand\(/, /record SignedInDto\(/, /record CurrentUserDto\(/, /interface IAuthApi/, /\[Post\("\/api\/auth\/request-code"\)\]/, /\[Get\("\/api\/auth\/me"\)\]/],
  'src/Application/Identity/Domain/IdentityDomain.cs': [/namespace Demo\.Application\.Identity\.Domain;/, /class SignInChallenge\b/, /class Session\b/, /class User\b/, /interface IUserRepository/, /interface ISignInChallengeRepository/, /interface ISessionRepository/, /interface IServerKey/],
  'src/Application/Identity/Handlers/RequestSignInCode/RequestSignInCodeHandler.cs': [/namespace Demo\.Application\.Identity\.Handlers\.RequestSignInCode;/, /interface IRequestSignInCodeHandler/, /Handle\(RequestSignInCodeCommand command, CancellationToken cancellationToken\)/],
  'src/Application/Identity/Handlers/VerifySignInCode/VerifySignInCodeHandler.cs': [/namespace Demo\.Application\.Identity\.Handlers\.VerifySignInCode;/, /interface IVerifySignInCodeHandler/, /Task<Either<Error, SignedInDto>> Handle\(VerifySignInCodeCommand command, CancellationToken cancellationToken\)/],
  'src/Application/Identity/Handlers/VerifySignInLink/VerifySignInLinkHandler.cs': [/namespace Demo\.Application\.Identity\.Handlers\.VerifySignInLink;/, /interface IVerifySignInLinkHandler/],
  'src/Application/Identity/Handlers/SignOut/SignOutHandler.cs': [/namespace Demo\.Application\.Identity\.Handlers\.SignOut;/, /interface ISignOutHandler/],
  'src/Application/Identity/Handlers/SignOutEverywhere/SignOutEverywhereHandler.cs': [/namespace Demo\.Application\.Identity\.Handlers\.SignOutEverywhere;/, /interface ISignOutEverywhereHandler/],
  'src/Application/Identity/Queries/GetCurrentUser/GetCurrentUserQuery.cs': [/namespace Demo\.Application\.Identity\.Queries\.GetCurrentUser;/, /interface IGetCurrentUserQuery/, /Task<Either<Error, CurrentUserDto>> Execute\(CancellationToken cancellationToken\)/],
  'src/Application/Identity/Infrastructure/IdentityInfrastructure.cs': [/namespace Demo\.Application\.Identity\.Infrastructure;/, /IEntityTypeConfiguration<User>/, /IEntityTypeConfiguration<SignInChallenge>/, /IEntityTypeConfiguration<Session>/, /class UserRepository\(DataStore store\) : IUserRepository/, /class SessionRepository\(DataStore store\) : ISessionRepository/],
  'src/Migrations/Scripts/2026120703_Identity.sql': [/CREATE TABLE dbo\.Users/, /CREATE TABLE dbo\.SignInChallenges/, /CREATE TABLE dbo\.Sessions/, /CREATE TABLE dbo\.SignInRequestEntries/],
  'src/Host/Shop/Api/Controllers/AuthController.cs': [/namespace Demo\.Host\.Shop\.Api\.Controllers;/, /\[Route\("api\/auth"\)\]/, /\[HttpPost\("request-code"\)\]/, /\[HttpPost\("verify-code"\)\]/, /\[HttpPost\("verify-link"\)\]/, /\[HttpPost\("sign-out"\)\]/, /\[HttpPost\("sign-out-everywhere"\)\]/, /\[HttpGet\("me"\)\]/, /\[AllowAnonymous\]/],
  'src/Host/Shop/Api/Identity/ApiIdentitySetup.cs': [/namespace Demo\.Host\.Shop\.Api\.Identity;/, /public static WebApplicationBuilder AddApiIdentity\(/, /public static WebApplication UseApiIdentity\(/, /SetFallbackPolicy\(/, /RequireAuthenticatedUser\(\)/, /AddRateLimiter\(/, /class SessionTokenValidator/, /: ISessionTokenValidator/, /class LogMailSender/, /"Identity:ServerKey"/],
  'src/Host/Shop/Client/Identity/Pages/SignInPage.razor': [/^@page "\/sign-in"/m, /ViewModel\./],
  'src/Host/Shop/Client/Identity/Pages/SignInPage.razor.cs': [/namespace Demo\.Host\.Shop\.Client\.Identity\.Pages;/, /public partial class SignInPage/, /ISignInViewModel ViewModel/],
  'src/Host/Shop/Client/Identity/SignInViewModel.cs': [/namespace Demo\.Host\.Shop\.Client\.Identity;/, /interface ISignInViewModel/, /class SignInViewModel\(/],
  'src/Host/Shop/Client/Identity/ClientAuthentication.cs': [/namespace Demo\.Host\.Shop\.Client\.Identity;/, /class ApiAuthenticationStateProvider\(/, /: AuthenticationStateProvider/, /interface IClientSession : ISessionTokenStore/, /class BrowserSession\(IJSRuntime js, TimeProvider clock\) : IClientSession/, /interface IAuthServiceDelegate/, /class AuthServiceDelegate\(IAuthApi api\) : IAuthServiceDelegate/],
  'src/Host/Shop/Client/Identity/RedirectToSignIn.razor': [/NavigateTo\(/, /sign-in\?returnUrl=/],
  'src/Host/Shop/Client/App.razor': [/<AuthorizeRouteView /, /<RedirectToSignIn \/>/],
  'src/Host/Shop/Api/CrossSite/SessionTokens.cs': [/static class SessionTokens/],
  'src/Host/Shop/Api/CrossSite/ISessionTokenValidator.cs': [/interface ISessionTokenValidator/],
  'src/Host/Shop/Api/CrossSite/SessionTokenAuthenticationHandler.cs': [/class SessionTokenAuthenticationHandler\(/],
  'src/Host/Shop/Client/Shared/Services/ISessionTokenStore.cs': [/interface ISessionTokenStore/],
  'src/Host/Shop/Client/Shared/Services/ServiceResult.cs': [/namespace Demo\.Host\.Shop\.Client\.Shared\.Services;/, /record ServiceResult<T>/],
  'src/Test/Unit/Identity/IdentityDomainTests.cs': [/namespace Demo\.Test\.Unit\.Identity;/, /class IdentityDomainTests/, /SignInChallenge\.Create\(/, /Session\.Create\(/],
  'src/Test/Integration/Identity/ShopSignInApiTests.cs': [/namespace Demo\.Test\.Integration\.Identity;/, /class ShopSignInApiTests\(ApiFixture<Demo\.Host\.Shop\.Api\.Program, ShopSignInApiTests> api\)/, /\[Trait\("AC", "AC-16"\)\]/, /\[Trait\("AC", "AC-17"\)\]/, /\[Trait\("AC", "AC-18"\)\]/, /HttpStatusCode\.TooManyRequests/, /HttpStatusCode\.Unauthorized/],
  'src/Test/Integration/Identity/ShopSignInPageTests.cs': [/namespace Demo\.Test\.Integration\.Identity;/, /class ShopSignInPageTests : BunitContext/, /Services\.AddClient\(/, /Render<SignInPage>\(\)/, /Substitute\.For<IAuthApi>\(\)/, /Substitute\.For<IClientSession>\(\)/],
};
/** What the sign-in adds to the files the skeleton and the sample write already. */
const IDENTITY_WIRING = {
  'src/Host/Shop/Api/Program.cs': [/using Demo\.Host\.Shop\.Api\.Identity;/, /builder\.AddApiIdentity\(\);/, /app\.UseApiIdentity\(\);/],
  'src/Host/Shop/Api/CrossSite/ApiCrossSiteSetup.cs': [/AddAuthentication\(/, /SessionTokenAuthenticationHandler/],
  'src/Host/Shop/Api/Controllers/SamplesController.cs': [/^\[Authorize\]$/m, /using Microsoft\.AspNetCore\.Authorization;/],
  'src/Host/Shop/Client/ClientRegistration.cs': [/AddAuthorizationCore\(\)/, /AddCascadingAuthenticationState\(\)/, /AddScoped<IClientSession, BrowserSession>\(\)/, /AddScoped<ISessionTokenStore>\(/, /AddScoped<AuthenticationStateProvider>\(/, /AddRefitGeneratedClient<IAuthApi>\(ApiJsonContext\.Default\)/, /AddScoped<IAuthServiceDelegate, AuthServiceDelegate>\(\)/, /AddScoped<ISignInViewModel, SignInViewModel>\(\)/,],
  'src/Host/Shop/Client/ApiJsonContext.cs': [/\[JsonSerializable\(typeof\(SignedInDto\)\)\]/, /\[JsonSerializable\(typeof\(CurrentUserDto\)\)\]/],
  'src/Host/Shop/Client/Shared/Services/CookieHandler.cs': [/ISessionTokenStore/, /AuthenticationHeaderValue\("Bearer"/],
  'src/Host/Shop/Client/Samples/Pages/SamplesPage.razor': [/^@attribute \[Microsoft\.AspNetCore\.Authorization\.Authorize\]$/m],
  'src/Host/Shop/Client/Layout/MainLayout.razor': [/<NavLink href="sign-in">/],
};

describe('Scaffold slice 4: the sign-in with a fake dotnet (AC-14)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('Scaffold AC-14 (outer test): apply writes the Identity module in its four folders, its contracts, its controller and identity setup, its script, the client\'s sign-in page, view model and authentication, and a test at each level, each with every placeholder filled; it sets the fallback policy, requires sign-in on the sample, wires the client, and prints the server key setting for user secrets', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const plan = JSON.parse(runScaffold(p, ['plan', ...ONE, '--dir', out]).stdout);
    assert.equal(plan.signIn, true);
    assert.equal(plan.notInThisVersion, undefined, 'the plan still says something is not in this version');
    for (const path of Object.keys(IDENTITY_FILES)) assert.ok(plan.files.some((f) => f.path === path), `the plan does not list ${path}`);
    assert.ok(plan.commands.some((c) => c.args[0] === 'add' && c.args[1] === PROJECTS.Client && c.args[2] === 'package' && c.args[3] === 'Microsoft.AspNetCore.Components.Authorization'), 'the client does not get the authorization package');
    assert.ok(plan.commands.some((c) => c.args[0] === 'add' && c.args[1] === PROJECTS.Api && c.args[2] === 'package' && c.args[3] === 'Azure.Extensions.AspNetCore.DataProtection.Blobs'), 'the API does not get the Data Protection keys\' package');
    const r = runScaffold(p, ['apply', ...ONE, '--dir', out]);
    assert.equal(r.status, 0, r.output);
    assert.deepEqual(r.calls.filter((c) => c.args[0] !== '--version').map((c) => c.args), plan.commands.map((c) => c.args), 'the sign-in changed the commands');
    for (const [path, terms] of [...Object.entries(IDENTITY_FILES), ...Object.entries(IDENTITY_WIRING)]) {
      assert.ok(existsSync(join(out, path)), `${path} was not written`);
      const text = read(out, path);
      must(text, terms, path);
      assert.doesNotMatch(text, PLACEHOLDER, `${path} holds a placeholder`);
      assert.doesNotMatch(text, /^(?:\/\/|--|#|<!--|@\*) Goes to: /m, `${path} starts with the template's header comment`);
      assert.doesNotMatch(text, /<\/?sample>|<\/?sign-in>|<without sign-in>/, `${path} holds a marker line`);
    }
    for (const path of Object.keys(IDENTITY_FILES)) assert.match(r.stdout, new RegExp(`^ {2}${path.replace(/[.*+?^${}()|[\]\\/]/g, '\\$&')}$`, 'm'), `the report does not list ${path} as written`);
    // The commands and DTOs live in Contracts only (BR-6).
    for (const path of Object.keys(IDENTITY_FILES).filter((x) => x.startsWith('src/Application/'))) assert.doesNotMatch(read(out, path), /record \w+(?:Command|Dto)\b/, `${path} defines a command or a DTO`);
    // The report says which setting holds the server key and how the developer sets it with user secrets, and writes no value.
    must(r.stdout, [/^Sign-in:/m, /Identity:ServerKey/, /dotnet user-secrets init --project src\/Host\/Shop\/Api/, /dotnet user-secrets set "Identity:ServerKey"/], 'the report');
    assert.doesNotMatch(r.stdout, /not in this version/i);
    const layout = read(out, 'src/Host/Shop/Client/Layout/MainLayout.razor');
    must(layout, [/<NavLink href="samples">/, /<NavLink href="sign-in">/], 'MainLayout');
    assert.ok(layout.indexOf('<NavLink href="sign-in">') < layout.indexOf('@Body'), 'the navigation is not before the body');
  });

  test('Scaffold AC-14 (outer test): apply --no-auth writes none of the sign-in\'s files, leaves the sample\'s endpoints and page public, the programs without the identity setup, the registration without its lines, and adds no authorization package', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const plan = JSON.parse(runScaffold(p, ['plan', ...ONE, '--no-auth', '--dir', out]).stdout);
    assert.equal(plan.signIn, false);
    assert.ok(!plan.commands.some((c) => c.args.includes('Microsoft.AspNetCore.Components.Authorization') || c.args.includes('Azure.Extensions.AspNetCore.DataProtection.Blobs')), 'a sign-in package is added without sign-in');
    const r = runScaffold(p, ['apply', ...ONE, '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    for (const path of Object.keys(IDENTITY_FILES).filter((x) => !x.endsWith('ServiceResult.cs'))) assert.ok(!existsSync(join(out, path)), `${path} was written with --no-auth`);
    assert.deepEqual(Object.keys(tree(out)).filter((path) => /Identity|SignIn|AuthController/.test(path)), [], 'a sign-in file was written with --no-auth');
    for (const [path, terms] of Object.entries(IDENTITY_WIRING)) {
      const text = read(out, path);
      for (const term of terms) assert.doesNotMatch(text, term, `${path} holds a sign-in part with --no-auth: ${term}`);
      assert.doesNotMatch(text, /<\/?sign-in>|<without sign-in>/, `${path} holds a marker line`);
    }
    must(read(out, 'src/Host/Shop/Client/Layout/MainLayout.razor'), [/<NavLink href="samples">/], 'MainLayout without sign-in');
    assert.doesNotMatch(r.stdout, /^Sign-in:|user-secrets/m, 'the report names the server key without sign-in');
  });

  test('Scaffold AC-14 (outer test): with two subsystems, one api-only, each API gets the controller, the identity setup and its sign-in API test, the one client the page and its page test, and the script and the module are written once', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', '--name', 'Demo', '--subsystems', 'Shop,Back', '--api-only', 'Back', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    for (const s of ['Shop', 'Back']) {
      assert.ok(existsSync(join(out, `src/Host/${s}/Api/Controllers/AuthController.cs`)), `${s}: the controller is missing`);
      assert.ok(existsSync(join(out, `src/Host/${s}/Api/Identity/ApiIdentitySetup.cs`)), `${s}: the identity setup is missing`);
      must(read(out, `src/Host/${s}/Api/Program.cs`), [/AddApiIdentity\(\)/, /UseApiIdentity\(\)/], `${s}: Program`);
      assert.match(read(out, `src/Test/Integration/Identity/${s}SignInApiTests.cs`), new RegExp(`class ${s}SignInApiTests\\(ApiFixture<Demo\\.Host\\.${s}\\.Api\\.Program, ${s}SignInApiTests> api\\)`));
    }
    assert.match(read(out, 'src/Host/Back/Api/Controllers/AuthController.cs'), /namespace Demo\.Host\.Back\.Api\.Controllers;/);
    assert.ok(existsSync(join(out, 'src/Host/Shop/Client/Identity/Pages/SignInPage.razor')));
    assert.ok(existsSync(join(out, 'src/Test/Integration/Identity/ShopSignInPageTests.cs')));
    assert.ok(!existsSync(join(out, 'src/Host/Back/Client')), 'the api-only subsystem got a client');
    assert.ok(!existsSync(join(out, 'src/Test/Integration/Identity/BackSignInPageTests.cs')), 'the api-only subsystem got a page test');
    assert.equal(Object.keys(tree(out)).filter((path) => path.endsWith('2026120703_Identity.sql')).length, 1, 'the identity script is not written once');
    assert.equal(Object.keys(tree(out)).filter((path) => path.endsWith('Identity/Domain/IdentityDomain.cs')).length, 1, 'the module is not written once');
    assert.match(r.stdout, /dotnet user-secrets init --project src\/Host\/Shop\/Api/);
    assert.match(r.stdout, /dotnet user-secrets init --project src\/Host\/Back\/Api/);
  });
});

// AC-20: the real run, where a .NET 10 SDK or later answers and the owner opts in. It restores packages from nuget.org and
// builds a solution, so it takes minutes; elsewhere it is reported as skipped with its reason. Since slice 3 the solution
// holds the sample and since slice 4 the sign-in, so the Unit tests include theirs and the page tests of the Integration
// project run too (they need no database); the API tests need the SQL Server and are the human check's.
// OneTypePerFile slice 1 (kit 3.32.0, AC-1, AC-4): BR-19's rule, read by topLevelTypes of helpers.mjs. A file holds at most one name
// (types that differ only in their type parameters share it) and is named after it (a code-behind <Component>.razor.cs after <Component>).
/** The files of a scaffolded solution that break BR-19, each with what it declares. */
function breaksOneTypePerFile(out) {
  const found = [];
  const walk = (folder) => {
    for (const entry of readdirSync(folder, { withFileTypes: true })) {
      const path = join(folder, entry.name);
      if (entry.isDirectory()) { if (entry.name !== 'obj' && entry.name !== 'bin') walk(path); continue; }
      if (!entry.name.endsWith('.cs')) continue;
      const types = topLevelTypes(readFileSync(path, 'utf8'));
      const expected = entry.name.replace(/\.razor\.cs$/, '').replace(/\.cs$/, '');
      if (types.length > 1 || (types.length === 1 && types[0] !== expected)) found.push(`${slash(relative(out, path))}: ${types.join(', ')}`);
    }
  };
  walk(join(out, 'src'));
  return found;
}
const slash = (path) => path.split('\\').join('/');

describe('OneTypePerFile slice 1: a solution scaffolded without the sign-in holds one type per file (AC-1)', () => {
  let kit;
  before(() => { kit = kitCopy(); });
  after(cleanup);

  test('the rule\'s scan counts column-0 declarations, lets a generic pair and a code-behind pass, and ignores nested types', () => {
    assert.deepEqual(topLevelTypes('namespace A;\n\npublic sealed record ServiceResult<T>(T? Value);\n\npublic static class ServiceResult\n{\n    public enum Inner { A }\n    private sealed class Nested;\n}\n'), ['ServiceResult']);
    assert.deepEqual(topLevelTypes('public interface IA\n{\n}\n\npublic sealed class B : IA\n{\n}\n'), ['IA', 'B']);
    assert.deepEqual(topLevelTypes('global using System;\n// class Fake\n'), []);
  });

  for (const [what, extra, files] of [
    ['without the sign-in and the sample', ['--no-auth', '--no-sample'], ['src/Application/Shared/Domain/IClock.cs', 'src/Application/Shared/Infrastructure/SystemClock.cs', 'src/Host/Shop/Api/UnexpectedExceptionHandler.cs', 'src/Host/Shop/Client/ApiJsonContext.cs', 'src/Host/Shop/Client/Shared/Services/ServiceCalls.cs', 'src/Test/Integration/FakeClock.cs', 'src/Test/Integration/FakeMailSender.cs']],
    ['without the sign-in, with the sample', ['--no-auth'], ['src/Contracts/Samples/SampleDto.cs', 'src/Application/Samples/Domain/ISampleRepository.cs', 'src/Application/Samples/Infrastructure/SampleRepository.cs', 'src/Application/Samples/Handlers/AddSample/IAddSampleHandler.cs', 'src/Host/Shop/Client/Samples/ISamplesViewModel.cs', 'src/Host/Shop/Client/Samples/ISamplesServiceDelegate.cs']],
  ]) {
    test(`AC-1 (outer test): apply ${what} writes every .cs of the solution with one top-level type, named after it`, () => {
      const p = scaffoldProject(kit);
      const out = tempDir('scaffold-out');
      const r = runScaffold(p, ['apply', ...ONE, ...extra, '--dir', out]);
      assert.equal(r.status, 0, r.output);
      for (const path of files) assert.ok(existsSync(join(out, path)), `${path} was not written`);
      for (const gone of ['src/Application/Shared/Domain/SharedDomain.cs', 'src/Application/Shared/Infrastructure/SharedInfrastructure.cs']) assert.ok(!existsSync(join(out, gone)), `${gone} was written`);
      assert.deepEqual(breaksOneTypePerFile(out), [], 'a written .cs file breaks BR-19');
    });
  }

  test('AC-1: two subsystems, one API only, written without the sign-in: every .cs holds one top-level type named after it, and no session-token file is written', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', '--name', 'Demo', '--subsystems', 'Shop,Back', '--api-only', 'Back', '--no-auth', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    assert.deepEqual(breaksOneTypePerFile(out), [], 'a written .cs file breaks BR-19');
    for (const s of ['Shop', 'Back']) {
      assert.ok(existsSync(join(out, `src/Host/${s}/Api/UnexpectedExceptionHandler.cs`)), `${s}: the exception handler is missing`);
      for (const type of ['SessionTokens', 'ISessionTokenValidator', 'SessionTokenAuthenticationHandler']) assert.ok(!existsSync(join(out, `src/Host/${s}/Api/CrossSite/${type}.cs`)), `${s}: ${type}.cs was written without the sign-in`);
    }
    assert.ok(!existsSync(join(out, 'src/Host/Shop/Client/Shared/Services/ISessionTokenStore.cs')), 'ISessionTokenStore.cs was written without the sign-in');
    assert.ok(!existsSync(join(out, 'src/Host/Back/Client')), 'the api-only subsystem got a client');
  });

  test('AC-1: with the sign-in the session-token files of the cross-site setup are written, one type each, in every API and client', () => {
    const p = scaffoldProject(kit);
    const out = tempDir('scaffold-out');
    const r = runScaffold(p, ['apply', ...ONE, '--no-sample', '--dir', out]);
    assert.equal(r.status, 0, r.output);
    for (const [type, pattern] of [['SessionTokens', /static class SessionTokens/], ['ISessionTokenValidator', /interface ISessionTokenValidator/], ['SessionTokenAuthenticationHandler', /class SessionTokenAuthenticationHandler\(/]]) {
      must(read(out, `src/Host/Shop/Api/CrossSite/${type}.cs`), [/namespace Demo\.Host\.Shop\.Api\.CrossSite;/, pattern], type);
    }
    must(read(out, 'src/Host/Shop/Client/Shared/Services/ISessionTokenStore.cs'), [/namespace Demo\.Host\.Shop\.Client\.Shared\.Services;/, /interface ISessionTokenStore/], 'ISessionTokenStore');
  });
});

describe('Scaffold slice 2: the real SDK (AC-20)', () => {
  after(cleanup);
  const optIn = process.env.SCAFFOLD_REAL_DOTNET === '1';
  const sdk = optIn ? spawnSync('dotnet', ['--version'], { encoding: 'utf8' }) : null;
  const version = sdk && sdk.status === 0 ? sdk.stdout.trim() : '';
  const reason = !optIn ? 'SCAFFOLD_REAL_DOTNET is not 1' : !version ? 'no dotnet answers' : Number(version.split('.')[0]) < 10 ? `dotnet ${version} is older than .NET 10` : null;

  test('Scaffold AC-20: apply with the real dotnet, with the sample (slice 3) and the sign-in (slice 4), then dotnet build without a warning and dotnet test green on the Unit and Architecture projects and on the page tests of the Integration project', { skip: reason ?? false, timeout: 900_000 }, () => {
    const kit = kitCopy();
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '1', '--packs', PACKS).status, 0);
    const out = tempDir('scaffold-real');
    const apply = spawnSync(process.execPath, [join(dir, 'scripts/scaffold.mjs'), 'apply', ...ONE, '--dir', out], { cwd: dir, encoding: 'utf8', env: { ...process.env, SCAFFOLD_DOTNET: '' } });
    assert.equal(apply.status, 0, `${apply.stdout}${apply.stderr}`);
    assert.ok(existsSync(join(out, 'src/Application/Samples/Handlers/AddSample/AddSampleHandler.cs')), 'the sample was not written');
    assert.ok(existsSync(join(out, 'src/Application/Identity/Handlers/VerifySignInCode/VerifySignInCodeHandler.cs')), 'the sign-in was not written');
    const build = spawnSync('dotnet', ['build', '--nologo', '-v', 'q'], { cwd: out, encoding: 'utf8' });
    assert.equal(build.status, 0, `${build.stdout}${build.stderr}`);
    assert.doesNotMatch(`${build.stdout}${build.stderr}`, /warning [A-Z]+\d+/, 'the build warns');
    for (const [project, filter] of [['src/Test/Unit', []], ['src/Test/Architecture', []], ['src/Test/Integration', ['--filter', 'FullyQualifiedName~SamplesPageTests|FullyQualifiedName~SignInPageTests']]]) {
      const t = spawnSync('dotnet', ['test', project, '--nologo', '-v', 'q', ...filter], { cwd: out, encoding: 'utf8' });
      assert.equal(t.status, 0, `${project}: ${t.stdout}${t.stderr}`);
      assert.doesNotMatch(`${t.stdout}${t.stderr}`, /No test matches|Passed! {2}- Failed: {5}0, Passed: {5}0/, `${project}: no test ran`);
    }
  });

  // OneTypePerFile slice 1 (AC-4): the same without the sign-in, whose files are split first; the Integration filter is the sample's page tests.
  test('OneTypePerFile AC-4: apply --no-auth with the real dotnet, then dotnet build without a warning, dotnet test green on the Unit and Architecture projects and on the sample\'s page tests, and one top-level type in every file', { skip: reason ?? false, timeout: 900_000 }, () => {
    const kit = kitCopy();
    const dir = project();
    assert.equal(install(kit, 'apply', dir, '--level', '1', '--packs', PACKS).status, 0);
    const out = tempDir('scaffold-real');
    const apply = spawnSync(process.execPath, [join(dir, 'scripts/scaffold.mjs'), 'apply', ...ONE, '--no-auth', '--dir', out], { cwd: dir, encoding: 'utf8', env: { ...process.env, SCAFFOLD_DOTNET: '' } });
    assert.equal(apply.status, 0, `${apply.stdout}${apply.stderr}`);
    assert.deepEqual(breaksOneTypePerFile(out), [], 'a written .cs file breaks BR-19');
    const build = spawnSync('dotnet', ['build', '--nologo', '-v', 'q'], { cwd: out, encoding: 'utf8' });
    assert.equal(build.status, 0, `${build.stdout}${build.stderr}`);
    assert.doesNotMatch(`${build.stdout}${build.stderr}`, /warning [A-Z]+\d+/, 'the build warns');
    for (const [project, filter] of [['src/Test/Unit', []], ['src/Test/Architecture', []], ['src/Test/Integration', ['--filter', 'FullyQualifiedName~SamplesPageTests']]]) {
      const t = spawnSync('dotnet', ['test', project, '--nologo', '-v', 'q', ...filter], { cwd: out, encoding: 'utf8' });
      assert.equal(t.status, 0, `${project}: ${t.stdout}${t.stderr}`);
      assert.doesNotMatch(`${t.stdout}${t.stderr}`, /No test matches|Passed! {2}- Failed: {5}0, Passed: {5}0/, `${project}: no test ran`);
    }
  });
});

// PortLessons slice 4, correction 3.20.1 (AC-12): the parity harness templates of porting-dotnet, filled with plain values,
// compile in an Integration test project of the scaffold's kind: the SDK's xunit template, the scaffold's build settings
// (Directory.Build.props: analyzers at latest-recommended, code style in the build, warnings as errors) and .editorconfig,
// and the Microsoft.Playwright package. Opt-in like AC-20: it restores from nuget.org.
const HARNESS_VALUES = {
  '<Solution>': 'Demo',
  '<Original.Address>': 'http://localhost:8080/',
  '<Original.Port>': '8080',
  '<Port.Address>': 'https://localhost:7001/',
  '"<Reference.Reset.Arguments>"': '"node", "_port/reference/reset.mjs", "--demo"',
  '"<Reference.Start.Arguments>"': '"node", "_port/reference/start.mjs"',
  '"<Reference.Stop.Arguments>"': '"node", "_port/reference/stop.mjs"',
  '<Original.Selector.Heading>': 'h1',
  '<Port.Selector.Heading>': 'h1',
  '<FirstPage>': 'About',
  '<FirstTest.Route>': '/Home/About',
  '<FirstTest.Text>': 'About',
  '<FirstTest.Source>': 'Views/Home/About.cshtml:3-5',
};
const fillHarness = (text) => Object.entries(HARNESS_VALUES).reduce((t, [key, value]) => t.split(key).join(value), text);

describe('PortLessons slice 4, correction 3.20.1: the parity harness templates compile with the real SDK (AC-12)', () => {
  after(cleanup);
  const optIn = process.env.SCAFFOLD_REAL_DOTNET === '1';
  const sdk = optIn ? spawnSync('dotnet', ['--version'], { encoding: 'utf8' }) : null;
  const version = sdk && sdk.status === 0 ? sdk.stdout.trim() : '';
  const reason = !optIn ? 'SCAFFOLD_REAL_DOTNET is not 1' : !version ? 'no dotnet answers' : Number(version.split('.')[0]) < 10 ? `dotnet ${version} is older than .NET 10` : null;

  test('PortLessons AC-12 (3.20.1): ParityFixture, ParitySelectors and the first parity test, filled, build without a warning in an xunit project with the scaffold\'s build settings and Microsoft.Playwright', { skip: reason ?? false, timeout: 600_000 }, () => {
    const out = tempDir('parity-real');
    const scaffoldTemplates = join(KIT, 'packs/dotnet-scaffold/templates/dotnet-scaffold');
    const harnessTemplates = join(KIT, 'packs/porting-dotnet/templates/porting-dotnet');
    writeFileSync(join(out, 'Directory.Build.props'), readFileSync(join(scaffoldTemplates, 'Directory.Build.props'), 'utf8'));
    writeFileSync(join(out, '.editorconfig'), readFileSync(join(scaffoldTemplates, 'editorconfig.txt'), 'utf8'));
    const project = 'src/Test/Integration';
    const dotnet = (...args) => spawnSync('dotnet', args, { cwd: out, encoding: 'utf8' });
    const created = dotnet('new', 'xunit', '-o', project, '-n', 'Demo.Test.Integration');
    assert.equal(created.status, 0, `${created.stdout}${created.stderr}`);
    rmSync(join(out, project, 'UnitTest1.cs'), { force: true });
    const added = dotnet('add', `${project}/Demo.Test.Integration.csproj`, 'package', 'Microsoft.Playwright');
    assert.equal(added.status, 0, `${added.stdout}${added.stderr}`);
    mkdirSync(join(out, project, 'Parity'), { recursive: true });
    for (const [template, target] of [['ParityFixture.cs.txt', 'ParityFixture.cs'], ['ParitySelectors.cs.txt', 'ParitySelectors.cs'], ['FirstParityTests.cs.txt', 'AboutParityTests.cs']]) {
      const filled = fillHarness(readFileSync(join(harnessTemplates, template), 'utf8'));
      assert.doesNotMatch(filled, /<[A-Z]\w*(\.\w+)+>/, `${template}: a placeholder is left`);
      writeFileSync(join(out, project, 'Parity', target), filled);
    }
    const build = dotnet('build', project, '--nologo', '-v', 'q');
    assert.equal(build.status, 0, `${build.stdout}${build.stderr}`);
    assert.doesNotMatch(`${build.stdout}${build.stderr}`, /warning [A-Z]+\d+/, 'the build warns');
    const format = dotnet('format', `${project}/Demo.Test.Integration.csproj`, '--verify-no-changes');
    assert.equal(format.status, 0, `${format.stdout}${format.stderr}`);
  });
});

// Unreleased (2026-12-16, the coding guideline's C-2): the scaffold's .editorconfig and Directory.Build.props make the build and
// the format check report a private field without its prefix, a static one without s_, and a constant that is not PascalCase;
// the names C-2 asks for build clean. Opt-in like AC-20.
describe('Unreleased: the naming rules of C-2 fail the build and the format check with the real SDK', () => {
  after(cleanup);
  const optIn = process.env.SCAFFOLD_REAL_DOTNET === '1';
  const sdk = optIn ? spawnSync('dotnet', ['--version'], { encoding: 'utf8' }) : null;
  const version = sdk && sdk.status === 0 ? sdk.stdout.trim() : '';
  const reason = !optIn ? 'SCAFFOLD_REAL_DOTNET is not 1' : !version ? 'no dotnet answers' : Number(version.split('.')[0]) < 10 ? `dotnet ${version} is older than .NET 10` : null;

  test('C-2: _camelCase, s_camelCase and PascalCase constants build clean; each wrong name is an IDE1006 error of the build and of dotnet format --verify-no-changes', { skip: reason ?? false, timeout: 600_000 }, () => {
    const out = tempDir('naming-real');
    const scaffoldTemplates = join(KIT, 'packs/dotnet-scaffold/templates/dotnet-scaffold');
    writeFileSync(join(out, 'Directory.Build.props'), readFileSync(join(scaffoldTemplates, 'Directory.Build.props'), 'utf8'));
    writeFileSync(join(out, '.editorconfig'), readFileSync(join(scaffoldTemplates, 'editorconfig.txt'), 'utf8'));
    const dotnet = (...args) => spawnSync('dotnet', args, { cwd: out, encoding: 'utf8' });
    const created = dotnet('new', 'classlib', '-o', 'src/Names', '-n', 'Names');
    assert.equal(created.status, 0, `${created.stdout}${created.stderr}`);
    rmSync(join(out, 'src/Names/Class1.cs'), { force: true });
    writeFileSync(join(out, 'src/Names/Counter.cs'), [
      'namespace Names;', '', 'public sealed class Counter', '{', '    public const int Step = 1;', '', '    private const int Start = 0;', '',
      '    private static readonly int[] s_seeds = [Start, Step];', '', '    private readonly List<int> _values = [];', '',
      '    public int Add(int value)', '    {', '        _values.Add(value + s_seeds.Length);', '        return _values.Count;', '    }', '}', ''].join('\n'));
    const clean = dotnet('build', 'src/Names', '--nologo', '-v', 'q');
    assert.equal(clean.status, 0, `the names C-2 asks for do not build: ${clean.stdout}${clean.stderr}`);
    assert.doesNotMatch(`${clean.stdout}${clean.stderr}`, /warning [A-Z]+\d+/, 'the build warns');
    writeFileSync(join(out, 'src/Names/Wrong.cs'), [
      'namespace Names;', '', 'public sealed class Wrong', '{', '    private const int start = 0;', '', '    private static readonly int[] Seeds = [start];', '',
      '    private readonly List<int> values = [];', '', '    public int Add(int value)', '    {', '        values.Add(value + Seeds.Length);', '        return values.Count;', '    }', '}', ''].join('\n'));
    const build = dotnet('build', 'src/Names', '--nologo', '-v', 'q');
    assert.notEqual(build.status, 0, 'the build passes with wrong names');
    const format = dotnet('format', 'src/Names/Names.csproj', '--verify-no-changes', '-v', 'q');
    assert.notEqual(format.status, 0, 'the format check passes with wrong names');
    for (const [run, text] of [['build', `${build.stdout}${build.stderr}`], ['format', `${format.stdout}${format.stderr}`]]) {
      assert.match(text, /Wrong\.cs\(5,\d+\): error IDE1006: [^\n]*start/, `${run}: the constant start is not reported`);
      assert.match(text, /Wrong\.cs\(7,\d+\): error IDE1006: [^\n]*'s_'/, `${run}: the static field Seeds is not reported`);
      assert.match(text, /Wrong\.cs\(9,\d+\): error IDE1006: [^\n]*'_'/, `${run}: the field values is not reported`);
      assert.doesNotMatch(text, /Counter\.cs\(\d+,\d+\): error/, `${run}: a name C-2 asks for is reported`);
    }
  });
});
