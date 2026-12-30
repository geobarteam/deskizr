#!/usr/bin/env node
// The solution scaffold (spec-driven kit 3.15.0, pack dotnet-scaffold): writes the skeleton of a .NET solution that holds
// the architecture of .claude/rules/architecture-dotnet-solution.md. Installed as <project>/scripts/scaffold.mjs.
//
//   node scripts/scaffold.mjs <plan|apply> --name <Solution> --subsystems <A>[,<B>] [--api-only <B>] [--no-auth] [--no-sample] [--dir <folder>]
//
// plan prints, as JSON, the commands it would run in order and the files it would write, and changes nothing.
// apply does it: the solution and the projects with dotnet new, the references and the packages with dotnet, the
// templates of .claude/templates/dotnet-scaffold/ and the five of .claude/templates/blazor-wasm-azure/ with the names
// filled in, the files dotnet new adds that the layout does not have removed. It then prints what it wrote, what it kept
// and the two commands that prove the result. A file that exists is kept and listed; for .gitignore the lines of BR-3 that
// are missing are listed, not added (the skill scaffold-solution adds them).
// The local pair (kit 3.19.0, PortLessons BR-10): from the https profiles of the launch settings (read with a leading byte
// order mark stripped), the API's AllowedOrigins names the client's origin, and the client's wwwroot/appsettings.json and
// wwwroot/appsettings.Development.json name the API's address under Api:BaseAddress; an https address that is not there
// leaves the fallback and is listed under Not found.
// Without --no-sample it writes the sample slice (the templates under sample/): the module Samples in its four folders,
// its command and DTO in Contracts, its controller in every API, its migration script, the client's page with its view
// model and service delegate, the navigation link to the page, and a test at each level. It is the project's reference
// feature until the first real one exists.
// Without --no-auth it writes the sign-in by e-mail and code (the templates under identity/): the module Identity in its
// four folders, its contracts, one controller and one identity setup per API (the fallback policy, the rate limiter, the
// session check on both paths, the mail sender of Development), its migration script, the client's sign-in page with its
// view model and authentication (and App.razor, which sends an anonymous visitor of a page marked [Authorize] to it), and a
// test at each level; the sample's endpoints and page then require a signed-in user. It prints the setting that holds the
// server key and how the developer sets it with user secrets; it writes no secret.
//
// It refuses, writing nothing: a name outside BR-11 (a solution name of segments joined by dots, a subsystem name of one
// segment, a segment a letter followed by letters and digits), with "scaffold: `<value>` is not a valid name" and exit
// code 2; a folder that already holds a solution file or a project under src/; a dotnet that is missing or older than
// .NET 10; a missing template folder; a missing blazor-wasm-azure template when a subsystem has a client (each exit 2;
// a missing dotnet exit 3). A dotnet command that fails stops the run: the command, its output and what was already
// written are printed, exit code 1. Every dotnet command is started with an argument list, never through a shell, in
// the folder it writes to. SCAFFOLD_DOTNET names another dotnet to start (a .mjs or .js file runs with node: the kit's
// own tests run the script without the SDK).

import { spawnSync } from 'node:child_process';
import { existsSync, mkdirSync, readdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const EXIT = { ok: 0, failed: 1, refused: 2, dotnet: 3 };
const slash = (path) => path.split('\\').join('/');
/** BR-11: a segment is a letter followed by letters and digits. */
const SEGMENT = /^[A-Za-z][A-Za-z0-9]*$/;
const TEMPLATES = '.claude/templates/dotnet-scaffold';
const WASM_TEMPLATES = '.claude/templates/blazor-wasm-azure';
const WASM_FILES = ['staticwebapp.config.json', 'service-worker.published.js', 'index-service-worker.html', 'CookieHandler.cs.txt', 'ApiCrossSiteSetup.cs.txt', 'SessionTokens.cs.txt', 'ISessionTokenValidator.cs.txt', 'SessionTokenAuthenticationHandler.cs.txt', 'ISessionTokenStore.cs.txt'];
const MIN_DOTNET = 10;

export const isValidSolutionName = (value) => typeof value === 'string' && value.length > 0 && value.split('.').every((s) => SEGMENT.test(s));
export const isValidSubsystemName = (value) => typeof value === 'string' && SEGMENT.test(value);
const notValid = (value) => new Error(`scaffold: \`${value}\` is not a valid name`);

export function parseArgs(argv) {
  const [command, ...rest] = argv;
  if (command !== 'plan' && command !== 'apply') throw new Error('scaffold: the first argument is plan or apply');
  const options = { command, name: undefined, subsystems: undefined, apiOnly: [], auth: true, sample: true, dir: null };
  const value = (i, option) => {
    if (i + 1 >= rest.length) throw new Error(`scaffold: ${option} takes a value`);
    return rest[i + 1];
  };
  for (let i = 0; i < rest.length; i += 1) {
    const arg = rest[i];
    if (arg === '--name') options.name = value(i++, arg);
    else if (arg === '--subsystems') options.subsystems = value(i++, arg).split(',');
    else if (arg === '--api-only') options.apiOnly = value(i++, arg).split(',').filter(Boolean);
    else if (arg === '--dir') options.dir = value(i++, arg);
    else if (arg === '--no-auth') options.auth = false;
    else if (arg === '--no-sample') options.sample = false;
    else throw new Error(`scaffold: unknown option ${arg}`);
  }
  if (options.name === undefined) throw new Error('scaffold: --name <Solution> is required');
  if (options.subsystems === undefined) throw new Error('scaffold: --subsystems <A>[,<B>] is required');
  if (!isValidSolutionName(options.name)) throw notValid(options.name);
  for (const s of options.subsystems) if (!isValidSubsystemName(s)) throw notValid(s);
  for (const s of options.apiOnly) {
    if (!isValidSubsystemName(s)) throw notValid(s);
    if (!options.subsystems.includes(s)) throw new Error(`scaffold: --api-only names a subsystem that is not in --subsystems: ${s}`);
  }
  return options;
}

/** Every <Placeholder> of the values in the text replaced. */
export function fill(text, values) {
  let out = text;
  for (const [key, value] of Object.entries(values)) out = out.split(`<${key}>`).join(value);
  return out;
}

/** The project file without the package versions, and the versions it held (BR-2: Directory.Packages.props holds them). */
export function strippedVersions(text) {
  const versions = {};
  const stripped = text.replace(/<PackageReference\s+Include="([^"]+)"([^>]*?)\s+Version="([^"]+)"/g, (_, name, rest, version) => {
    versions[name] = version;
    return `<PackageReference Include="${name}"${rest}`;
  });
  return { text: stripped, versions };
}

const HEADER = { '.cs': '//', '.js': '//', '.sql': '--', '.gitignore': '#', '.editorconfig': '#', '.md': '<!--', '.props': '<!--', '.html': '<!--', '.razor': '@*' };

/** The template without its header comment (the lines that say where it goes and what to replace) and the blank lines after it. */
export function templateBody(text, kind) {
  const marker = HEADER[kind];
  const lines = text.split(/\r?\n/);
  let i = 0;
  if (marker === '<!--') {
    if (lines[0]?.startsWith('<!--')) {
      while (i < lines.length && !lines[i].includes('-->')) i += 1;
      i += 1;
    }
  } else {
    while (i < lines.length && lines[i].startsWith(marker)) i += 1;
  }
  while (i < lines.length && lines[i].trim() === '') i += 1;
  return lines.slice(i).join('\n');
}

/**
 * The using directives at the top of a C# file in the order the format check wants them once the names are filled in
 * (the order depends on the solution's name): System first, then the rest, each alphabetically; then the static usings;
 * then the aliases. Only the first block of usings is sorted; the rest of the file is untouched.
 */
export function sortUsings(text) {
  const lines = text.split('\n');
  const isUsing = (l) => /^using\s+(?:static\s+)?[\w.]+(?:\s*=\s*[\w.<>, ]+)?;\s*$/.test(l);
  let start = 0;
  while (start < lines.length && !isUsing(lines[start])) {
    if (!/^(?:\/\/.*|\s*)$/.test(lines[start])) return text; // code before the usings: nothing to sort
    start += 1;
  }
  let end = start;
  while (end < lines.length && (isUsing(lines[end]) || lines[end].trim() === '')) end += 1;
  while (end > start && lines[end - 1].trim() === '') end -= 1;
  const block = lines.slice(start, end).filter((l) => l.trim() !== '');
  if (block.length === 0) return text;
  const rank = (l) => (/^using\s+static\s/.test(l) ? 2 : /=/.test(l) ? 3 : /^using\s+System(?:\.|;)/.test(l) ? 0 : 1);
  const name = (l) => l.replace(/^using\s+(?:static\s+)?/, '').replace(/;\s*$/, '');
  const compare = (a, b) => rank(a) - rank(b) || name(a).localeCompare(name(b), 'en', { sensitivity: 'base' }) || name(a).localeCompare(name(b), 'en');
  const sorted = [...block].sort(compare);
  return [...lines.slice(0, start), ...sorted, ...lines.slice(end)].join('\n');
}

/** The lines of the .gitignore template (no comment, no blank) an existing .gitignore lacks. */
export function missingIgnoreLines(template, existing) {
  const has = new Set(existing.split(/\r?\n/).map((l) => l.trim()));
  return template.split(/\r?\n/).map((l) => l.trim()).filter((l) => l && !l.startsWith('#') && !has.has(l));
}

/**
 * The marker comments of a template: the lines between `// <name>` and `// </name>` exist only when the part is kept;
 * the lines after `// <without name>` inside such a block, each commented out with `// `, take their place otherwise.
 * When kept, the block's first part stays as it is; when not, the second part is uncommented and kept, the first dropped.
 * The names in use: `sign-in` (the two blazor-wasm-azure templates and the sample's controller) and `sample` (the
 * client's registration method).
 */
export function applyMarkers(text, name, keep) {
  const out = [];
  let inside = false;
  let alternative = false;
  for (const line of text.split(/\r?\n/)) {
    const marker = line.trim();
    if (marker === `// <${name}>`) {
      if (inside) throw new Error(`scaffold: a ${name} marker is opened twice`);
      inside = true;
      alternative = false;
    } else if (marker === `// <without ${name}>`) {
      if (!inside) throw new Error(`scaffold: a without-${name} marker outside a ${name} block`);
      alternative = true;
    } else if (marker === `// </${name}>`) {
      if (!inside) throw new Error(`scaffold: a ${name} marker is closed without being opened`);
      inside = false;
      alternative = false;
    } else if (!inside) out.push(line);
    else if (keep && !alternative) out.push(line);
    else if (!keep && alternative) out.push(line.replace(/^(\s*)\/\/ ?/, '$1'));
  }
  if (inside) throw new Error(`scaffold: a ${name} marker is not closed`);
  return out.join('\n');
}

/** The sign-in markers (Q-10): kept with sign-in, dropped without it. */
export const applySignIn = (text, withSignIn) => applyMarkers(text, 'sign-in', withSignIn);

/** The navigation of the client, put before the body directive of the SDK's layout: the sample page and the sign-in page, whichever are written. */
const navigationOf = (plan) => [
  '<nav>',
  '  <NavLink href="" Match="NavLinkMatch.All">Home</NavLink>',
  ...(plan.sample ? ['  <NavLink href="samples">Samples</NavLink>'] : []),
  ...(plan.signIn ? ['  <NavLink href="sign-in">Sign in</NavLink>'] : []),
  '</nav>',
];

/** The projects of a solution: key, folder, name and the SDK template that makes each. */
function projectsOf(options) {
  const n = options.name;
  const projects = [
    { key: 'Contracts', path: 'src/Contracts', name: `${n}.Contracts`, template: ['classlib'] },
    { key: 'Application', path: 'src/Application', name: `${n}.Application`, template: ['classlib'] },
    { key: 'Migrations', path: 'src/Migrations', name: `${n}.Migrations`, template: ['console'] },
  ];
  for (const s of options.subsystems) {
    projects.push({ key: `Api:${s}`, subsystem: s, path: `src/Host/${s}/Api`, name: `${n}.Host.${s}.Api`, template: ['webapi', '--use-controllers', '--no-openapi'] });
    if (!options.apiOnly.includes(s)) projects.push({ key: `Client:${s}`, subsystem: s, path: `src/Host/${s}/Client`, name: `${n}.Host.${s}.Client`, template: ['blazorwasm', '--empty', '--pwa'] });
  }
  projects.push(
    { key: 'Unit', path: 'src/Test/Unit', name: `${n}.Test.Unit`, template: ['xunit'] },
    { key: 'Integration', path: 'src/Test/Integration', name: `${n}.Test.Integration`, template: ['xunit'] },
    { key: 'Architecture', path: 'src/Test/Architecture', name: `${n}.Test.Architecture`, template: ['xunit'] },
  );
  for (const p of projects) p.csproj = `${p.path}/${p.name}.csproj`;
  return projects;
}

/**
 * The packages per project. A package whose major version follows the runtime's is added as `<major>.*` of the SDK found, and
 * pinned afterwards to the version restored. With sign-in the API gets the Data Protection keys' package the blazor-wasm-azure
 * cross-site setup needs for the session cookie, and the client the authorization package (the authentication state,
 * [Authorize] on a page).
 */
const packagesOf = (options) => ({
  Contracts: ['Refit'],
  Application: ['LanguageExt.Core', 'Microsoft.EntityFrameworkCore.SqlServer', 'Microsoft.Extensions.DependencyInjection.Abstractions'],
  Migrations: ['dbup-sqlserver'],
  Api: options.auth ? ['Azure.Extensions.AspNetCore.DataProtection.Blobs'] : [],
  Client: ['Refit.HttpClientFactory', ...(options.auth ? ['Microsoft.AspNetCore.Components.Authorization'] : [])],
  Unit: ['Shouldly', 'NSubstitute'],
  Integration: ['Shouldly', 'NSubstitute', 'bunit', 'Microsoft.AspNetCore.Mvc.Testing', 'Microsoft.Data.SqlClient'],
  Architecture: ['Shouldly', 'TngTech.ArchUnitNET.xUnit'],
});
const FOLLOWS_RUNTIME = /^(?:Microsoft\.(?:EntityFrameworkCore|AspNetCore|Extensions)|System)\./;
const AUDIT = ['list', 'package', '--vulnerable', '--include-transitive', '--format', 'json'];

/** The SDK's files the layout does not have, per template, relative to the project folder; <name> is the project's name. */
const NOT_IN_LAYOUT = {
  classlib: ['Class1.cs'],
  console: [],
  webapi: ['WeatherForecast.cs', 'Controllers/WeatherForecastController.cs', '<name>.http'],
  blazorwasm: [],
  xunit: ['UnitTest1.cs'],
};

/**
 * The plan: the commands in order (each an argument list for dotnet, run in the target folder) and the files written
 * (path relative to the target folder, the template it comes from, and the project it belongs to; a file without a
 * template is an edit of a file the SDK wrote, said in `edit`). The sample is written unless --no-sample, the sign-in
 * unless --no-auth.
 */
export function planFor(options, sdkMajor = MIN_DOTNET) {
  const projects = projectsOf(options);
  const PACKAGES = packagesOf(options);
  const by = (key) => projects.find((p) => p.key === key);
  const apis = projects.filter((p) => p.key.startsWith('Api:'));
  const clients = projects.filter((p) => p.key.startsWith('Client:'));
  const commands = [];
  const run = (...args) => commands.push({ args });
  run('new', 'sln', '-n', options.name);
  for (const p of projects) run('new', ...p.template, '-o', p.path, '-n', p.name, '--no-restore');
  for (const p of projects) run('sln', 'add', p.csproj);
  const reference = (from, ...to) => run('add', from.csproj, 'reference', ...to.map((p) => p.csproj));
  reference(by('Application'), by('Contracts'));
  for (const api of apis) reference(api, by('Application'), by('Contracts'));
  for (const client of clients) reference(client, by('Contracts'));
  reference(by('Unit'), by('Application'), by('Contracts'), by('Migrations'), ...clients);
  reference(by('Integration'), by('Application'), by('Contracts'), by('Migrations'), ...apis, ...clients);
  reference(by('Architecture'), by('Application'), by('Contracts'), ...apis);
  for (const p of projects) {
    for (const pkg of PACKAGES[p.key.split(':')[0]] ?? []) {
      if (FOLLOWS_RUNTIME.test(pkg)) run('add', p.csproj, 'package', pkg, '--version', `${sdkMajor}.*`);
      else run('add', p.csproj, 'package', pkg);
    }
  }
  // The audit of the day: a transitive package with a known vulnerability gets a direct reference to its current version.
  run(...AUDIT);

  const files = [];
  const file = (path, template, project = null, extra = {}) => files.push({ path, template, project, ...extra });
  file('Directory.Build.props', 'Directory.Build.props');
  file('Directory.Packages.props', 'Directory.Packages.props');
  file('global.json', 'global.json');
  file('.editorconfig', 'editorconfig.txt');
  file('.gitignore', 'gitignore.txt');
  file('_specs/README.md', 'folder-readme-specs.md');
  file('_docs/README.md', 'folder-readme-docs.md');
  file('_tools/README.md', 'folder-readme-tools.md');
  file('src/Application/ApplicationRegistration.cs', 'ApplicationRegistration.cs.txt', 'Application');
  file('src/Application/Shared/Domain/IClock.cs', 'shared/IClock.cs.txt', 'Application');
  file('src/Application/Shared/Domain/ErrorKind.cs', 'shared/ErrorKind.cs.txt', 'Application');
  file('src/Application/Shared/Domain/Error.cs', 'shared/Error.cs.txt', 'Application');
  file('src/Application/Shared/Domain/ICurrentUser.cs', 'shared/ICurrentUser.cs.txt', 'Application');
  file('src/Application/Shared/Domain/IUnitOfWork.cs', 'shared/IUnitOfWork.cs.txt', 'Application');
  file('src/Application/Shared/Domain/IReadOnlyDataStore.cs', 'shared/IReadOnlyDataStore.cs.txt', 'Application');
  file('src/Application/Shared/Domain/Mail.cs', 'shared/Mail.cs.txt', 'Application');
  file('src/Application/Shared/Domain/IMailSender.cs', 'shared/IMailSender.cs.txt', 'Application');
  file('src/Application/Shared/Infrastructure/DataStore.cs', 'shared/DataStore.cs.txt', 'Application');
  file('src/Application/Shared/Infrastructure/SystemClock.cs', 'shared/SystemClock.cs.txt', 'Application');
  file('src/Migrations/MigrationRunner.cs', 'MigrationRunner.cs.txt', 'Migrations');
  file('src/Migrations/Program.cs', 'MigrationsProgram.cs.txt', 'Migrations', { replaces: true });
  file('src/Migrations/Scripts/2026120701_Initial.sql', 'InitialScript.sql', 'Migrations');
  for (const api of apis) {
    file(`${api.path}/Program.cs`, 'ApiProgram.cs.txt', api.key, { subsystem: api.subsystem, replaces: true });
    file(`${api.path}/ApiErrorMapping.cs`, 'ApiErrorMapping.cs.txt', api.key, { subsystem: api.subsystem });
    file(`${api.path}/UnexpectedExceptionHandler.cs`, 'UnexpectedExceptionHandler.cs.txt', api.key, { subsystem: api.subsystem });
    file(`${api.path}/CrossSite/ApiCrossSiteSetup.cs`, 'ApiCrossSiteSetup.cs.txt', api.key, { subsystem: api.subsystem, pack: 'blazor-wasm-azure' });
    if (options.auth) {
      // The session token's types hold nothing without the sign-in: the files are written only with it.
      for (const type of ['SessionTokens', 'ISessionTokenValidator', 'SessionTokenAuthenticationHandler']) {
        file(`${api.path}/CrossSite/${type}.cs`, `${type}.cs.txt`, api.key, { subsystem: api.subsystem, pack: 'blazor-wasm-azure' });
      }
    }
    file(`src/Test/Integration/${api.subsystem}RegistrationTests.cs`, 'RegistrationTests.cs.txt', 'Integration', { subsystem: api.subsystem });
  }
  file('src/Test/Integration/ApiFixture.cs', 'ApiFixture.cs.txt', 'Integration');
  file('src/Test/Integration/FakeClock.cs', 'FakeClock.cs.txt', 'Integration');
  file('src/Test/Integration/FakeMailSender.cs', 'FakeMailSender.cs.txt', 'Integration');
  for (const client of clients) {
    file(`${client.path}/Program.cs`, 'ClientProgram.cs.txt', client.key, { subsystem: client.subsystem, replaces: true });
    file(`${client.path}/ClientRegistration.cs`, 'ClientRegistration.cs.txt', client.key, { subsystem: client.subsystem });
    file(`${client.path}/ApiJsonContext.cs`, 'ApiJsonContext.cs.txt', client.key, { subsystem: client.subsystem });
    file(`${client.path}/Shared/Services/ServiceResult.cs`, 'ServiceResult.cs.txt', client.key, { subsystem: client.subsystem });
    file(`${client.path}/Shared/Services/ServiceCalls.cs`, 'ServiceCalls.cs.txt', client.key, { subsystem: client.subsystem });
    file(`${client.path}/Shared/Services/CookieHandler.cs`, 'CookieHandler.cs.txt', client.key, { subsystem: client.subsystem, pack: 'blazor-wasm-azure' });
    if (options.auth) file(`${client.path}/Shared/Services/ISessionTokenStore.cs`, 'ISessionTokenStore.cs.txt', client.key, { subsystem: client.subsystem, pack: 'blazor-wasm-azure' });
    file(`${client.path}/wwwroot/staticwebapp.config.json`, 'staticwebapp.config.json', client.key, { subsystem: client.subsystem, pack: 'blazor-wasm-azure' });
    file(`${client.path}/wwwroot/service-worker.published.js`, 'service-worker.published.js', client.key, { subsystem: client.subsystem, pack: 'blazor-wasm-azure', replaces: true });
    file(`${client.path}/wwwroot/index.html`, 'index-service-worker.html', client.key, { subsystem: client.subsystem, pack: 'blazor-wasm-azure', replaces: true, insert: true });
  }
  file('src/Test/Unit/MigrationScriptNameTests.cs', 'MigrationScriptNameTests.cs.txt', 'Unit');
  file('src/Test/Architecture/ArchitectureTests.cs', 'ArchitectureTests.cs.txt', 'Architecture');
  file('src/Test/Architecture/RootEntriesTests.cs', 'RootEntriesTests.cs.txt', 'Architecture');

  // The sample slice: one vertical slice from the page to the database, the reference feature until the first real one.
  if (options.sample) {
    file('src/Contracts/Samples/AddSampleCommand.cs', 'sample/AddSampleCommand.cs.txt', 'Contracts');
    file('src/Contracts/Samples/SampleDto.cs', 'sample/SampleDto.cs.txt', 'Contracts');
    file('src/Contracts/Samples/ISamplesApi.cs', 'sample/ISamplesApi.cs.txt', 'Contracts');
    file('src/Application/Samples/Domain/Sample.cs', 'sample/Sample.cs.txt', 'Application');
    file('src/Application/Samples/Domain/ISampleRepository.cs', 'sample/ISampleRepository.cs.txt', 'Application');
    file('src/Application/Samples/Handlers/AddSample/IAddSampleHandler.cs', 'sample/IAddSampleHandler.cs.txt', 'Application');
    file('src/Application/Samples/Handlers/AddSample/AddSampleHandler.cs', 'sample/AddSampleHandler.cs.txt', 'Application');
    file('src/Application/Samples/Queries/GetSamples/IGetSamplesQuery.cs', 'sample/IGetSamplesQuery.cs.txt', 'Application');
    file('src/Application/Samples/Queries/GetSamples/GetSamplesQuery.cs', 'sample/GetSamplesQuery.cs.txt', 'Application');
    file('src/Application/Samples/Queries/GetSampleById/IGetSampleByIdQuery.cs', 'sample/IGetSampleByIdQuery.cs.txt', 'Application');
    file('src/Application/Samples/Queries/GetSampleById/GetSampleByIdQuery.cs', 'sample/GetSampleByIdQuery.cs.txt', 'Application');
    file('src/Application/Samples/Infrastructure/SampleConfiguration.cs', 'sample/SampleConfiguration.cs.txt', 'Application');
    file('src/Application/Samples/Infrastructure/SampleRepository.cs', 'sample/SampleRepository.cs.txt', 'Application');
    file('src/Migrations/Scripts/2026120702_Samples.sql', 'sample/SampleScript.sql', 'Migrations');
    for (const api of apis) {
      file(`${api.path}/Controllers/SamplesController.cs`, 'sample/SamplesController.cs.txt', api.key, { subsystem: api.subsystem });
      file(`src/Test/Integration/Samples/${api.subsystem}SamplesApiTests.cs`, 'sample/SamplesApiTests.cs.txt', 'Integration', { subsystem: api.subsystem });
    }
    for (const client of clients) {
      file(`${client.path}/Samples/Pages/SamplesPage.razor`, 'sample/SamplesPage.razor.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/Samples/Pages/SamplesPage.razor.cs`, 'sample/SamplesPage.razor.cs.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/Samples/ISamplesViewModel.cs`, 'sample/ISamplesViewModel.cs.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/Samples/SamplesViewModel.cs`, 'sample/SamplesViewModel.cs.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/Samples/ISamplesServiceDelegate.cs`, 'sample/ISamplesServiceDelegate.cs.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/Samples/SamplesServiceDelegate.cs`, 'sample/SamplesServiceDelegate.cs.txt', client.key, { subsystem: client.subsystem });
      file(`src/Test/Integration/Samples/${client.subsystem}SamplesPageTests.cs`, 'sample/SamplesPageTests.cs.txt', 'Integration', { subsystem: client.subsystem });
    }
    file('src/Test/Unit/Samples/SampleDomainTests.cs', 'sample/SampleDomainTests.cs.txt', 'Unit');
    file('src/Test/Unit/Samples/AddSampleHandlerTests.cs', 'sample/AddSampleHandlerTests.cs.txt', 'Unit');
  }

  // The sign-in by e-mail and code: the module Identity, one controller and one identity setup per API, the client's page and
  // authentication, and a test at each level. The sample's endpoints and page then require a signed-in user (their markers).
  if (options.auth) {
    file('src/Contracts/Identity/IdentityContracts.cs', 'identity/IdentityContracts.cs.txt', 'Contracts');
    file('src/Application/Identity/Domain/IdentityDomain.cs', 'identity/IdentityDomain.cs.txt', 'Application');
    file('src/Application/Identity/Handlers/RequestSignInCode/RequestSignInCodeHandler.cs', 'identity/RequestSignInCodeHandler.cs.txt', 'Application');
    file('src/Application/Identity/Handlers/VerifySignInCode/VerifySignInCodeHandler.cs', 'identity/VerifySignInCodeHandler.cs.txt', 'Application');
    file('src/Application/Identity/Handlers/VerifySignInLink/VerifySignInLinkHandler.cs', 'identity/VerifySignInLinkHandler.cs.txt', 'Application');
    file('src/Application/Identity/Handlers/SignOut/SignOutHandler.cs', 'identity/SignOutHandler.cs.txt', 'Application');
    file('src/Application/Identity/Handlers/SignOutEverywhere/SignOutEverywhereHandler.cs', 'identity/SignOutEverywhereHandler.cs.txt', 'Application');
    file('src/Application/Identity/Queries/GetCurrentUser/GetCurrentUserQuery.cs', 'identity/GetCurrentUserQuery.cs.txt', 'Application');
    file('src/Application/Identity/Infrastructure/IdentityInfrastructure.cs', 'identity/IdentityInfrastructure.cs.txt', 'Application');
    file('src/Migrations/Scripts/2026120703_Identity.sql', 'identity/IdentityScript.sql', 'Migrations');
    for (const api of apis) {
      file(`${api.path}/Controllers/AuthController.cs`, 'identity/AuthController.cs.txt', api.key, { subsystem: api.subsystem });
      file(`${api.path}/Identity/ApiIdentitySetup.cs`, 'identity/ApiIdentitySetup.cs.txt', api.key, { subsystem: api.subsystem });
      file(`src/Test/Integration/Identity/${api.subsystem}SignInApiTests.cs`, 'identity/SignInApiTests.cs.txt', 'Integration', { subsystem: api.subsystem });
    }
    for (const client of clients) {
      file(`${client.path}/Identity/Pages/SignInPage.razor`, 'identity/SignInPage.razor.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/Identity/Pages/SignInPage.razor.cs`, 'identity/SignInPage.razor.cs.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/Identity/SignInViewModel.cs`, 'identity/SignInViewModel.cs.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/Identity/ClientAuthentication.cs`, 'identity/ClientAuthentication.cs.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/Identity/RedirectToSignIn.razor`, 'identity/RedirectToSignIn.razor.txt', client.key, { subsystem: client.subsystem });
      file(`${client.path}/App.razor`, 'identity/App.razor.txt', client.key, { subsystem: client.subsystem, replaces: true });
      file(`src/Test/Integration/Identity/${client.subsystem}SignInPageTests.cs`, 'identity/SignInPageTests.cs.txt', 'Integration', { subsystem: client.subsystem });
    }
    file('src/Test/Unit/Identity/IdentityDomainTests.cs', 'identity/IdentityDomainTests.cs.txt', 'Unit');
  }

  // The navigation of each client: a link to each page that is written, before the body directive of the SDK's layout.
  if (options.sample || options.auth) {
    for (const client of clients) {
      file(`${client.path}/Layout/MainLayout.razor`, null, client.key, { subsystem: client.subsystem, edit: `the navigation links to the ${[options.sample ? 'samples' : null, options.auth ? 'sign-in' : null].filter(Boolean).join(' and ')} page${options.sample && options.auth ? 's' : ''}, before the body directive of the layout` });
    }
  }

  return {
    solution: options.name,
    sdkMajor,
    subsystems: options.subsystems.map((s) => ({ name: s, client: !options.apiOnly.includes(s) })),
    sample: options.sample,
    signIn: options.auth,
    audit: 'after the last command, each vulnerable transitive package the audit reports gets a direct reference to its current version (dotnet add <project> package <id>), so that the build warns about none',
    projects: projects.map(({ key, path, name, csproj }) => ({ key, path, name, csproj })),
    commands,
    files,
  };
}

// ---- apply ----

function dotnet(args, cwd) {
  const command = process.env.SCAFFOLD_DOTNET || 'dotnet';
  const [exe, all] = /\.m?js$/.test(command) ? [process.execPath, [command, ...args]] : [command, args];
  const run = spawnSync(exe, all, { cwd, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
  const output = `${run.stdout ?? ''}${run.stderr ?? ''}${run.error ? run.error.message : ''}`;
  return { status: run.error ? -1 : run.status, output, missing: Boolean(run.error && (run.error.code === 'ENOENT' || /ENOENT/.test(run.error.message))) };
}

/** Whether the folder already holds a solution: a .sln or .slnx at its root, or a .csproj anywhere under src/. */
function holdsSolution(dir) {
  if (!existsSync(dir)) return false;
  if (readdirSync(dir).some((n) => /\.slnx?$/i.test(n))) return true;
  const src = join(dir, 'src');
  if (!existsSync(src)) return false;
  const walk = (d) => readdirSync(d).some((n) => {
    const p = join(d, n);
    return statSync(p).isDirectory() ? walk(p) : /\.csproj$/i.test(n);
  });
  return walk(src);
}

const kindOf = (path) => {
  const name = path.split('/').pop();
  if (name === '.gitignore' || name === '.editorconfig') return name;
  return /\.[^.]+$/.exec(name)?.[0] ?? '';
};

function fail(code, message) {
  console.error(message);
  process.exit(code);
}

/** The SDK's version, checked: missing or too old is a refusal, before anything is written. */
function sdkVersion(cwd) {
  const version = dotnet(['--version'], cwd);
  if (version.missing) fail(EXIT.dotnet, 'scaffold: dotnet was not found; the .NET 10 SDK or later is needed (SCAFFOLD_DOTNET names another dotnet)');
  const sdk = version.output.trim().split(/\r?\n/).pop()?.trim() ?? '';
  const major = Number(/^(\d+)\./.exec(sdk)?.[1] ?? 0);
  if (version.status !== 0 || !major) fail(EXIT.dotnet, `scaffold: dotnet did not answer its version; the .NET 10 SDK or later is needed\n${version.output.trim()}`);
  if (major < MIN_DOTNET) fail(EXIT.refused, `scaffold: dotnet ${sdk} is too old; the .NET 10 SDK or later is needed`);
  return { sdk, major };
}

/** After the packages are added: every floating `<major>.*` in Directory.Packages.props pinned to the version the restore resolved (from obj/project.assets.json). */
function pinFloatingVersions(dir, plan) {
  const resolved = {};
  for (const p of plan.projects) {
    const assets = readJson(join(dir, p.path, 'obj', 'project.assets.json'));
    for (const key of Object.keys(assets?.libraries ?? {})) {
      const [name, version] = key.split('/');
      if (name && version) resolved[name.toLowerCase()] = version;
    }
  }
  const file = join(dir, 'Directory.Packages.props');
  if (!existsSync(file)) return;
  const text = readFileSync(file, 'utf8');
  let pinned = text.replace(/(<PackageVersion\s+Include="([^"]+)"\s+Version=")(\d+)\.\*(")/g, (m, head, name, major, tail) => {
    const version = resolved[name.toLowerCase()];
    return version && version.startsWith(`${major}.`) ? `${head}${version}${tail}` : m;
  });
  // The floating versions were allowed only for the adds above (NuGet refuses them centrally otherwise): with every version pinned the switch goes.
  if (!/Version="\d+\.\*"/.test(pinned)) pinned = pinned.replace(/^[ \t]*<!--[^\n]*<major>\.\*[^\n]*-->\r?\n/m, '').replace(/^[ \t]*<CentralPackageFloatingVersionsEnabled>true<\/CentralPackageFloatingVersionsEnabled>\r?\n/m, '');
  if (pinned !== text) writeFileSync(file, pinned);
}

function apply(options, root, dir, { sdk, major }) {
  const plan = planFor(options, major);
  const values = { Solution: options.name, 'Application.Namespace': `${options.name}.Application`, 'sdk-version': sdk };
  const read = (path) => readFileSync(join(dir, path), 'utf8');
  const existed = new Set();
  const walk = (d) => { for (const n of readdirSync(d)) { const p = join(d, n); if (statSync(p).isDirectory()) walk(p); else existed.add(slash(p)); } };
  if (existsSync(dir)) walk(dir);
  const written = [];
  const kept = [];
  const notExpected = [];
  const notFound = [];
  const write = (path, text) => {
    const full = join(dir, path);
    mkdirSync(dirname(full), { recursive: true });
    writeFileSync(full, text);
    written.push(path);
  };
  const stop = (message) => {
    console.log(message);
    console.log('Already written:');
    for (const w of written) console.log(`  ${w}`);
    if (written.length === 0) console.log('  (nothing)');
    process.exit(EXIT.failed);
  };

  // 1. The folder, and the commands up to the first that is not dotnet new.
  mkdirSync(dir, { recursive: true });
  const commands = [...plan.commands];
  let auditOutput = '';
  const runUntil = (predicate) => {
    while (commands.length && !predicate(commands[0].args)) {
      const { args } = commands.shift();
      const run = dotnet(args, dir);
      if (run.status !== 0) stop(`scaffold: dotnet ${args.join(' ')} failed (exit ${run.status})\n${run.output.trim()}`);
      if (args[0] === 'list') auditOutput = run.output;
    }
  };

  // 2. The solution and the projects.
  runUntil((args) => args[0] !== 'new');
  const versions = {};
  for (const p of plan.projects) {
    if (!existsSync(join(dir, p.csproj))) { notExpected.push(`${p.csproj} (dotnet new wrote no project file)`); continue; }
    const stripped = strippedVersions(read(p.csproj));
    Object.assign(versions, stripped.versions);
    let text = stripped.text;
    if (p.key === 'Migrations') text = text.replace(/\s*<\/Project>\s*$/, '\n\n  <ItemGroup>\n    <EmbeddedResource Include="Scripts\\**\\*.sql" />\n  </ItemGroup>\n\n</Project>\n');
    writeFileSync(join(dir, p.csproj), text);
    const template = plan.commands.find((c) => c.args[0] === 'new' && c.args.includes(p.name)).args[1];
    for (const rel of NOT_IN_LAYOUT[template] ?? []) {
      const path = join(dir, p.path, rel.replace('<name>', p.name));
      if (existsSync(path)) rmSync(path);
    }
  }

  // 3. The root files (BR-1, BR-2, BR-3), before the packages are added so that the versions go to Directory.Packages.props.
  const template = (name, pack = 'dotnet-scaffold') => readFileSync(join(root, pack === 'dotnet-scaffold' ? TEMPLATES : WASM_TEMPLATES, name), 'utf8');
  const packageLines = Object.entries(versions).sort(([a], [b]) => a.localeCompare(b)).map(([name, v]) => `    <PackageVersion Include="${name}" Version="${v}" />`).join('\n');
  for (const f of plan.files.filter((x) => !x.project)) {
    let text = templateBody(template(f.template), kindOf(f.path));
    text = fill(text, values).replace(/^\s*<!-- <package-versions> -->\s*$/m, packageLines);
    if (existed.has(slash(join(dir, f.path)))) {
      kept.push(f.path === '.gitignore' ? `${f.path} (lines of BR-3 missing: ${missingIgnoreLines(text, read(f.path)).join(', ') || 'none'})` : f.path);
      continue;
    }
    write(f.path, text);
  }
  if (existed.has(slash(join(dir, 'README.md')))) kept.push('README.md');

  // 4. The projects added to the solution, the references, the packages, the audit; a vulnerable transitive package gets a
  //    direct reference to its current version; then the floating versions are pinned (BR-2).
  runUntil(() => false);
  const raised = [];
  for (const { project, id } of vulnerableTransitives(auditOutput, dir)) {
    const args = FOLLOWS_RUNTIME.test(id) ? ['add', project, 'package', id, '--version', `${major}.*`] : ['add', project, 'package', id];
    const run = dotnet(args, dir);
    if (run.status !== 0) stop(`scaffold: dotnet ${args.join(' ')} failed (exit ${run.status})\n${run.output.trim()}`);
    raised.push(`${id} (${project})`);
  }
  pinFloatingVersions(dir, plan);

  // 5. The templates into the projects, with the names filled in; the parts between markers kept or dropped (sign-in:
  //    --no-auth; sample: --no-sample); the navigation links put before the body directive of the SDK's layout.
  for (const f of plan.files.filter((x) => x.project)) {
    const p = plan.projects.find((x) => x.key === f.project);
    const s = f.subsystem ?? '';
    const names = { ...values, SubSystem: s, 'Api.Namespace': `${options.name}.Host.${s}.Api`, 'Client.Namespace': `${options.name}.Host.${s}.Client`, 'application-name': options.name, 'cookie-name': `${options.name}.Session`, 'session-days': '90' };
    const full = join(dir, f.path);
    if (!f.template) {
      if (existed.has(slash(full))) { kept.push(f.path); continue; }
      if (!existsSync(full)) { notExpected.push(`${f.path} (dotnet new wrote no layout to put the navigation in)`); continue; }
      const razor = readFileSync(full, 'utf8');
      const eol = /\r\n/.test(razor) ? '\r\n' : '\n';
      if (!/^[ \t]*@(?:Body)[ \t]*$/m.test(razor)) { notExpected.push(`${f.path} (no body directive to put the navigation before)`); continue; }
      writeFileSync(full, razor.replace(/^([ \t]*)@(?:Body)[ \t]*$/m, (m, indent) => `${navigationOf(plan).map((l) => (l ? indent + l : l)).join(eol)}${eol}${eol}${m}`));
      written.push(f.path);
      continue;
    }
    let text = template(f.template, f.pack);
    if (f.template.endsWith('.json')) text = fill(text, names);
    else {
      text = fill(templateBody(text, kindOf(f.path)), names);
      if (/<sign-in>/.test(text)) text = applySignIn(text, plan.signIn);
      if (/<sample>/.test(text)) text = applyMarkers(text, 'sample', plan.sample);
      if (f.path.endsWith('.cs')) text = sortUsings(text);
    }
    if (existed.has(slash(full))) { kept.push(f.path); continue; }
    if (f.insert) {
      if (!existsSync(full)) { notExpected.push(`${f.path} (dotnet new wrote no index.html to put the service worker's registration in)`); continue; }
      const html = readFileSync(full, 'utf8');
      const eol = /\r\n/.test(html) ? '\r\n' : '\n';
      const registration = text.trimEnd().split('\n');
      let out;
      // The SDK's one-line registration gives way to the template's block, at the same indent and with the file's line ends.
      if (/^[ \t]*<script>navigator\.serviceWorker\.register\([^\r\n]*<\/script>[ \t]*$/m.test(html)) out = html.replace(/^([ \t]*)<script>navigator\.serviceWorker\.register\([^\r\n]*<\/script>[ \t]*$/m, (_, indent) => registration.map((l) => (l ? indent + l : l)).join(eol));
      else if (/<\/body>/.test(html)) out = html.replace(/([ \t]*)<\/body>/, (m, indent) => `${registration.map((l) => (l ? `${indent}    ${l}` : l)).join(eol)}${eol}${m}`);
      else { notExpected.push(`${f.path} (no </body> to put the service worker's registration before)`); continue; }
      writeFileSync(full, out);
      written.push(f.path);
      continue;
    }
    if (!f.replaces && existsSync(full) && !existed.has(slash(full))) notExpected.push(`${f.path} (dotnet new wrote it too; replaced)`);
    write(f.path, text);
  }

  // 6. The generated settings (PortLessons BR-10): the API's development settings name the database and the client's https
  //    origin; the client's wwwroot/appsettings.Development.json and wwwroot/appsettings.json name the API's https address
  //    under Api:BaseAddress. An https address the launch settings do not hold is named under Not found.
  const FALLBACK_API = 'https://localhost:5001';
  for (const api of plan.projects.filter((p) => p.key.startsWith('Api:'))) {
    const s = api.key.split(':')[1];
    const client = plan.projects.find((p) => p.key === `Client:${s}`);
    const settingsPath = `${api.path}/appsettings.Development.json`;
    if (existsSync(join(dir, settingsPath)) && !existed.has(slash(join(dir, settingsPath)))) {
      const settings = readJson(join(dir, settingsPath)) ?? {};
      settings.ConnectionStrings = { ...(settings.ConnectionStrings ?? {}), Database: `Server=.;Database=${options.name};Integrated Security=True;TrustServerCertificate=True` };
      const launch = client ? `${client.path}/Properties/launchSettings.json` : null;
      const origin = launch ? httpsUrl(join(dir, launch)) : null;
      if (launch && !origin) notFound.push(`${launch}: no https address in an https profile; the API's AllowedOrigins is empty`);
      settings.AllowedOrigins = origin ? [origin] : [];
      writeFileSync(join(dir, settingsPath), `${JSON.stringify(settings, null, 2)}\n`);
      written.push(settingsPath);
    } else if (!existed.has(slash(join(dir, settingsPath)))) notExpected.push(`${settingsPath} (dotnet new wrote no development settings)`);
    if (client) {
      const launch = `${api.path}/Properties/launchSettings.json`;
      const apiUrl = httpsUrl(join(dir, launch));
      if (!apiUrl) notFound.push(`${launch}: no https address in an https profile; the client's settings name ${FALLBACK_API}`);
      const text = `${JSON.stringify({ Api: { BaseAddress: apiUrl ?? FALLBACK_API } }, null, 2)}\n`;
      for (const clientSettings of [`${client.path}/wwwroot/appsettings.Development.json`, `${client.path}/wwwroot/appsettings.json`]) {
        if (existed.has(slash(join(dir, clientSettings)))) kept.push(clientSettings);
        else write(clientSettings, text);
      }
    }
  }
  for (const rel of unexpectedFiles(dir, plan, existed)) notExpected.push(rel);

  // 7. The report.
  console.log(`scaffold: ${options.name} written to ${slash(dir)}`);
  console.log(`Commands run: ${plan.commands.length}`);
  console.log('Written:');
  for (const w of written) console.log(`  ${w}`);
  console.log('Kept:');
  for (const k of kept) console.log(`  ${k}`);
  if (kept.length === 0) console.log('  (nothing)');
  console.log('Not expected:');
  for (const n of notExpected) console.log(`  ${n}`);
  if (notExpected.length === 0) console.log('  (nothing)');
  if (notFound.length) {
    console.log('Not found:');
    for (const n of notFound) console.log(`  ${n}`);
  }
  console.log(`Audit: ${raised.length ? `a direct reference to the current version added for ${raised.join(', ')}` : 'no vulnerable package reported'}`);
  if (plan.signIn) {
    // The server key of BR-15 is the one secret the solution needs: the setting's name and how to set it, never a value.
    console.log('Sign-in: the code is hashed under a server key the API reads from the setting Identity:ServerKey (32 random bytes, base64).');
    console.log('  In Development the API makes a key for each run when the setting is missing; outside Development it does not start without it.');
    console.log('  Set it once per API with user secrets (make the value with: node -e "console.log(require(\'crypto\').randomBytes(32).toString(\'base64\'))"):');
    for (const api of plan.projects.filter((p) => p.key.startsWith('Api:'))) {
      console.log(`    dotnet user-secrets init --project ${api.path}`);
      console.log(`    dotnet user-secrets set "Identity:ServerKey" "<the base64 value>" --project ${api.path}`);
    }
    console.log('  The mail sender of Development writes each sign-in mail to the API\'s log; the project registers its own sender for every other environment.');
  }
  console.log('Prove it:');
  console.log('  dotnet build');
  console.log('  dotnet test');
  process.exit(EXIT.ok);
}

/** The vulnerable transitive packages of `dotnet list package --vulnerable --include-transitive --format json`, as { project (relative to dir), id }, each once. */
export function vulnerableTransitives(output, dir = '') {
  const text = String(output ?? '');
  const start = text.indexOf('{');
  if (start < 0) return [];
  let json;
  try {
    json = JSON.parse(text.slice(start, text.lastIndexOf('}') + 1));
  } catch {
    return [];
  }
  const found = [];
  const seen = new Set();
  for (const project of json.projects ?? []) {
    const path = slash(project.path ?? '');
    const base = slash(dir).replace(/\/+$/, '');
    const relative = base && path.toLowerCase().startsWith(`${base.toLowerCase()}/`) ? path.slice(base.length + 1) : path;
    for (const framework of project.frameworks ?? []) {
      for (const pkg of framework.transitivePackages ?? []) {
        if (!(pkg.vulnerabilities ?? []).length || !pkg.id) continue;
        const key = `${relative}|${pkg.id}`;
        if (seen.has(key)) continue;
        seen.add(key);
        found.push({ project: relative, id: pkg.id });
      }
    }
  }
  return found;
}

function readJson(path) {
  try {
    // The SDK writes some files with a UTF-8 byte order mark, which JSON.parse refuses (PortLessons BR-10, kit 3.19.0).
    return JSON.parse(readFileSync(path, 'utf8').replace(/^﻿/, ''));
  } catch {
    return null;
  }
}

/** The https address of the https profile of a launchSettings.json, or null. */
function httpsUrl(path) {
  const settings = readJson(path);
  const url = settings?.profiles?.https?.applicationUrl ?? '';
  return url.split(';').map((u) => u.trim()).find((u) => u.startsWith('https://')) ?? null;
}

/** The files the SDK's templates wrote at a project's root that the layout does not expect and the script does not know. */
function unexpectedFiles(dir, plan, existed) {
  const expected = new Set(plan.files.map((f) => f.path));
  const found = [];
  const known = /^(?:.+\.csproj|Program\.cs|App\.razor|_Imports\.razor|appsettings(?:\.\w+)?\.json|Properties\/launchSettings\.json|Layout\/.+|Pages\/.+|wwwroot\/.+|Scripts\/.+|Controllers\/.*|CrossSite\/.+|Shared\/.+)$/;
  for (const p of plan.projects) {
    const base = join(dir, p.path);
    if (!existsSync(base)) continue;
    const walk = (d) => {
      for (const n of readdirSync(d)) {
        const full = join(d, n);
        if (statSync(full).isDirectory()) { if (n !== 'bin' && n !== 'obj') walk(full); continue; }
        const rel = slash(full.slice(base.length + 1));
        const path = `${p.path}/${rel}`;
        if (expected.has(path) || existed.has(slash(full)) || known.test(rel)) continue;
        found.push(path);
      }
    };
    walk(base);
  }
  return found;
}

function main() {
  const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
  let options;
  try {
    options = parseArgs(process.argv.slice(2));
  } catch (error) {
    // BR-11's refusal is the one line; a usage error gets the usage after it.
    const usage = /is not a valid name$/.test(error.message) ? '' : '\nUsage: node scripts/scaffold.mjs <plan|apply> --name <Solution> --subsystems <A>[,<B>] [--api-only <B>] [--no-auth] [--no-sample] [--dir <folder>]';
    fail(EXIT.refused, `${error.message}${usage}`);
  }
  const dir = options.dir ? resolve(process.cwd(), options.dir) : root;
  if (!existsSync(join(root, TEMPLATES))) fail(EXIT.refused, `scaffold: the dotnet-scaffold pack is not installed (no ${TEMPLATES}/ folder)`);
  if (options.subsystems.some((s) => !options.apiOnly.includes(s))) {
    for (const name of WASM_FILES) {
      if (!existsSync(join(root, WASM_TEMPLATES, name))) fail(EXIT.refused, `scaffold: the blazor-wasm-azure pack is not installed (no ${WASM_TEMPLATES}/${name}); a subsystem with a client needs it`);
    }
  }
  if (options.command === 'apply' && holdsSolution(dir)) fail(EXIT.refused, 'scaffold: this folder already holds a solution; the script only starts one');
  const version = sdkVersion(existsSync(dir) ? dir : root);
  if (options.command === 'plan') {
    console.log(JSON.stringify(planFor(options, version.major), null, 2));
    process.exit(EXIT.ok);
  }
  apply(options, root, dir, version);
}

const isMain = process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) main();
