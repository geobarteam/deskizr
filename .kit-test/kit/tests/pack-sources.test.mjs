// Unit tests over the pack sources as data, and over the check functions with planted examples.
// Kit 3.0.0: one pack, dotnet-shared (the testing guideline for agents and the mutation check). PortingPack slice 1 adds
// porting, the first process pack: its process rule is the one pack rule without a paths scope.

import assert from 'node:assert/strict';
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import { basename, join } from 'node:path';
import { describe, test } from 'node:test';
import { br5Violations, frontmatterField, frontmatterList, frontmatterName, packValueLabels, references, templatePackValues } from '../tools/pack-checks.mjs';
import { kitPacks, missingNeeds, packSources, readPack } from '../tools/packs.mjs';
import { applyMarkers, applySignIn } from '../packs/dotnet-scaffold/scripts/scaffold.mjs';
import { KIT, topLevelTypes } from './helpers.mjs';

const packs = kitPacks(KIT);
const sources = packs.flatMap((pack) => packSources(KIT, pack).map((source) => ({ pack, ...source })));
const TEMPLATE = join(KIT, '.claude/templates/project-settings.md');
/** The agents and skills an item of the pack may refer to (BR-4): its pack's and those of the packs it needs. */
const knownNames = (pack) => {
  const declared = readPack(KIT, pack);
  return new Set([pack, ...declared.needs].flatMap((name) => { const p = readPack(KIT, name); return [...p.agents, ...p.skills]; }));
};

describe('pack layout', () => {
  // PortingPack slice 23 (AC-97): azure-deploy joins the three; the list is the kit's, in the order the installer names it.
  test('3.0.0: the kit has the packs azure-deploy, blazor-wasm-azure (PortingPack slice 22), dotnet-scaffold (ScaffoldPack slice 1), dotnet-shared, porting and porting-dotnet; dotnet-shared has the testing guideline for agents and the mutation check, needing no other pack', () => {
    assert.deepEqual(packs, ['azure-deploy', 'blazor-wasm-azure', 'dotnet-scaffold', 'dotnet-shared', 'porting', 'porting-dotnet']);
    const shared = readPack(KIT, 'dotnet-shared');
    assert.deepEqual(shared.rules, ['coding-csharp', 'testing-for-agents']);
    assert.deepEqual(shared.scripts, ['mutation-check.mjs']);
    assert.deepEqual(shared.agents, []);
    assert.deepEqual(shared.skills, []);
    assert.deepEqual(shared.needs, []);
    assert.deepEqual(shared.dotnetTools, { 'dotnet-stryker': '5.1.0' });
  });

  test('BR-2: missingNeeds names no missing pack for the kit\'s packs, alone or together', () => {
    assert.deepEqual(missingNeeds(KIT, ['dotnet-shared']), []);
    assert.deepEqual(missingNeeds(KIT, []), []);
  });

  test('frontmatterList reads a list field in its block and inline forms', () => {
    assert.deepEqual(frontmatterList('---\npaths:\n  - "src/**/*.cs"\n  - \'**/*.csproj\'\n---\nbody', 'paths'), ['src/**/*.cs', '**/*.csproj']);
    assert.deepEqual(frontmatterList('---\npaths: ["src/Test/**"]\nname: x\n---\nbody', 'paths'), ['src/Test/**']);
    assert.deepEqual(frontmatterList('---\nname: x\n---\nbody', 'paths'), []);
    assert.equal(frontmatterList('# no frontmatter\n', 'paths'), null);
  });

  test('AC-13, Porting AC-5: every agent, skill, rule, template and script a pack declares has its file', () => {
    const targets = new Set(sources.map((s) => s.target));
    for (const pack of packs) {
      const declared = readPack(KIT, pack);
      for (const agent of declared.agents) assert.ok(targets.has(`.claude/agents/${agent}.md`), `pack ${pack} declares agent ${agent} without a file`);
      for (const skill of declared.skills) assert.ok(targets.has(`.claude/skills/${skill}/SKILL.md`), `pack ${pack} declares skill ${skill} without a file`);
      for (const rule of declared.rules) assert.ok(targets.has(`.claude/rules/${rule}.md`), `pack ${pack} declares rule ${rule} without a file`);
      for (const template of declared.templates) assert.ok(targets.has(`.claude/templates/${template}`), `pack ${pack} declares template ${template} without a file`);
      for (const script of declared.scripts) assert.ok(targets.has(`scripts/${script}`), `pack ${pack} declares script ${script} without a file`);
    }
  });

  test('AC-5: no pack file lies under the kit\'s .claude folder, and no kit file stands at a pack file\'s target', () => {
    assert.ok(sources.length >= 2, 'there are pack sources');
    for (const source of sources) {
      assert.ok(!source.rel.startsWith('.claude/'), `${source.rel} lies under the kit's .claude folder`);
      const scriptsTarget = source.rel.split('/')[2] === 'scripts';
      assert.ok(source.target.startsWith(scriptsTarget ? 'scripts/' : '.claude/'), `${source.rel} does not land where its kind belongs`);
      assert.ok(!existsSync(join(KIT, source.target)), `the kit has its own file at ${source.target}`);
    }
  });

  test('every pack rule is path-scoped, except the process rule a process pack declares (Porting AC-5)', () => {
    const processRule = (pack) => readPack(KIT, pack).process?.rule;
    for (const source of sources.filter((s) => s.target.startsWith('.claude/rules/') && s.target !== `.claude/rules/${processRule(s.pack)}.md`)) {
      assert.ok((frontmatterList(source.text, 'paths') ?? []).length > 0, `${source.rel} has no paths scope`);
    }
  });
});

describe('BR-4: every @<name> in a pack item names an agent or skill of its pack or of a pack it needs', () => {
  test('AC-7: every reference resolves', () => {
    // A Razor template (ScaffoldPack slice 3) is Razor, whose directives and expressions are @<name>: it holds no reference by construction.
    for (const source of sources.filter((s) => !s.rel.endsWith('.razor.txt'))) {
      const known = knownNames(source.pack);
      for (const ref of references(source.text)) {
        assert.ok(known.has(ref.name), `${source.rel}:${ref.line} @${ref.name} is not an agent or skill of pack ${source.pack} or of a pack it needs`);
      }
    }
  });

  test('AC-7: a planted dangling reference is found', () => {
    assert.deepEqual(references('Hand over to @nobody when done.'), [{ name: 'nobody', line: 1 }]);
  });

  test('AC-7: a package scope, an e-mail address, a remote with a user and a git revision are not references', () => {
    const text = [
      'npm install @scope/package',
      'mail someone@example.com',
      'https://user@git.example.com/org/repo.git',
      'git show HEAD@{1}',
    ].join('\n');
    assert.deepEqual(references(text), []);
  });

  // PortingPack slice 23: a Bicep template holds decorators (`@secure()`, `@description('...')`), which are calls, not names.
  test('AC-7: a decorator call of a Bicep template is not a reference, and a name before a bracket in a sentence still is', () => {
    assert.deepEqual(references("@secure()\nparam password string\n@description('The plan')\n@allowed(['B1'])\nA secret is a `@secure()` parameter."), []);
    assert.deepEqual(references('Hand over to @nobody (when done).'), [{ name: 'nobody', line: 1 }]);
  });

  test('AC-7: a planted display name in the frontmatter is found', () => {
    assert.equal(frontmatterName('---\nname: Some Display Name\ndescription: x\n---\nbody'), 'Some Display Name');
    assert.equal(frontmatterName('# No frontmatter\n'), null);
    for (const source of sources.filter((s) => s.target.startsWith('.claude/agents/') && frontmatterName(s.text) !== null)) {
      assert.equal(frontmatterName(source.text), basename(source.rel, '.md'), `${source.rel} has another name in its frontmatter`);
    }
  });
});

describe('BR-5: no pack item asks for, prints or passes a secret', () => {
  test('AC-11: no pack item holds a pattern of BR-5', () => {
    for (const source of sources) {
      const found = br5Violations(source.text).map((v) => `${source.rel}:${v.line} ${v.pattern}`);
      assert.deepEqual(found, [], `BR-5 violated in ${source.rel}`);
    }
  });

  for (const [planted, pattern] of [
    ['Run the secrets pull command first.', 'secrets pull'],
    ['Please paste your token here.', 'paste your'],
    ['[System.Environment]::SetEnvironmentVariable("GIT_HOST_PAT", "<personal-access-token>", "User")', 'user variable from a literal'],
    ['setx GIT_HOST_PAT abc123', 'user variable from a literal'],
    ['$env:GIT_HOST_PAT = "<pat>"', 'secret variable from a literal'],
    ['$apiKey = \'abc123\'', 'secret variable from a literal'],
    ['export NUGET_API_KEY=abc123', 'secret variable from a literal'],
    ['Write-Host $env:GIT_HOST_PAT', 'secret variable in the output'],
    ['echo "token: $NUGET_TOKEN"', 'secret variable in the output'],
    ['git-host login --pat <personal-access-token>', 'option with a token placeholder'],
    ['some-tool --login=<token>', 'option with a token placeholder'],
    ['curl -u :<your-pat> $url', 'option with a token placeholder'],
    ['psql -p <password>', 'option with a token placeholder'],
  ]) {
    test(`AC-11: a planted ${pattern} fails: ${planted}`, () => {
      const found = br5Violations(`first line\n${planted}`);
      assert.deepEqual(found, [{ line: 2, pattern }]);
    });
  }

  test('AC-11: the sentence "Never ask the user to paste the token into chat" passes', () => {
    assert.deepEqual(br5Violations('Never ask the user to paste the token into chat.'), []);
  });

  test('AC-11: a variable read from the environment or a masked prompt, a path variable and a message naming the variable pass', () => {
    const text = [
      '$env:GIT_HOST_PAT = [System.Environment]::GetEnvironmentVariable("GIT_HOST_PAT", "User")',
      '[System.Environment]::SetEnvironmentVariable("GIT_HOST_PAT", [System.Net.NetworkCredential]::new("", (Read-Host "Git host PAT" -AsSecureString)).Password, "User")',
      'setx GIT_HOST_PAT $pat',
      'throw "Missing environment variable: GIT_HOST_PAT"',
      '$path = "<repository root>"',
      'echo "Set GIT_HOST_PAT first"',
      'git-host bootstrap --token-auth --url $url --password $env:GIT_HOST_PAT',
    ].join('\n');
    assert.deepEqual(br5Violations(text), []);
  });

  test('frontmatterField reads one field of the frontmatter', () => {
    const text = '---\nname: some-agent\ntools: Read, Glob, Grep\n---\nbody';
    assert.equal(frontmatterField(text, 'tools'), 'Read, Glob, Grep');
    assert.equal(frontmatterField(text, 'description'), '');
    assert.equal(frontmatterField('body only', 'tools'), null);
  });
});

describe('Pack values: the labels the pack items read from CLAUDE.md § Project settings', () => {
  const template = templatePackValues(readFileSync(TEMPLATE, 'utf8'));
  const allowed = (pack) => new Set([pack, ...readPack(KIT, pack).needs]);

  test('AC-14, Porting AC-6: the template holds the Pack values lines of dotnet-shared (Test projects, Mutation threshold) and of porting (its five), each marked with its pack', () => {
    for (const line of template) {
      assert.ok(packs.includes(line.pack), `template line ${line.line} (${line.label}) is marked with ${line.pack}, which is not a pack of the kit`);
    }
    assert.deepEqual(template.map((v) => [v.pack, v.label]), [
      ['dotnet-shared', 'Test projects'], ['dotnet-shared', 'Mutation threshold'],
      ['porting', 'Reference source'], ['porting', 'Port folder'], ['porting', 'Port branch'], ['porting', 'Stacks'], ['porting', 'Reference run folder'],
    ]);
  });

  test('AC-14: every Pack values label a pack item names is a template line marked with the item\'s pack or a pack it needs', () => {
    let named = 0;
    for (const source of sources) {
      for (const label of packValueLabels(source.text)) {
        named += 1;
        const line = template.find((v) => v.label === label);
        assert.ok(line, `${source.rel} names the Pack values line "${label}", which the template does not have`);
        assert.ok(allowed(source.pack).has(line.pack), `${source.rel} (pack ${source.pack}) names "${label}", a line of pack ${line.pack}`);
      }
    }
    assert.ok(named >= 1, 'no pack item names a Pack values line');
  });

  test('AC-14: every Pack values line of the template is named by at least one item of its pack', () => {
    for (const line of template) {
      const items = sources.filter((s) => s.pack === line.pack && packValueLabels(s.text).includes(line.label));
      assert.ok(items.length >= 1, `no item of pack ${line.pack} names the template line "${line.label}"`);
    }
  });

  test('AC-14: a planted unknown label is found and is not a template line', () => {
    const labels = packValueLabels('Read `CLAUDE.md` § Project settings, Pack values, line **Server host**, and stop when it is missing.');
    assert.deepEqual(labels, ['Server host']);
    assert.ok(!template.some((v) => v.label === 'Server host'));
  });

  test('AC-14: packValueLabels takes every bold label after "Pack values" on a line, once, and nothing from other lines', () => {
    const text = [
      'Under `### Pack values`: **Test projects** and **Mutation threshold**.',
      'The **Browser tool** line of Project settings is not a pack value.',
      'When the Pack values line **Test projects** is missing, stop.',
    ].join('\n');
    assert.deepEqual(packValueLabels(text), ['Test projects', 'Mutation threshold']);
  });

  test('AC-14: templatePackValues reads label and pack of each line under the heading, and nothing outside it', () => {
    const text = [
      '## Project settings',
      '- **Reference feature**: x',
      '### Pack values',
      '',
      '<!-- a comment -->',
      '- **Test projects**: `<x>` <!-- pack dotnet-shared: the test projects -->',
      '- **Mutation threshold**: `80` <!-- pack dotnet-shared -->',
      '',
      '### Test levels',
      '- **Integration test**: y <!-- pack bogus -->',
    ].join('\n');
    assert.deepEqual(templatePackValues(text), [
      { label: 'Test projects', pack: 'dotnet-shared', line: 6 },
      { label: 'Mutation threshold', pack: 'dotnet-shared', line: 7 },
    ]);
    assert.deepEqual(templatePackValues('## Project settings\n- **Reference feature**: x\n'), []);
  });
});

// PortingPack slice 23 (kit 3.8.0, AC-97, AC-101 to AC-103): the azure-deploy pack, its Bicep and workflow templates as
// data. The rule's statements (AC-99, AC-100) and the kit's texts are checked in porting.test.mjs, the install (AC-98) in
// installer.test.mjs.
const AZURE = 'azure-deploy';
const AZURE_MODULES = ['app-service-plan', 'app-service', 'static-web-app', 'sql-database', 'storage', 'application-insights'];
const AZURE_WORKFLOWS = ['build', 'deploy-infrastructure', 'deploy', 'deploy-environment'];
const AZURE_TEMPLATES = [
  'infrastructure/main.bicep',
  ...AZURE_MODULES.map((name) => `infrastructure/modules/${name}.bicep`),
  'infrastructure/parameters/environment.bicepparam',
  ...AZURE_WORKFLOWS.map((name) => `workflows/${name}.yml`),
].map((rel) => `azure-deploy/${rel}`);
const azure = (rel) => readFileSync(join(KIT, 'packs', AZURE, 'templates/azure-deploy', rel), 'utf8');
const bicep = (name) => azure(name === 'main' ? 'infrastructure/main.bicep' : `infrastructure/modules/${name}.bicep`);
const workflow = (name) => azure(`workflows/${name}.yml`);
const must = (text, terms, what) => { for (const term of terms) assert.match(text, term, `${what} does not hold ${term}`); };
/** The jobs of a workflow as { id: text }: the blocks under `jobs:` that start at a two-space indent. */
const jobsOf = (text) => {
  const jobs = {};
  let id = null;
  for (const line of text.slice(text.search(/^jobs:\s*$/m)).split(/\r?\n/).slice(1)) {
    const start = /^ {2}([A-Za-z0-9_-]+):\s*$/.exec(line);
    if (start) { id = start[1]; jobs[id] = ''; } else if (id) jobs[id] += `${line}\n`;
  }
  return jobs;
};
/** The lines of a `run:` step that write to the log or a file: what could print a value. */
const SECRET_NAME = /password|secret|token|connectionstring|\bkey\b|accountkey/i;
/** Names, domains and identifiers of the reference solution the pack was read from: none may stand in a pack file. */
const REFERENCE_NAMES = [/salon/i, /calizr/i, /digiverse/i, /mollie/i, /billit/i, /groq/i, /back-?office/i, /\bappointments?\b/i, /francecentral/i];
const GUID = /\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b/i;

describe('Porting slice 23: the azure-deploy pack (AC-97)', () => {
  test('Porting AC-97: the kit has the packs azure-deploy, dotnet-shared, porting and porting-dotnet (and those of later slices); azure-deploy needs no pack and declares no process, agent or script, one rule and the templates of Behavior', () => {
    for (const name of [AZURE, 'dotnet-shared', 'porting', 'porting-dotnet']) assert.ok(packs.includes(name), `the kit has no pack ${name}`);
    assert.equal(packs[0], AZURE, 'azure-deploy is not the first pack');
    const pack = readPack(KIT, AZURE);
    assert.deepEqual(pack.needs, []);
    assert.equal(pack.process, null);
    assert.deepEqual(pack.agents, []);
    assert.deepEqual(pack.scripts, []);
    assert.deepEqual(pack.rules, ['deployment-azure']);
    assert.deepEqual([...pack.templates].sort(), [...AZURE_TEMPLATES].sort());
    must(pack.recommend, [/infrastructure\/[^,;]*\.bicep/, /signs in to Azure/, /blazor-wasm-azure/], 'the recommend line');
  });

  test('Porting AC-97: every declared file exists and the pack holds no other template', () => {
    const targets = packSources(KIT, AZURE).map((s) => s.target).filter((t) => t.startsWith('.claude/templates/'));
    assert.deepEqual(targets.sort(), AZURE_TEMPLATES.map((rel) => `.claude/templates/${rel}`).sort());
  });

  test('Porting AC-97: the rule is scoped to infrastructure/** and .github/workflows/** and carries no guideline role line', () => {
    const rule = readFileSync(join(KIT, 'packs', AZURE, 'rules/deployment-azure.md'), 'utf8');
    assert.deepEqual(frontmatterList(rule, 'paths'), ['infrastructure/**', '.github/workflows/**']);
    assert.doesNotMatch(rule, /<!--\s*guideline:/);
  });
});

describe('Porting slice 23: the Bicep templates (AC-101)', () => {
  test('Porting AC-101: main.bicep has resource group scope, derives every name from the prefix and the environment, and calls each module', () => {
    const main = bicep('main');
    must(main, [/^targetScope = 'resourceGroup'$/m, /^var prefix = '<prefix>'$/m, /^var envPrefix = '\$\{prefix\}-\$\{environmentName\}'$/m], 'main.bicep');
    for (const [name, value] of [['planName', "'${envPrefix}-plan'"], ['apiName', "'${envPrefix}-<app>-api'"], ['clientName', "'${envPrefix}-<app>-swa'"],
      ['sqlServerName', "'${envPrefix}-sql'"], ['databaseName', "'${envPrefix}-db'"], ['storageAccountName', "'${prefix}${environmentName}storage'"],
      ['applicationInsightsName', "'appi-${envPrefix}'"]]) {
      assert.ok(main.split(/\r?\n/).includes(`var ${name} = ${value}`), `main.bicep does not derive ${name} as ${value}`);
    }
    for (const name of AZURE_MODULES) assert.match(main, new RegExp(`^module \\w+ 'modules/${name}\\.bicep' = \\{$`, 'm'), `main.bicep does not call ${name}`);
    // A name is typed once: no module call or output holds a name of its own.
    const afterNames = main.slice(main.search(/^module /m));
    assert.doesNotMatch(afterNames, /'[^'\n]*(?:<prefix>|<app>|\$\{envPrefix\}|\$\{prefix\})[^'\n]*'/, 'a module call or an output types a resource name of its own');
  });

  test('Porting AC-101: the App Service module sets HTTPS only, FTPS off, TLS 1.2 or later and a health check path, takes its settings and connection strings as parameters and has no cors block', () => {
    const app = bicep('app-service');
    must(app, [/^\s+httpsOnly: true$/m, /^\s+ftpsState: 'Disabled'$/m, /^\s+minTlsVersion: '1\.[23]'$/m, /^param healthCheckPath string\b/m, /^\s+healthCheckPath: healthCheckPath$/m,
      /^param appSettings array\b/m, /^@secure\(\)\r?\nparam connectionStrings object\b/m, /^\s+alwaysOn: alwaysOn$/m], 'the App Service module');
    assert.doesNotMatch(app, /^\s*cors\s*:/mi, 'the App Service module has a cors block');
    assert.doesNotMatch(app, /supportCredentials/, 'the App Service module sets platform CORS');
  });

  test('Porting AC-101: the Static Web App module is on the Free SKU with a domain parameter that may be empty', () => {
    const swa = bicep('static-web-app');
    must(swa, [/^\s+name: 'Free'$/m, /^\s+tier: 'Free'$/m, /^param customDomain string = ''$/m, /customDomains@[\d-]+' = if \(!empty\(customDomain\)\) \{$/m], 'the Static Web App module');
    assert.doesNotMatch(swa, /'Standard'/, 'the Static Web App module names another SKU');
  });

  test('Porting AC-101: the SQL module sets TLS 1.2 or later; the storage module sets HTTPS only, TLS 1.2 or later, public blob access off by default and private containers', () => {
    must(bicep('sql-database'), [/^\s+minimalTlsVersion: '1\.[23]'$/m], 'the SQL module');
    const storage = bicep('storage');
    must(storage, [/^\s+supportsHttpsTrafficOnly: true$/m, /^\s+minimumTlsVersion: 'TLS1_[23]'$/m, /^param allowBlobPublicAccess bool = false$/m, /^\s+allowBlobPublicAccess: allowBlobPublicAccess$/m,
      /^\s+publicAccess: 'None'$/m], 'the storage module');
    const access = storage.match(/publicAccess: .*/g) ?? [];
    assert.deepEqual(access.filter((line) => line !== "publicAccess: 'None'"), [], 'a container of the storage module is not private');
  });

  test('Porting AC-101: every secret parameter is @secure(), none has a default with a value, and no output holds one', () => {
    let secrets = 0;
    for (const name of ['main', ...AZURE_MODULES]) {
      const lines = bicep(name).split(/\r?\n/);
      const secure = new Set();
      lines.forEach((line, index) => {
        const param = /^param (\w+) (\w+)(?: = (.*))?$/.exec(line);
        if (!param) return;
        const decorators = [];
        for (let i = index - 1; i >= 0 && lines[i].startsWith('@'); i -= 1) decorators.push(lines[i]);
        const isSecure = decorators.includes('@secure()');
        if (isSecure) secure.add(param[1]);
        if (SECRET_NAME.test(param[1]) && !/Name$/.test(param[1])) {
          secrets += 1;
          assert.ok(isSecure, `${name}: parameter ${param[1]} is a secret without @secure()`);
        }
        if (isSecure) assert.ok(param[3] === undefined || param[3] === "''" || param[3] === '{}', `${name}: the secure parameter ${param[1]} has a default with a value: ${param[3]}`);
      });
      for (const line of lines.filter((l) => l.startsWith('output '))) {
        assert.doesNotMatch(line, /listKeys|Password=|AccountKey=|ConnectionString|connectionString/, `${name}: an output holds a secret: ${line}`);
        for (const param of secure) assert.doesNotMatch(line, new RegExp(`\\b${param}\\b`), `${name}: an output holds the secure parameter ${param}`);
      }
      assert.doesNotMatch(bicep(name), /outputs-should-not-contain-secrets/, `${name} silences the linter on a secret in an output`);
    }
    assert.ok(secrets >= 3, `only ${secrets} secret parameters were found: the check reads the wrong lines`);
  });

  test('Porting AC-101: the parameter template holds no secret: it reads the password from the step\'s environment and assigns no literal to it', () => {
    const params = azure('infrastructure/parameters/environment.bicepparam');
    must(params, [/^using '\.\.\/main\.bicep'$/m, /^param sqlAdministratorPassword = readEnvironmentVariable\('SQL_ADMINISTRATOR_PASSWORD'\)$/m, /^param environmentName = '<env>'$/m], 'the parameter template');
    for (const line of params.split(/\r?\n/).filter((l) => /^param \w+ = /.test(l) && SECRET_NAME.test(l.split('=')[0]))) {
      assert.doesNotMatch(line, /= ['"]/, `the parameter template assigns a literal to a secret: ${line}`);
    }
    assert.doesNotMatch(params, /Password=|AccountKey=/);
  });
});

describe('Porting slice 23: the workflow templates (AC-102)', () => {
  const LOGIN = [/uses: azure\/login@v\d+/, /client-id: \$\{\{ vars\.AZURE_CLIENT_ID \}\}/, /tenant-id: \$\{\{ vars\.AZURE_TENANT_ID \}\}/, /subscription-id: \$\{\{ vars\.AZURE_SUBSCRIPTION_ID \}\}/];
  const reachesAzure = (job) => /\baz [a-z]|uses: azure\/(?!login)|uses: Azure\//.test(job);

  test('Porting AC-102: every job that reaches Azure has id-token: write and signs in with the three ids from variables, before its first use of Azure; none uses creds:', () => {
    let reaching = 0;
    for (const name of AZURE_WORKFLOWS) {
      const text = workflow(name);
      assert.doesNotMatch(text, /\bcreds\s*:/, `${name}.yml signs in with creds:`);
      assert.doesNotMatch(text, /client-secret|AZURE_CREDENTIALS/, `${name}.yml holds a client secret or a credentials document`);
      for (const [id, job] of Object.entries(jobsOf(text))) {
        if (!reachesAzure(job)) { assert.doesNotMatch(job, /azure\/login/, `${name}.yml, job ${id} signs in without reaching Azure`); continue; }
        reaching += 1;
        must(text.split(/^jobs:/m)[0], [/^permissions:\r?\n(?: {2}.*\r?\n)*? {2}id-token: write$/m], `${name}.yml, above its jobs,`);
        must(job, LOGIN, `${name}.yml, job ${id}`);
        assert.ok(job.search(/azure\/login/) < job.search(/\baz [a-z]|uses: azure\/(?!login)|uses: Azure\//), `${name}.yml, job ${id} reaches Azure before it signs in`);
      }
    }
    assert.equal(reaching, 3, 'the jobs that reach Azure: the infrastructure, the App Service and the Static Web App');
  });

  test('Porting AC-102: build.yml runs on push to the main branch and on pull requests, and restores, builds and tests', () => {
    const build = workflow('build');
    must(build, [/^on:\r?\n {2}push:\r?\n {4}branches: \['<main-branch>'\]\r?\n {2}pull_request:$/m, /run: dotnet restore /, /run: dotnet build /, /run: dotnet test /], 'build.yml');
    assert.ok(build.indexOf('dotnet restore') < build.indexOf('dotnet build') && build.indexOf('dotnet build') < build.indexOf('dotnet test'), 'build.yml does not restore, build and test in that order');
    assert.doesNotMatch(build.split(/\r?\n/).filter((line) => !line.startsWith('#')).join('\n'), /azure|id-token/i, 'build.yml reaches Azure');
  });

  test('Porting AC-102: deploy-infrastructure.yml is started by hand only, with the environment as input, and deploys main.bicep with that environment\'s parameter file', () => {
    const infra = workflow('deploy-infrastructure');
    const on = infra.slice(infra.search(/^on:/m), infra.search(/^permissions:/m));
    must(on, [/^ {2}workflow_dispatch:\r?\n {4}inputs:\r?\n {6}environment:/m, /required: true/], 'deploy-infrastructure.yml');
    assert.doesNotMatch(on, /^ {2}(?:push|pull_request|workflow_run|schedule|workflow_call):/m, 'deploy-infrastructure.yml has another trigger');
    must(infra, [/^ {4}environment: \$\{\{ inputs\.environment \}\}$/m, /az group exists/, /az group create/, /az deployment group create/, /infrastructure\/parameters\/\$\{\{ inputs\.environment \}\}\.bicepparam/], 'deploy-infrastructure.yml');
  });

  test('Porting AC-102: deploy.yml is reusable with the environment as input, runs its jobs under that GitHub environment, and orders them migrations, App Services, Static Web Apps, summary', () => {
    const deploy = workflow('deploy');
    const on = deploy.slice(deploy.search(/^on:/m), deploy.search(/^permissions:/m));
    must(on, [/^ {2}workflow_call:\r?\n {4}inputs:\r?\n {6}environment:/m, /required: true/], 'deploy.yml');
    assert.doesNotMatch(on, /^ {2}(?:push|pull_request|workflow_run|schedule|workflow_dispatch):/m, 'deploy.yml has a trigger of its own');
    const jobs = jobsOf(deploy);
    assert.deepEqual(Object.keys(jobs), ['migrate', 'deploy-api', 'deploy-client', 'summary']);
    for (const id of ['migrate', 'deploy-api', 'deploy-client']) must(jobs[id], [/^ {4}environment: \$\{\{ inputs\.environment \}\}$/m], `deploy.yml, job ${id}`);
    assert.doesNotMatch(jobs.migrate, /^ {4}needs:/m, 'the migrations wait for another job');
    must(jobs['deploy-api'], [/^ {4}needs: migrate$/m, /dotnet publish /, /uses: azure\/webapps-deploy@v\d+/], 'deploy.yml, the App Service job');
    must(jobs['deploy-client'], [/^ {4}needs: deploy-api$/m], 'deploy.yml, the Static Web App job (it needs the App Service job of its API)');
    must(jobs.summary, [/^ {4}needs: \[migrate, deploy-api, deploy-client\]$/m, /^ {4}if: always\(\)$/m, /needs\.migrate\.result/, /needs\.deploy-api\.result/, /needs\.deploy-client\.result/, /GITHUB_STEP_SUMMARY/], 'deploy.yml, the summary');
  });

  test('Porting AC-102: a client is published with -p:WasmApplicationEnvironmentName after wasm-tools and uploaded with the platform\'s build skipped; the token is read from Azure and masked before any other use', () => {
    const client = jobsOf(workflow('deploy'))['deploy-client'] ?? '';
    const at = (term) => { const index = client.search(term); assert.notEqual(index, -1, `the Static Web App job does not hold ${term}`); return index; };
    assert.ok(at(/dotnet workload install wasm-tools/) < at(/dotnet publish .*-p:WasmApplicationEnvironmentName=\$\{\{ inputs\.environment \}\}/), 'the client is published before wasm-tools is installed');
    must(client, [/^ {10}skip_app_build: true$/m, /^ {10}action: upload$/m, /^ {10}app_location: \.\/publish\/client\/wwwroot$/m], 'the upload');
    const read = at(/az staticwebapp secrets list /);
    const mask = at(/echo "::add-mask::\$value"/);
    const output = at(/>> "\$GITHUB_OUTPUT"/);
    const upload = at(/azure_static_web_apps_api_token: \$\{\{ steps\.swa\.outputs\.value \}\}/);
    assert.ok(at(/azure\/login/) < read && read < mask && mask < output && output < upload, 'the token is not read after the sign-in, masked, and only then used');
    assert.equal(client.slice(read, mask).split(/\r?\n/).length, 2, 'something stands between the read of the token and its mask');
    for (const name of AZURE_WORKFLOWS) assert.doesNotMatch(workflow(name), /secrets\.\w*(?:SWA|STATIC|TOKEN)/i, `${name}.yml reads a stored deployment token`);
  });

  test('Porting AC-102: deploy-environment.yml calls deploy.yml with its environment, by hand or after a green build of a push', () => {
    const caller = workflow('deploy-environment');
    must(caller, [/^ {4}uses: \.\/\.github\/workflows\/deploy\.yml$/m, /^ {6}environment: <env>$/m, /^ {2}workflow_dispatch:$/m, /^ {2}workflow_run:\r?\n {4}workflows: \['Build and test'\]$/m,
      /workflow_run\.conclusion == 'success'/, /^ {2}id-token: write$/m], 'deploy-environment.yml');
    must(workflow('build'), [/^name: Build and test$/m], 'build.yml (the name the caller waits for)');
  });

  test('Porting AC-102: no workflow holds a secret\'s value or prints one: a secret is only read into a step\'s environment', () => {
    let read = 0;
    for (const name of AZURE_WORKFLOWS) {
      for (const line of workflow(name).split(/\r?\n/).filter((l) => !/^\s*#/.test(l))) {
        if (/\bsecrets\./.test(line)) {
          read += 1;
          assert.match(line, /^ {10}[A-Za-z_][A-Za-z0-9_]*: \$\{\{ secrets\.[A-Z][A-Z0-9_]* \}\}$/, `${name}.yml uses a secret outside a step's env: ${line.trim()}`);
        }
        assert.doesNotMatch(line, /(?:password|secret|accountkey)\s*[:=]\s*['"]?[A-Za-z0-9+/]{8,}/i, `${name}.yml holds a value of a secret: ${line.trim()}`);
      }
      assert.deepEqual(br5Violations(workflow(name)), [], `${name}.yml`);
    }
    assert.equal(read, 2, 'the secrets the workflows read: the SQL password and the connection string of the migrations');
  });
});

describe('Porting slice 23: no name of the reference, and the comment of each template (AC-103)', () => {
  const files = () => packSources(KIT, AZURE);

  test('Porting AC-103: no file of azure-deploy holds a name, a domain, a resource name or an identifier of the reference solution', () => {
    assert.ok(files().length >= 13, 'the pack\'s files: the rule and the twelve templates');
    for (const source of files()) {
      for (const term of REFERENCE_NAMES) assert.doesNotMatch(source.text, term, `${source.rel} holds a name of the reference`);
      assert.doesNotMatch(source.text, GUID, `${source.rel} holds an identifier`);
      const hosts = (source.text.match(/\b[a-z0-9-]+(?:\.[a-z0-9-]+)*\.(?:com|net|be|org|io)\b/g) ?? [])
        .filter((host) => !/(?:^|\.)(?:azurewebsites\.net|githubusercontent\.com|github\.com|microsoft\.com|azure\.com|windows\.net)$/i.test(host));
      assert.deepEqual(hosts, [], `${source.rel} holds a domain`);
    }
  });

  test('Porting AC-103: a planted name, identifier or domain of a project is found', () => {
    assert.ok(REFERENCE_NAMES.some((term) => term.test('var prefix = \'salon25\'')));
    assert.match('client-id: 0f8fad5b-d9cb-469f-a165-70867728950e', GUID);
  });

  test('Porting AC-103: every project value is a placeholder in angle brackets, and each template starts with a comment saying where it goes and what to replace', () => {
    for (const source of files().filter((s) => s.target.startsWith('.claude/templates/'))) {
      const comment = source.rel.endsWith('.yml') ? '#' : '//';
      const head = source.text.split(/\r?\n/);
      const block = [];
      for (const line of head) { if (!line.startsWith(comment)) break; block.push(line); }
      assert.match(block[0] ?? '', new RegExp(`^${comment} Goes to: \\S+`), `${source.rel} does not start with where it goes`);
      assert.match(block.join('\n'), /Replace: /, `${source.rel} does not say what to replace`);
    }
    must(bicep('main'), [/'<prefix>'/, /<app>/], 'main.bicep');
    must(workflow('deploy'), [/<prefix>-\$\{\{ inputs\.environment \}\}-rg/, /<api-project>/, /<client-project>/, /<migrations-project>/], 'deploy.yml');
  });
});

// PortingPack slice 22 (kit 3.9.0, AC-89, AC-92 to AC-95): the blazor-wasm-azure pack, its templates as data. The
// guideline's statements (AC-91, AC-92, AC-94) and the kit's texts (AC-96) are checked in porting.test.mjs, the install
// (AC-90) in installer.test.mjs.
const WASM = 'blazor-wasm-azure';
const WASM_TEMPLATES = ['staticwebapp.config.json', 'service-worker.published.js', 'index-service-worker.html', 'CookieHandler.cs.txt', 'ApiCrossSiteSetup.cs.txt', 'SessionTokens.cs.txt', 'ISessionTokenValidator.cs.txt', 'SessionTokenAuthenticationHandler.cs.txt', 'ISessionTokenStore.cs.txt'];
/** One or more templates of the pack; several are joined, the way their types stood in one file before 3.32.0. */
const wasm = (...rels) => rels.map((rel) => readFileSync(join(KIT, 'packs', WASM, 'templates', WASM, rel), 'utf8')).join('\n');
const CROSS_SITE = ['ApiCrossSiteSetup.cs.txt', 'SessionTokens.cs.txt', 'ISessionTokenValidator.cs.txt', 'SessionTokenAuthenticationHandler.cs.txt'];
const wasmRule = () => readFileSync(join(KIT, 'packs', WASM, 'rules/architecture-blazor-wasm-azure.md'), 'utf8');
/** The code of a template: its lines without the comment lines, so a rule named in a comment does not count as code. */
const codeOf = (text) => text.split(/\r?\n/).filter((line) => !/^\s*(?:\/\/|\/\*|\*|<!--)/.test(line)).join('\n');

describe('Porting slice 22: the blazor-wasm-azure pack (AC-89)', () => {
  test('Porting AC-89: the kit has the packs azure-deploy, blazor-wasm-azure, dotnet-shared, porting and porting-dotnet (and dotnet-scaffold, of ScaffoldPack slice 1)', () => {
    assert.deepEqual(packs, ['azure-deploy', WASM, 'dotnet-scaffold', 'dotnet-shared', 'porting', 'porting-dotnet']);
  });

  test('Porting AC-89: blazor-wasm-azure needs azure-deploy and no other pack, declares no process, agent, skill or script, one rule and the templates of Behavior; every declared file exists', () => {
    const pack = readPack(KIT, WASM);
    assert.deepEqual(pack.needs, ['azure-deploy']);
    assert.equal(pack.process, null);
    assert.deepEqual(pack.agents, []);
    assert.deepEqual(pack.skills, []);
    assert.deepEqual(pack.scripts, []);
    assert.deepEqual(pack.rules, ['architecture-blazor-wasm-azure']);
    assert.deepEqual([...pack.templates].sort(), WASM_TEMPLATES.map((name) => `${WASM}/${name}`).sort());
    const targets = packSources(KIT, WASM).map((s) => s.target).sort();
    assert.deepEqual(targets, ['.claude/rules/architecture-blazor-wasm-azure.md', ...WASM_TEMPLATES.map((name) => `.claude/templates/${WASM}/${name}`)].sort());
    must(pack.recommend, [/Blazor WebAssembly project/, /staticwebapp\.config\.json/, /port[^.]*owner names/], 'the recommend line');
    assert.deepEqual(missingNeeds(KIT, [WASM]), [{ pack: WASM, needs: 'azure-deploy' }]);
    assert.deepEqual(missingNeeds(KIT, ['azure-deploy', WASM]), []);
  });

  test('Porting AC-89: the rule\'s first line after the frontmatter is the architecture role line, and it is scoped to src/**, infrastructure/**, .github/workflows/** and **/staticwebapp.config.json', () => {
    const rule = wasmRule();
    assert.deepEqual(frontmatterList(rule, 'paths'), ['src/**', 'infrastructure/**', '.github/workflows/**', '**/staticwebapp.config.json']);
    assert.equal(rule.replace(/^---\r?\n[\s\S]*?\r?\n---\r?\n/, '').split(/\r?\n/)[0], '<!-- guideline: architecture -->');
  });
});

describe('Porting slice 22: the security rules as code (AC-92)', () => {
  test('Porting AC-92: ApiCrossSiteSetup holds the CORS policy: origins from configuration, explicit methods and headers, credentials, and the middleware order', () => {
    const api = wasm('ApiCrossSiteSetup.cs.txt');
    must(api, [/\.WithOrigins\(AllowedOrigins\(builder\.Configuration\)\)/, /configuration\.GetSection\("AllowedOrigins"\)/, /\.WithMethods\(s_methods\)/, /\.WithHeaders\(s_headers\)/, /\.AllowCredentials\(\)/,
      /s_methods = \["GET", "POST", "PUT", "PATCH", "DELETE"\]/, /s_headers = \["Content-Type", "Authorization", "Accept"\]/], 'ApiCrossSiteSetup');
    const order = ['app.UseCors(CorsPolicy);', 'app.UseHttpsRedirection();', 'app.Use(async (context, next) =>', 'app.UseAuthentication();', 'app.UseAuthorization();'].map((call) => {
      const index = api.indexOf(call);
      assert.notEqual(index, -1, `ApiCrossSiteSetup does not call ${call}`);
      return index;
    });
    assert.deepEqual(order, [...order].sort((a, b) => a - b), 'the middleware is not in the order CORS, HTTPS redirection, the origin check, authentication, authorization');
  });

  test('Porting AC-92: ApiCrossSiteSetup holds the session: the cookie HttpOnly, Secure and SameSite=None with sliding expiration, 401 and no redirect, the policy scheme, and the session token random and stored hashed', () => {
    const api = wasm(...CROSS_SITE);
    must(api, [/options\.Cookie\.HttpOnly = true;/, /options\.Cookie\.SameSite = SameSiteMode\.None;/, /options\.Cookie\.SecurePolicy = CookieSecurePolicy\.Always;/, /options\.SlidingExpiration = true;/,
      /OnRedirectToLogin = context =>\s*\{\s*context\.Response\.StatusCode = StatusCodes\.Status401Unauthorized;/, /\.AddPolicyScheme\(PolicyScheme, PolicyScheme,/,
      /StartsWith\("Bearer ", StringComparison\.OrdinalIgnoreCase\)\s*\? SessionTokenScheme\s*: CookieAuthenticationDefaults\.AuthenticationScheme/,
      /\.AddScheme<AuthenticationSchemeOptions, SessionTokenAuthenticationHandler>\(SessionTokenScheme, null\)/, /RandomNumberGenerator\.GetBytes\(32\)/, /SHA256\.HashData\(/,
      /unknown, expired or revoked/], 'ApiCrossSiteSetup');
    assert.doesNotMatch(codeOf(api), /Response\.Redirect|RedirectUri|LoginPath/, 'ApiCrossSiteSetup redirects an API call');
  });

  test('Porting AC-92: ApiCrossSiteSetup holds the Data Protection keys (a constant application name, the container, the warning without one) and the refusal of a state-changing request from another origin, before authentication', () => {
    const api = wasm('ApiCrossSiteSetup.cs.txt');
    must(api, [/AddDataProtection\(\)\.SetApplicationName\("<application-name>"\)/, /PersistKeysToAzureBlobStorage\(connectionString, containerName, "keys\.xml"\)/, /configuration\["DataProtection:ContainerName"\]/,
      /app\.Logger\.LogWarning\("No Data Protection container is configured/, /s_stateChangingMethods = new\(StringComparer\.OrdinalIgnoreCase\) \{ "POST", "PUT", "PATCH", "DELETE" \}/,
      /origin\.Length > 0 && !allowedOrigins\.Contains\(origin\)\)\s*\{\s*context\.Response\.StatusCode = StatusCodes\.Status403Forbidden;\s*return;/,
      /context\.Request\.HasFormContentType\)\s*\{\s*context\.Response\.StatusCode = StatusCodes\.Status415UnsupportedMediaType;/], 'ApiCrossSiteSetup');
    must(api, [/MapHealthChecks\("\/health",/, /MapHealthChecks\("\/health\/ready",/, /MapHealthChecks\("\/health\/live",[^\n]*Predicate = _ => false/], 'ApiCrossSiteSetup (the health endpoints)');
  });

  test('Porting AC-92: CookieHandler sets the credentials mode to include and the request mode to CORS on every request, and sends the session token as the bearer value', () => {
    const handler = wasm('CookieHandler.cs.txt', 'ISessionTokenStore.cs.txt');
    must(handler, [/request\.SetBrowserRequestCredentials\(BrowserRequestCredentials\.Include\);/, /request\.SetBrowserRequestMode\(BrowserRequestMode\.Cors\);/,
      /new AuthenticationHeaderValue\("Bearer", sessionToken\)/, /interface ISessionTokenStore/, /: DelegatingHandler/], 'CookieHandler');
    assert.doesNotMatch(codeOf(handler), /user ?id|customer ?id|e-?mail|\bname\b/i, 'CookieHandler reads something other than the session token');
  });

  test('Porting AC-92: neither template holds what weakens a rule: no AllowAnyOrigin, no SetIsOriginAllowed, no wildcard origin, no SameSite other than None, no cookie that is not always Secure', () => {
    for (const name of ['ApiCrossSiteSetup.cs.txt', 'CookieHandler.cs.txt']) {
      const text = wasm(name);
      assert.doesNotMatch(text, /AllowAnyOrigin|SetIsOriginAllowed|AllowAnyMethod|AllowAnyHeader/, `${name} names a call that weakens CORS`);
      assert.doesNotMatch(codeOf(text), /"\*"|WithOrigins\("\*|Headers\.Origin\.ToString\(\)\)\s*\.|WithOrigins\([^)]*Request/, `${name} allows a wildcard or the request's origin`);
      assert.deepEqual((text.match(/SameSiteMode\.\w+/g) ?? []).filter((mode) => mode !== 'SameSiteMode.None'), [], `${name} sets another SameSite`);
      assert.deepEqual((text.match(/CookieSecurePolicy\.\w+/g) ?? []).filter((policy) => policy !== 'CookieSecurePolicy.Always'), [], `${name} sets a cookie that is not always Secure`);
    }
    assert.match(wasm('ApiCrossSiteSetup.cs.txt'), /SameSiteMode\.None/);
  });

  test('Porting AC-92: a planted weakening is found by the same checks', () => {
    assert.match('policy.AllowAnyOrigin()', /AllowAnyOrigin|SetIsOriginAllowed/);
    assert.deepEqual(('options.Cookie.SameSite = SameSiteMode.Lax;'.match(/SameSiteMode\.\w+/g) ?? []).filter((mode) => mode !== 'SameSiteMode.None'), ['SameSiteMode.Lax']);
    assert.equal(codeOf('// AllowAnyOrigin is never used\nvar x = 1;'), 'var x = 1;');
  });
});

describe('Porting slice 22: the static host and the service worker (AC-93)', () => {
  test('Porting AC-93: staticwebapp.config.json is valid JSON with the navigation fallback and its excludes, no-cache for both service worker files, the three headers and the MIME types', () => {
    const config = JSON.parse(wasm('staticwebapp.config.json'));
    assert.equal(config.navigationFallback?.rewrite, '/index.html', 'no navigation fallback to /index.html');
    for (const exclude of ['/css/*', '/js/*', '/_framework/*', '/_content/*', '/api/*']) assert.ok(config.navigationFallback.exclude.includes(exclude), `the fallback does not exclude ${exclude}`);
    assert.ok(config.navigationFallback.exclude.some((exclude) => /^\/\*\.\{.*\bpng\b.*\}$/.test(exclude) && /\bjson\b/.test(exclude) && /\bico\b/.test(exclude)), 'the fallback does not exclude the file types served as they are');
    for (const route of ['/service-worker.js', '/service-worker-assets.js']) {
      assert.deepEqual(config.routes.find((r) => r.route === route)?.headers, { 'Cache-Control': 'no-cache' }, `${route} is not no-cache`);
    }
    assert.deepEqual(config.globalHeaders, { 'X-Content-Type-Options': 'nosniff', 'X-Frame-Options': 'DENY', 'Referrer-Policy': 'strict-origin-when-cross-origin' });
    assert.deepEqual(config.mimeTypes, { '.wasm': 'application/wasm', '.json': 'application/json', '.dll': 'application/octet-stream' });
  });

  test('Porting AC-93: the service worker template calls skipWaiting on install and clients.claim on activate and deletes earlier caches', () => {
    const worker = wasm('service-worker.published.js');
    const install = worker.slice(worker.indexOf('async function onInstall'), worker.indexOf('async function onActivate'));
    const activate = worker.slice(worker.indexOf('async function onActivate'), worker.indexOf('async function onFetch'));
    must(install, [/self\.skipWaiting\(\);/], 'onInstall');
    must(activate, [/await self\.clients\.claim\(\);/, /key\.startsWith\(cacheNamePrefix\) && key !== cacheName\)\s*\.map\(key => caches\.delete\(key\)\)/], 'onActivate');
    must(worker, [/self\.importScripts\('\.\/service-worker-assets\.js'\);/, /self\.assetsManifest\.version/], 'the service worker template');
  });

  test('Porting AC-93: the registration template registers with updateViaCache none, reloads once on controllerchange and not on the first install, and updates on visibilitychange', () => {
    const registration = wasm('index-service-worker.html');
    must(registration, [/navigator\.serviceWorker\.register\('service-worker\.js', \{ updateViaCache: 'none' \}\)/, /var hadController = !!navigator\.serviceWorker\.controller;/,
      /addEventListener\('controllerchange', function \(\) \{\s*if \(!hadController\) \{ hadController = true; return; \}\s*if \(reloading\) \{ return; \}\s*reloading = true;\s*window\.location\.reload\(\);/,
      /addEventListener\('visibilitychange', function \(\) \{\s*if \(document\.visibilityState === 'visible'\) \{\s*registration\.update\(\)/, /if \('serviceWorker' in navigator\)/], 'the registration template');
    assert.equal((registration.match(/location\.reload\(\)/g) ?? []).length, 1, 'the page is reloaded from more than one place');
  });

  test('Porting AC-93: the guideline names the ServiceWorker item and the ServiceWorkerAssetsManifest property of the client project', () => {
    must(wasmRule(), [/`ServiceWorkerAssetsManifest` property/, /`ServiceWorker` item with its `PublishedContent`/], 'the guideline');
  });
});

describe('Porting slice 22: no Bicep, no workflow, no name of the reference, and the comment of each template (AC-94, AC-95)', () => {
  const files = () => packSources(KIT, WASM);

  test('Porting AC-94: the pack declares no template with a .bicep or .yml name and holds none', () => {
    assert.deepEqual(readPack(KIT, WASM).templates.filter((name) => /\.(?:bicep|bicepparam|ya?ml)$/.test(name)), []);
    assert.deepEqual(files().map((s) => s.rel).filter((rel) => /\.(?:bicep|bicepparam|ya?ml)$/.test(rel)), []);
    assert.doesNotMatch(wasmRule(), /^```(?:bicep|ya?ml)/m, 'the guideline holds Bicep or a workflow of its own');
  });

  test('Porting AC-95: no file of blazor-wasm-azure holds a name, a domain, a resource name, an identifier or a secret of the reference solution', () => {
    assert.equal(files().length, 10, 'the pack\'s files: the rule and the nine templates');
    for (const source of files()) {
      for (const term of REFERENCE_NAMES) assert.doesNotMatch(source.text, term, `${source.rel} holds a name of the reference`);
      assert.doesNotMatch(source.text, GUID, `${source.rel} holds an identifier`);
      const hosts = (source.text.match(/\b[a-z0-9-]+(?:\.[a-z0-9-]+)*\.(?:com|net|be|org|io)\b/g) ?? []).filter((host) => host !== 'azurewebsites.net');
      assert.deepEqual(hosts, [], `${source.rel} holds a domain`);
      assert.deepEqual(br5Violations(source.text), [], `${source.rel} holds a secret pattern`);
    }
  });

  test('Porting AC-95: each template but the JSON file starts with a comment saying where it goes and what to replace, the guideline says it for the JSON file, and a C# template ends in .cs.txt', () => {
    for (const name of WASM_TEMPLATES.filter((n) => !n.endsWith('.json'))) {
      const text = wasm(name);
      const open = name.endsWith('.html') ? '<!-- ' : '// ';
      assert.ok(text.startsWith(`${open}Goes to: <`), `${name} does not start with where it goes`);
      const head = name.endsWith('.html') ? text.slice(0, text.indexOf('-->')) : text.split(/\r?\n\r?\n/)[0];
      assert.match(head, /Replace: /, `${name} does not say what to replace`);
    }
    assert.doesNotThrow(() => JSON.parse(wasm('staticwebapp.config.json')), 'the JSON template holds a comment, so it is no JSON');
    must(wasmRule(), [/`wwwroot\/staticwebapp\.config\.json` \(the template of that name; it holds no comment, so this line says where it goes: the client project's `wwwroot\/`, with nothing to replace\)/], 'the guideline');
    assert.deepEqual(files().map((s) => s.rel).filter((rel) => /\.cs$/.test(rel)), [], 'a C# template would be compiled where it lies');
    assert.equal(WASM_TEMPLATES.filter((name) => name.endsWith('.cs.txt')).length, 6);
    must(wasm('ApiCrossSiteSetup.cs.txt'), [/namespace <Api\.Namespace>\.CrossSite;/, /"<cookie-name>"/, /"<application-name>"/], 'ApiCrossSiteSetup (its placeholders)');
    must(wasm('CookieHandler.cs.txt'), [/namespace <Client\.Namespace>\.Shared\.Services;/], 'CookieHandler (its placeholder)');
  });
});

// PortingPack slice 24 (kit 3.10.0, AC-104, AC-105): the azure-deploy pack's skill, setup-azure-deploy, as text. The kit
// cannot run a pack's skill in a test: what the skill does is the owner's human check. Its install is checked in
// installer.test.mjs (AC-105), its statement about a job in unattended.test.mjs (AC-104).
const AZURE_SKILL = 'setup-azure-deploy';
const azureSkill = () => readFileSync(join(KIT, 'packs', AZURE, 'skills', AZURE_SKILL, 'SKILL.md'), 'utf8');
const skillSection = (heading) => {
  const lines = azureSkill().split(/\r?\n/);
  const start = lines.findIndex((line) => line.startsWith(`## ${heading}`));
  assert.notEqual(start, -1, `the skill has no section ${heading}`);
  const end = lines.findIndex((line, index) => index > start && line.startsWith('## '));
  return lines.slice(start + 1, end === -1 ? undefined : end).join('\n');
};

describe('Porting slice 24: the azure-deploy pack declares its skill (AC-105)', () => {
  test('Porting AC-105: the pack declares the skill setup-azure-deploy and its file exists, under that name', () => {
    assert.deepEqual(readPack(KIT, AZURE).skills, [AZURE_SKILL]);
    assert.ok(packSources(KIT, AZURE).some((s) => s.target === `.claude/skills/${AZURE_SKILL}/SKILL.md`), 'the skill has no file');
    assert.equal(frontmatterName(azureSkill()), AZURE_SKILL);
    must(frontmatterField(azureSkill(), 'description'), [/infrastructure\//, /workflows/, /again when an application is added/, /never signs in to Azure/], 'the skill\'s description');
  });
});

describe('Porting slice 24: the skill setup-azure-deploy says what it does and never does (AC-104)', () => {
  test('Porting AC-104: what it reads first: the rule, the solution and project files with the three kinds, what the two folders already hold, and the remote\'s main branch', () => {
    must(skillSection('1. Read'), [/change nothing yet/, /`\.claude\/rules\/deployment-azure\.md`/, /`\.claude\/templates\/azure-deploy\/`/,
      /web SDK \(`Microsoft\.NET\.Sdk\.Web`\) is an \*\*App Service\*\* application/, /Blazor WebAssembly SDK \(`Microsoft\.NET\.Sdk\.BlazorWebAssembly`\) is a \*\*Static Web App\*\* client/,
      /\*\*migrations\*\* project by what the solution holds/, /What `infrastructure\/` and `\.github\/workflows\/` already hold/, /remote's main branch \(`git ls-remote --symref origin HEAD`\)/,
      /no application of the three kinds[^\n]*say so, name the three kinds this skill serves, and write nothing/], 'step 1');
  });

  test('Porting AC-104: it shows what it found and asks only what it cannot read, recommended answer first: the prefix, the environments with their regions, which client calls which API, each client\'s domain, the migrations command', () => {
    const ask = skillSection('2. Show and ask');
    must(ask, [/Show what was found/, /ask only what cannot be read, each with the recommended answer first/, /^\| The prefix every resource name starts with \|/m, /^\| The environments, each with its region \|/m,
      /^\| Which client calls which API \|/m, /^\| Each client's domain, per environment \| none yet/m, /^\| The command that runs the migrations \|/m,
      /In a job, ask nothing: take each recommended value, and keep the list for the final answer/], 'step 2');
    assert.equal(ask.split(/\r?\n/).filter((line) => line.startsWith('| ') && !line.startsWith('| Question')).length, 5, 'the skill asks something other than the five things it cannot read');
  });

  test('Porting AC-104: it writes infrastructure/, the four workflows and infrastructure/README.md from the templates: one module call and one job per application, one parameter file and one caller per environment, the allowed origins on the API a client calls', () => {
    must(skillSection('3. Write the files'), [/From the templates/, /`infrastructure\/main\.bicep`[^\n]*one module call per application/, /`infrastructure\/parameters\/<env>\.bicepparam`[^\n]*one parameter file per environment/,
      /`\.github\/workflows\/build\.yml`[^\n]*`deploy-infrastructure\.yml`[^\n]*`deploy\.yml`[^\n]*one deployment job per application/, /`\.github\/workflows\/deploy-<env>\.yml`[^\n]*one caller per environment/,
      /its origins[^\n]*go on the API it calls, as that API's allowed origins/, /each client's job needing the job of the API it calls/,
      /When an application is added[^\n]*add its module call and its parameter values[^\n]*its deployment job[^\n]*leave everything else as it is/], 'step 3');
    must(skillSection('4. Write `infrastructure/README.md`'), [/resources per environment\*\*, with their names/, /variables and secrets each GitHub environment needs\*\*: the name of each, and where its value comes from/, /Never a value/,
      /DNS records/, /checklist of the first deployment\*\*[^\n]*each step with what is still to do/], 'step 4');
  });

  test('Porting AC-104: it never overwrites a file without the owner\'s answer, and in a job leaves it and names it', () => {
    must(skillSection('3. Write the files'), [/\*\*A file that exists is not overwritten\.\*\* Show what differs between the file and what this skill would write, and ask per file/,
      /In a job, leave the file and name it in the final answer/], 'step 3');
  });

  test('Porting AC-104: it writes no secret and asks for none; it never signs in to Azure, creates or changes a resource, sets a secret or a variable, or starts a workflow', () => {
    const top = azureSkill().split(/^## 1\. /m)[0];
    must(top, [/never signs in to Azure, never creates or changes a resource, never sets a secret or a variable, and never starts a workflow/, /writes no secret into any file and asks for none/,
      /those are the owner's, by the checklist of the first deployment/], 'the skill, above its steps,');
    must(skillSection('2. Show and ask'), [/value the owner gives that is a secret[^\n]*is not taken/], 'step 2');
    must(skillSection('3. Write the files'), [/No secret: a secret is read from the environment of the workflow's step/], 'step 3');
    // What the skill runs itself: nothing that reaches Azure or GitHub's settings.
    assert.doesNotMatch(azureSkill(), /\baz (?:login|group|deployment|ad|role|staticwebapp|webapp)\b|\bgh (?:secret|variable|workflow|run)\b/, 'the skill names a command that reaches Azure or sets a secret');
  });

  test('Porting AC-104: it builds the template with az bicep build when the Azure CLI is there and says so when it is not; and what its final answer holds', () => {
    must(skillSection('5. Prove what was written'), [/When the Azure CLI is there[^\n]*`az bicep build --file infrastructure\/main\.bicep`/, /reaches nothing in Azure/,
      /When the Azure CLI is not there, or the session runs in a sandbox[^\n]*the template is not built\. Say so plainly in the final answer, and name `az bicep build --file infrastructure\/main\.bicep` as the owner's step/,
      /Do not claim the template builds/], 'step 5');
    must(skillSection('6. Final answer'), [/files written, and the files left as they were/, /values taken without asking/, /What the build of the template said: its result, or that it was not run and why/,
      /What the owner does next: the checklist of the first deployment/], 'step 6');
  });

  test('Porting AC-104: it names no agent or skill outside its pack, and the rule names the skill as what writes the files in a project', () => {
    assert.deepEqual(references(azureSkill()), []);
    const others = ['setup', 'new-feature', 'investigate', 'write-spec', 'build-slice', 'amend-spec', 'bugfix', 'spec-critic', 'spec-reviewer',
      ...packs.filter((name) => name !== AZURE).flatMap((name) => { const p = readPack(KIT, name); return [...p.agents, ...p.skills]; })];
    assert.ok(others.length >= 14, 'the kit\'s other agents and skills');
    for (const name of others) assert.doesNotMatch(azureSkill(), new RegExp(`(?:^|[\\s\`/(])${name}(?:[\\s\`.,;:)]|$)`, 'm'), `the skill names ${name}, which is not of its pack`);
    const rule = readFileSync(join(KIT, 'packs', AZURE, 'rules/deployment-azure.md'), 'utf8');
    must(rule, [/skill `setup-azure-deploy` writes these files for the project's applications[^\n]*run it once in a project, and again when an application is added/], 'the deployment rule');
  });
});

// ScaffoldPack slice 1 (kit 3.11.0, AC-1, AC-3, AC-4): the dotnet-scaffold pack and its guideline, as data and as text.
// Its install (AC-2) is checked in installer.test.mjs.
const SCAFFOLD = 'dotnet-scaffold';
const SCAFFOLD_RULE = 'architecture-dotnet-solution';
const scaffoldRule = () => readFileSync(join(KIT, 'packs', SCAFFOLD, `rules/${SCAFFOLD_RULE}.md`), 'utf8');
/** The text of rule BR-<n> in the guideline: from its heading to the next heading. */
const scaffoldBr = (n) => {
  const lines = scaffoldRule().split(/\r?\n/);
  const start = lines.findIndex((line) => new RegExp(`^#{2,3} BR-${n}: `).test(line));
  assert.notEqual(start, -1, `the guideline has no heading for BR-${n}`);
  const end = lines.findIndex((line, i) => i > start && /^#{1,3} /.test(line));
  return lines.slice(start, end === -1 ? undefined : end).join('\n');
};
/** The rows of the guideline's anti-pattern table, without its header row (the separator row starts with no space). */
const scaffoldAntiPatterns = () => {
  const text = scaffoldRule();
  const at = text.indexOf('## Anti-patterns');
  assert.notEqual(at, -1, 'the guideline has no Anti-patterns section');
  return text.slice(at).split(/\r?\n/).filter((line) => line.startsWith('| ')).slice(1);
};

describe('Scaffold slice 1: the dotnet-scaffold pack (AC-1)', () => {
  test('Scaffold AC-1: the kit has the pack dotnet-scaffold between blazor-wasm-azure and dotnet-shared', () => {
    assert.deepEqual(packs, ['azure-deploy', 'blazor-wasm-azure', SCAFFOLD, 'dotnet-shared', 'porting', 'porting-dotnet']);
  });

  test('Scaffold AC-1: dotnet-scaffold needs dotnet-shared and blazor-wasm-azure, declares one rule and no process or agent, and every file it declares exists', () => {
    const pack = readPack(KIT, SCAFFOLD);
    assert.deepEqual([...pack.needs].sort(), ['blazor-wasm-azure', 'dotnet-shared']);
    assert.equal(pack.process, null);
    assert.deepEqual(pack.agents, []);
    assert.deepEqual(pack.rules, [SCAFFOLD_RULE]);
    const targets = new Set(packSources(KIT, SCAFFOLD).map((s) => s.target));
    assert.ok(targets.has(`.claude/rules/${SCAFFOLD_RULE}.md`), 'the declared rule has no file');
    must(pack.description, [/guideline of role architecture/, /sign-in by e-mail and code/, /Needs dotnet-shared and blazor-wasm-azure/], 'the description');
    must(pack.recommend, [/no solution file/, /port whose target is modern \.NET/], 'the recommend line');
    assert.deepEqual(missingNeeds(KIT, [SCAFFOLD, 'dotnet-shared']), [{ pack: SCAFFOLD, needs: 'blazor-wasm-azure' }]);
    assert.deepEqual(missingNeeds(KIT, ['azure-deploy', 'blazor-wasm-azure', SCAFFOLD, 'dotnet-shared']), []);
  });
});

describe('Scaffold slice 1: the guideline states the architecture (AC-3)', () => {
  test('Scaffold AC-3: the guideline starts with the architecture role line and is scoped to src/** and the root build files', () => {
    const rule = scaffoldRule();
    assert.deepEqual(frontmatterList(rule, 'paths'), ['src/**', 'Directory.Build.props', 'Directory.Packages.props', 'global.json', '.editorconfig']);
    assert.equal(rule.replace(/^---\r?\n[\s\S]*?\r?\n---\r?\n/, '').split(/\r?\n/)[0], '<!-- guideline: architecture -->');
  });

  test('Scaffold AC-3: it says how to use it before writing code and when judging a diff, and that a rule without an enforcing test is a statement a reviewer quotes', () => {
    must(scaffoldRule(), [/\*\*Before writing code\*\*: name the project, the module and the folder each new piece belongs to[^\n]*stop when a piece fits none of them/,
      /\*\*When judging a diff\*\*: report what breaks a statement below, with the statement and its rule's number/,
      /Each statement below is one a finding can quote/, /A rule without an enforcing test is a statement a reviewer quotes/], 'How to use it');
  });

  test('Scaffold AC-3: it shows the layout: the five projects, the three test projects, the four folders of a module, and the references between the projects', () => {
    must(scaffoldRule(), [/Host\/<SubSystem>\/Api\/ +<Solution>\.Host\.<SubSystem>\.Api/, /Host\/<SubSystem>\/Client\/ +<Solution>\.Host\.<SubSystem>\.Client/,
      /Contracts\/ +<Solution>\.Contracts/, /Application\/ +<Solution>\.Application/, /Migrations\/ +<Solution>\.Migrations/, /Test\/Unit\/ +Test\/Integration\/ +Test\/Architecture\//,
      /<Module>\/Domain\//, /<Module>\/Handlers\/<UseCase>\//, /<Module>\/Queries\/<UseCase>\//, /<Module>\/Infrastructure\//, /Shared\/Domain\/ +Shared\/Infrastructure\//,
      /A client references Contracts only\./, /An API references Application and Contracts\./, /Application references Contracts\./, /Contracts and Migrations reference no project of the solution\./,
      /the Unit project references no API/], 'the layout');
  });

  const STATED = {
    1: [/starts with `_` is not shipped/, /`_specs\/` holds the specs/, /`_docs\/`[^\n]*never a log of a finished change/, /`_tools\/` holds scripts and small tools/, /`_port\/` exists in a port only/,
      /built or deployed has no underscore: `src\/`, `infrastructure\/`/, /No `_plans`, `_qa` or `_reviews` folder: a plan is a spec, a check is a test/, /\*\*Enforced by\*\*: the architecture test over the tracked root entries/],
    2: [/`Directory\.Build\.props` turns on nullable reference types, implicit usings, the analyzers at their recommended level, code style in the build, and warnings as errors/,
      /`Directory\.Packages\.props` holds every package version; no project file holds one/, /`global\.json` pins the SDK/, /`\.editorconfig` holds the style the format check reads/, /\*\*Enforced by\*\*: the build/],
    3: [/`\.gitignore` covers build output, logs, test results, user files, local emulator data and local settings files/, /No image, log, database file, key or credential file is tracked at the root/,
      /\*\*Enforced by\*\*: the architecture test over the tracked root entries/],
    4: [/`Domain` depends on nothing of the solution and on no framework but the base library and LanguageExt/, /`Handlers` depend on `Domain`, on Contracts and on interfaces; never on `Infrastructure`, on EF Core, on configuration or on an HTTP client/,
      /`Queries` depend on Contracts and on the read-only view of the data store; never on a repository, and they never save/, /`Infrastructure` implements the interfaces `Domain` and `Shared\/Domain` declare/,
      /Application references Contracts and no host, and no web framework/, /time comes from the clock interface, never from the system clock directly/, /\*\*Enforced by\*\*: the architecture tests/],
    5: [/One folder per business capability, with the four folders of the layout and no other layout/, /only through that module's query interfaces or through Contracts, never through its `Handlers`, `Domain` or `Infrastructure`/,
      /`Shared` holds only what two modules use/, /\*\*Enforced by\*\*: the architecture tests/],
    6: [/One use case, one folder, one interface, one class/, /A handler has one method, `Handle`, taking the command and a cancellation token; a query has one method, `Execute`/, /Both return `Either<Error, T>`/,
      /a record in Contracts and nowhere else/, /loads what it changes through a repository and saves once, through the unit of work/, /A handler never calls another handler/, /No mediator and no dispatcher: the controller takes the interface/,
      /\*\*Enforced by\*\*: the architecture tests/],
    7: [/One extension method of Application registers every handler, query, repository and gateway by convention from its own assembly, on the built-in container/, /registers only what is the host's/,
      /Nothing of Application is registered by hand in a host/, /\*\*Enforced by\*\*: an integration test that resolves every handler and query interface from the API's real container/],
    8: [/a domain service in `Domain\/`[^\n]*or a gateway in `Infrastructure\/` behind an interface/, /never called from a controller and never saves to the database on its own/,
      /`Handler`, `Query`, `Repository`, `Gateway`, `Service`; no `Dao`, `Manager`, `Provider`, `Helper`/, /\*\*Enforced by\*\*: the architecture tests on the suffixes and on the controllers' dependencies/],
    9: [/one of four kinds: not found, invalid, conflict, forbidden/, /in one place to problem details with 404, 400, 409 and 403/, /never answers 200 for a failure and never puts exception text in an answer/,
      /does not catch an exception to turn it into an error[^\n]*answers 500 as problem details without detail and logs it/, /validated at the API boundary; a business rule is checked in `Domain` and comes back as invalid or conflict/,
      /\*\*Enforced by\*\*: the integration tests of the reference feature/],
    10: [/a query filter fails closed \(no tenant, no rows\), and a handler takes the tenant from the current user, never from the caller/, /fallback policy already refuses an anonymous call \(BR-18\)/,
      /\*\*Enforced by\*\*: no test; a statement a reviewer quotes/],
    11: [/solution name is one or more segments joined by dots; a subsystem name is one segment/, /A segment is a letter followed by letters and digits/, /\*\*Enforced by\*\*: /],
    12: [/a console application on DbUp that is also a library: the runner is a method the integration tests call/, /embedded, named `yyyyMMddNN_Description\.sql`, each prefix used once, run in name order, one transaction per script, journaled/,
      /from the first argument or from an environment variable, never from a default in the code; without one the program stops with exit code 2 and says what is missing/, /A failure ends with a code other than 0/, /never waits for a key/,
      /A script that has been merged is not edited: a correction is a new script/, /EF Core creates and migrates nothing/, /\*\*Enforced by\*\*: the unit tests on the script names, and the integration fixture/],
    13: [/Three projects on xUnit with Shouldly and NSubstitute/, /`Unit`: domain rules and handlers with fakes at their interfaces, and the client's view models/,
      /`Integration`: the API through its real entry point and real container on a real SQL Server that the migration runner brought to the current schema/, /rendered with bUnit on the client's real registrations with only the API clients, the clock and the browser faked/,
      /The kind of a test is the project it is in, never a name filter/, /a database of its own name, created by the runner, and no test depends on another's rows/,
      /the one an environment variable names[^\n]*otherwise the developer's local instance, `\.`, with Windows sign-in; the fixture starts no container/, /dropped when the class ends, and its name starts with the solution's name and `_Test_`/,
      /Faked in integration tests: the mail sender \(it keeps what was sent\), the clock, and nothing else of Application/, /\*\*Enforced by\*\*: the project layout/],
  };
  for (const [n, statements] of Object.entries(STATED)) {
    test(`Scaffold AC-3: the guideline states BR-${n} as statements a finding can quote, with what enforces it`, () => {
      must(scaffoldBr(n), statements, `BR-${n}`);
    });
  }

  test('Scaffold AC-3: it names blazor-wasm-azure for the hosts and the session and azure-deploy for infrastructure/, and restates neither', () => {
    const rule = scaffoldRule();
    must(rule, [/\*\*The hosts and the session\*\* are the `blazor-wasm-azure` pack's[^\n]*`\.claude\/rules\/architecture-blazor-wasm-azure\.md`, and not here/,
      /\*\*`infrastructure\/`\*\* is the `azure-deploy` pack's: its rule, `\.claude\/rules\/deployment-azure\.md`/], 'What it leaves to the other packs');
    assert.doesNotMatch(rule, /SameSite|HttpOnly|AllowCredentials|WithOrigins|AllowedOrigins|Data Protection|preflight|service worker|staticwebapp|Static Web App|App Service|Bicep|OIDC|resource group|workflow/i,
      'the guideline restates a rule of blazor-wasm-azure or azure-deploy');
  });
});

describe('Scaffold slice 1: the guideline states the sign-in in full (AC-4)', () => {
  const SIGN_IN = {
    14: [/The flow lives in the `Identity` module's handlers; a controller holds none of it/, /A second subsystem's API calls the same handlers/],
    15: [/`POST \/api\/auth\/request-code` with an e-mail address always answers 202 with the same body, whether or not the address has an account, and sends mail only to an address that has one/,
      /a six-digit code drawn uniformly from the cryptographic generator, and a link token of 32 bytes from it/,
      /Neither is stored: the code is stored as an HMAC-SHA-256 under a server key over the challenge's id and the code, the token as its SHA-256 hash/,
      /The server key comes from configuration; outside the Development environment the API does not start without it/,
      /A challenge expires after 10 minutes, is used once, and allows 5 wrong codes, after which it is dead/, /A new request for an address ends every earlier challenge of that address/,
      /`POST \/api\/auth\/verify-code` \(address and code\) and `POST \/api\/auth\/verify-link` \(token\) take their values in the JSON body, never in a path or a query/,
      /carries the token in the fragment of a client URL, so no server logs it/,
      /one answer, 400 "The code is not valid or has expired", whatever the cause: unknown address, no challenge, wrong code, expired, used, dead/, /Hashes are compared in constant time/],
    16: [/At most 5 requests per e-mail address per 15 minutes, counted in the database over every request, known address or not, so the limit holds across instances and reveals nothing/,
      /At most 20 calls of the three anonymous endpoints together per client address per hour, by the framework's rate limiter/, /Over a limit: 429/],
    17: [/a session row: its id, the user, the SHA-256 hash of a token of 32 random bytes, created, last used, expires, revoked/, /as the `blazor-wasm-azure` guideline says: the cookie, and the token returned once in the answer/,
      /The cookie carries the session's id, and the cookie and the token are both checked against the session row on a request, so a revoked or expired session is refused on either path/,
      /ends after 30 days without use and at the latest 90 days after it was created/, /`POST \/api\/auth\/sign-out` revokes the session/, /`POST \/api\/auth\/sign-out-everywhere` revokes every session of the user/,
      /`GET \/api\/auth\/me` answers the user's id, name and e-mail address, or 401/],
    18: [/fallback policy requires a signed-in user: an endpoint is public only when it says so/, /No e-mail address, code or token is written to a log; a log line names a user by id/,
      /In the Development environment the mail sender writes the mail to the log[^\n]*outside it the API does not start while that sender is the registered one/,
      /There is no code that always works and no switch that skips the check, in any environment/],
  };
  for (const [n, statements] of Object.entries(SIGN_IN)) {
    test(`Scaffold AC-4: the guideline states BR-${n} in full, every case named, as a security rule`, () => {
      const text = scaffoldBr(n);
      must(text, statements, `BR-${n}`);
      assert.match(text.split(/\r?\n/)[0], /⚠️$/, `BR-${n} is not marked as a security rule`);
      assert.match(text, /\*\*Enforced by\*\*: /, `BR-${n} does not say what enforces it`);
    });
  }

  test('Scaffold AC-4: the sign-in section says no password, no JWT and no outside identity provider, that every rule is applied in full, and that an address without an account is not given one', () => {
    must(scaffoldRule(), [/^## Sign-in by e-mail and code ⚠️$/m, /No password, no JWT, no outside identity provider/, /Every rule of BR-14 to BR-18 is applied in full/,
      /An address without an account is not given one/, /applied in full, and never weakened for convenience/], 'the sign-in section');
  });

  const NOT_TAKEN_OVER = [
    ['another module layout and mixed method names', /another layout than `Domain`, `Handlers`, `Queries`, `Infrastructure`; `Execute` on a handler or `Handle` on a query/],
    ['a command defined twice', /A command or a DTO defined in Contracts and again in Application/],
    ['"service" with several meanings', /"Service" for a business module, a class that saves to the database on its own, or an entity/],
    ['host wiring in Application', /Host wiring in Application, or a web framework package referenced there/],
    ['a failure answered with 200 or with exception text', /A failure answered with 200, as a bare string or as an anonymous object; exception text in an answer/],
    ['the system clock beside the clock', /`DateTime\.Now`[^|]*outside the clock's implementation/],
    ['the sign-in written twice', /The sign-in written a second time, or any of it in a controller/],
    ['an older code that works after five wrong ones', /An earlier code that still works after a new request or after five wrong codes/],
    ['limits in memory', /A limit counted in memory, or no limit per e-mail address/],
    ['a session that cannot be revoked', /not checked against the session row; a session of a year; a session that only slides/],
    ['an answer that tells whether an address has an account', /An answer, a status or a delay that says whether an e-mail address has an account/],
    ['the token in a path', /The code or the link's token in a path or a query/],
    ['a tenant filter that is off without a tenant', /A tenant filter that is off when the tenant is missing/],
    ['no shared build settings', /A package version or a build setting in a project file; a warning that passes/],
    ['files tracked at the root', /An image, a log, local emulator data or a credential-named file tracked at the root/],
    ['an assertion library under a paid licence', /An assertion library that asks a paid licence for commercial use/],
  ];
  for (const [what, never] of NOT_TAKEN_OVER) {
    test(`Scaffold AC-4: the anti-pattern table has ${what}, with its reason and its rule`, () => {
      const row = scaffoldAntiPatterns().find((line) => never.test(line.split('|')[1])) ?? '';
      assert.notEqual(row, '', `no anti-pattern row holds ${never}`);
      assert.match(row.split('|')[2] ?? '', /\S[^|]*\(BR-\d+(?:, BR-\d+)?\)\s*$/, `the row has no reason that names its rule: ${row}`);
    });
  }
});

// ScaffoldPack slice 2 (kit 3.12.0, AC-5, AC-8, AC-11, AC-13): the pack's script and templates as data and as text. The script
// end to end, with a fake dotnet and with the real SDK (AC-6, AC-7, AC-9, AC-10, AC-20), is in scaffold.test.mjs.
// Slice 3 (kit 3.13.0, AC-12) adds the sample slice's templates under sample/.
const SAMPLE_TEMPLATES = ['AddSampleCommand.cs.txt', 'SampleDto.cs.txt', 'ISamplesApi.cs.txt', 'Sample.cs.txt', 'ISampleRepository.cs.txt', 'IAddSampleHandler.cs.txt', 'AddSampleHandler.cs.txt', 'IGetSamplesQuery.cs.txt', 'GetSamplesQuery.cs.txt', 'IGetSampleByIdQuery.cs.txt', 'GetSampleByIdQuery.cs.txt', 'SampleConfiguration.cs.txt', 'SampleRepository.cs.txt', 'SamplesController.cs.txt', 'SampleScript.sql',
  'SamplesPage.razor.txt', 'SamplesPage.razor.cs.txt', 'ISamplesViewModel.cs.txt', 'SamplesViewModel.cs.txt', 'ISamplesServiceDelegate.cs.txt', 'SamplesServiceDelegate.cs.txt', 'SampleDomainTests.cs.txt', 'AddSampleHandlerTests.cs.txt', 'SamplesApiTests.cs.txt', 'SamplesPageTests.cs.txt'].map((name) => `sample/${name}`);
// Slice 4 (kit 3.14.0, AC-14 to AC-19) adds the sign-in's templates under identity/, and ServiceResult.cs.txt, the service
// delegates' result moved to the client's Shared/Services now that there are two delegates.
const IDENTITY_TEMPLATES = ['IdentityContracts.cs.txt', 'IdentityDomain.cs.txt', 'RequestSignInCodeHandler.cs.txt', 'VerifySignInCodeHandler.cs.txt', 'VerifySignInLinkHandler.cs.txt', 'SignOutHandler.cs.txt', 'SignOutEverywhereHandler.cs.txt',
  'GetCurrentUserQuery.cs.txt', 'IdentityInfrastructure.cs.txt', 'IdentityScript.sql', 'AuthController.cs.txt', 'ApiIdentitySetup.cs.txt', 'SignInPage.razor.txt', 'SignInPage.razor.cs.txt', 'SignInViewModel.cs.txt', 'ClientAuthentication.cs.txt',
  'RedirectToSignIn.razor.txt', 'App.razor.txt', 'IdentityDomainTests.cs.txt', 'SignInApiTests.cs.txt', 'SignInPageTests.cs.txt'].map((name) => `identity/${name}`);
// OneTypePerFile slice 1 (kit 3.32.0): the module's shared Domain and Infrastructure, one template per type, under shared/.
const SHARED_TEMPLATES = ['IClock', 'ErrorKind', 'Error', 'ICurrentUser', 'IUnitOfWork', 'IReadOnlyDataStore', 'Mail', 'IMailSender', 'DataStore', 'SystemClock'].map((name) => `shared/${name}.cs.txt`);
const SCAFFOLD_TEMPLATES = ['Directory.Build.props', 'Directory.Packages.props', 'global.json', 'editorconfig.txt', 'gitignore.txt', 'folder-readme-specs.md', 'folder-readme-docs.md', 'folder-readme-tools.md',
  'ApplicationRegistration.cs.txt', ...SHARED_TEMPLATES, 'ApiProgram.cs.txt', 'ApiErrorMapping.cs.txt', 'UnexpectedExceptionHandler.cs.txt', 'ClientProgram.cs.txt', 'ClientRegistration.cs.txt', 'ApiJsonContext.cs.txt', 'ServiceResult.cs.txt', 'ServiceCalls.cs.txt',
  'MigrationRunner.cs.txt', 'MigrationsProgram.cs.txt', 'InitialScript.sql', 'ArchitectureTests.cs.txt', 'RootEntriesTests.cs.txt', 'MigrationScriptNameTests.cs.txt', 'ApiFixture.cs.txt', 'FakeClock.cs.txt', 'FakeMailSender.cs.txt', 'RegistrationTests.cs.txt', ...SAMPLE_TEMPLATES, ...IDENTITY_TEMPLATES];
const scaffold = (...names) => names.map((name) => readFileSync(join(KIT, 'packs', SCAFFOLD, 'templates', SCAFFOLD, name), 'utf8')).join('\n');
/** The test methods of a C# test template: [{ name, rule (the Trait), skipped, empty }]. */
const facts = (text) => {
  const found = [];
  const lines = text.split(/\r?\n/);
  lines.forEach((line, i) => {
    const m = /^\s+public (?:async )?(?:void|Task) (\w+)\(\)/.exec(line);
    if (!m) return;
    const above = lines.slice(Math.max(0, i - 4), i).join('\n');
    if (!/\[Fact/.test(above)) return;
    const body = lines.slice(i + 1, i + 4).join('\n');
    found.push({ name: m[1], rules: [...above.matchAll(/\[Trait\("Rule", "(BR-\d+)"\)\]/g)].map((t) => t[1]), skipped: /Skip\s*=/.test(above), empty: /^\s*\{\s*\n\s*\}/.test(body) });
  });
  return found;
};

describe('Scaffold slice 2: the pack declares its script and templates, each template saying where it goes (AC-1, AC-22 in part)', () => {
  test('Scaffold AC-22 (slice 2): the pack declares scripts/scaffold.mjs and the templates of the Scaffold, and every file exists under .claude/templates/dotnet-scaffold/', () => {
    const pack = readPack(KIT, SCAFFOLD);
    assert.deepEqual(pack.scripts, ['scaffold.mjs']);
    assert.deepEqual([...pack.templates].sort(), SCAFFOLD_TEMPLATES.map((name) => `${SCAFFOLD}/${name}`).sort());
    const targets = new Set(packSources(KIT, SCAFFOLD).map((s) => s.target));
    assert.ok(targets.has('scripts/scaffold.mjs'));
    for (const name of SCAFFOLD_TEMPLATES) assert.ok(targets.has(`.claude/templates/${SCAFFOLD}/${name}`), `${name} has no file`);
    assert.deepEqual(packSources(KIT, SCAFFOLD).map((s) => s.rel).filter((rel) => /\.cs$/.test(rel)), [], 'a C# template would be compiled where it lies');
  });

  test('Scaffold AC-22 (slice 2): every template but the JSON file starts with a comment that says where it goes and what is replaced, in the comment form of its kind (a Razor template, since slice 3, in a Razor comment)', () => {
    const openers = { '.props': '<!--', '.md': '<!--', '.txt': /^(?:\/\/|#|@\*)/, '.sql': '--' };
    for (const name of SCAFFOLD_TEMPLATES.filter((n) => !n.endsWith('.json'))) {
      const text = scaffold(name);
      const kind = /\.[^.]+$/.exec(name)[0];
      const opener = openers[kind];
      assert.ok(opener instanceof RegExp ? opener.test(text) : text.startsWith(opener), `${name} does not start with a comment`);
      assert.match(text.split(/\r?\n/)[0], /Goes to: \S+/, `${name} does not start with where it goes`);
      const head = kind === '.md' || kind === '.props' ? text.slice(0, text.indexOf('-->')) : text.split(/\r?\n\r?\n/)[0];
      assert.match(head, /Replace: /, `${name} does not say what is replaced`);
    }
    assert.doesNotThrow(() => JSON.parse(scaffold('global.json')), 'global.json holds a comment, so it is no JSON');
    assert.equal(JSON.parse(scaffold('global.json')).sdk.version, '<sdk-version>');
  });

  test('Scaffold AC-9, AC-10 (the script\'s text): dotnet is started with an argument list, never through a shell', () => {
    const script = readFileSync(join(KIT, 'packs', SCAFFOLD, 'scripts/scaffold.mjs'), 'utf8');
    must(script, [/spawnSync\(exe, all, \{ cwd/, /SCAFFOLD_DOTNET/], 'scaffold.mjs');
    assert.doesNotMatch(script, /(?<![\w.])exec(?:Sync)?\(|(?<![\w.])execFile(?:Sync)?\(|shell:\s*true/, 'scaffold.mjs runs a command through a shell');
  });
});

describe('Scaffold slice 2: the architecture test template holds a test per enforced rule (AC-5)', () => {
  const tests = () => facts(scaffold('ArchitectureTests.cs.txt'));

  for (const [rule, statements] of Object.entries({
    'BR-4': [/Domain_depends_on_no_other_layer/, /Domain_depends_on_no_framework_but_the_base_library_and_LanguageExt/, /Handlers_depend_never_on_Infrastructure_EF_Core_configuration_or_an_HTTP_client/,
      /Queries_depend_never_on_a_repository_and_never_save/, /Infrastructure_implements_every_repository_and_gateway_interface_Domain_declares/, /Application_references_no_host_and_no_web_framework/, /The_time_comes_from_the_clock/],
    'BR-5': [/Every_type_of_Application_stands_in_a_module_s_Domain_Handlers_Queries_or_Infrastructure_or_in_Shared/, /A_module_reaches_another_only_through_its_query_interfaces_or_through_Contracts/],
    'BR-6': [/A_handler_is_one_interface_and_one_class_in_its_own_folder_with_one_method_Handle_returning_Either/, /A_query_is_one_interface_and_one_class_in_its_own_folder_with_one_method_Execute_returning_Either/,
      /A_command_and_every_DTO_is_a_record_in_Contracts_and_nowhere_else/, /A_handler_never_calls_another_handler/, /No_mediator_and_no_dispatcher/],
    'BR-8': [/The_suffixes_in_use_are_Handler_Query_Repository_Gateway_Service_and_no_Dao_Manager_Provider_Helper/, /A_controller_depends_only_on_handler_and_query_interfaces/, /A_domain_service_has_no_outside_dependency_and_no_service_saves_on_its_own/],
  })) {
    test(`Scaffold AC-5: a test for each enforced statement of ${rule}, each carrying the rule's number, none skipped or empty`, () => {
      const ofRule = tests().filter((t) => t.rules.includes(rule));
      assert.ok(ofRule.length >= statements.length, `${rule}: ${ofRule.length} tests, ${statements.length} statements`);
      for (const statement of statements) assert.ok(ofRule.some((t) => statement.test(t.name)), `${rule}: no test ${statement}`);
      for (const t of ofRule) {
        assert.match(t.name, new RegExp(`^${rule.replace('-', '')}_`), `${t.name} does not start with its rule's number`);
        assert.ok(!t.skipped, `${t.name} is skipped`);
        assert.ok(!t.empty, `${t.name} is empty`);
      }
    });
  }

  test('Scaffold AC-5: the dependencies are read from the compiled code with ArchUnitNET, and a rule that applies to no type yet passes without hiding a later break', () => {
    const text = scaffold('ArchitectureTests.cs.txt');
    must(text, [/new ArchLoader\(\)\.LoadAssemblies\(s_application\)\.Build\(\)/, /\.Should\(\)\.NotDependOnAnyTypesThat\(\)\.ResideInNamespaceMatching\(Layer\("Infrastructure"\)\)/,
      /HaveFullNameMatching\(@"\^Microsoft\\\.EntityFrameworkCore|ResideInNamespaceMatching\(@"\^Microsoft\\\.EntityFrameworkCore/, /\.WithoutRequiringPositiveResults\(\)/, /\.Check\(s_architecture\)/,
      /\\bDateTime\(\?:Offset\)\?\\\.\(\?:Now\|UtcNow\|Today\)\\b/, /GetReferencedAssemblies\(\)/], 'ArchitectureTests');
    assert.equal(tests().filter((t) => t.rules.length === 0).length, 0, 'a test carries no rule number');
  });

  test('Scaffold AC-7 (the template): the root-entries test checks the tracked root entries against the allowed list, the `_` folders and the files BR-3 forbids, from git or from the file system', () => {
    const root = facts(scaffold('RootEntriesTests.cs.txt'));
    assert.ok(root.some((t) => t.rules.includes('BR-1') && t.rules.includes('BR-3') && /Every_root_entry_is_one_the_architecture_names/.test(t.name)));
    assert.ok(root.some((t) => t.rules.includes('BR-1') && /No_plans_qa_or_reviews_folder/.test(t.name)));
    assert.ok(root.some((t) => t.rules.includes('BR-3') && /No_image_log_database_key_or_credential_file/.test(t.name)));
    must(scaffold('RootEntriesTests.cs.txt'), [/"_specs", "_docs", "_tools", "_port", "infrastructure", "src"/, /ArgumentList = \{ "ls-files" \}/, /EnumerateFileSystemInfos\(\)/, /png\|jpe\?g[^\n]*\|secret\|credential\|password/], 'RootEntriesTests');
  });
});

describe('Scaffold slice 2: the registration, the fixture and the migrations as text (AC-8, AC-11, AC-13)', () => {
  test('Scaffold AC-8: the registration template registers by convention from Application\'s assembly and names no handler or query by hand; the Integration test resolves every handler and query interface from the API\'s container', () => {
    const registration = scaffold('ApplicationRegistration.cs.txt');
    must(registration, [/typeof\(ApplicationRegistration\)\.Assembly/, /assembly\.GetTypes\(\)/, /s_suffixes = \["Handler", "Query", "Repository", "Gateway", "Service"\]/, /services\.AddScoped\(contract, implementation\)/], 'ApplicationRegistration');
    assert.doesNotMatch(codeOf(registration), /AddScoped<\w+(?:Handler|Query)|AddTransient<\w+(?:Handler|Query)|typeof\(\w+(?:Handler|Query)\)/, 'the registration names a handler or query by hand');
    const resolve = scaffold('RegistrationTests.cs.txt');
    must(resolve, [/\[Trait\("Rule", "BR-7"\)\]/, /type\.Name\.EndsWith\("Handler", StringComparison\.Ordinal\) \|\| type\.Name\.EndsWith\("Query", StringComparison\.Ordinal\)/, /api\.Services\.CreateScope\(\)/, /GetService\(contract\)\.ShouldNotBeNull/,
      /IClassFixture<ApiFixture<<Api\.Namespace>\.Program, <SubSystem>RegistrationTests>>/], 'RegistrationTests');
  });

  test('Scaffold AC-11: the fixture takes the SQL Server from TEST_SQLSERVER and otherwise the local instance `.` with Windows sign-in, starts no container, creates one database per test class with the migration runner under the prefix <Solution>_Test_ and drops it afterwards, and fakes only the mail sender and the clock', () => {
    const fixture = scaffold('ApiFixture.cs.txt');
    must(fixture, [/ServerVariable = "TEST_SQLSERVER"/, /GetEnvironmentVariable\(ServerVariable\) is \{ Length: > 0 \} server \? server : "\."/, /IntegratedSecurity = true/,
      // PortLessons slice 10 (3.27.0): the name stands on its own line, the lane after the class (AC-47).
      /s_databaseName =\s*\$"<Solution>_Test_\{[^\n]*typeof\(TTestClass\)\.Name/, /CREATE DATABASE \[\{s_databaseName\}\]/, /MigrationRunner\.Run\(ConnectionString\)/, /DROP DATABASE \[\{s_databaseName\}\]/,
      /async Task IAsyncLifetime\.DisposeAsync\(\)[\s\S]*?await DropAsync\(\);/, /class ApiFixture<TEntryPoint, TTestClass> : WebApplicationFactory<TEntryPoint>, IAsyncLifetime/,
      /services\.RemoveAll<IClock>\(\);\s*services\.AddSingleton<IClock>\(Clock\);/, /services\.RemoveAll<IMailSender>\(\);\s*services\.AddSingleton<IMailSender>\(Mail\);/, ], 'ApiFixture');
    must(scaffold('FakeClock.cs.txt', 'FakeMailSender.cs.txt'), [/class FakeClock : IClock/, /class FakeMailSender : IMailSender/], 'the fakes');
    assert.doesNotMatch(fixture, /Testcontainers|docker|Sqlite|InMemory|EnsureCreated|Migrate\(\)/i, 'the fixture starts a container or lets EF Core make the schema');
    assert.deepEqual((fixture.match(/RemoveAll<(\w+)>/g) ?? []).sort(), ['RemoveAll<IClock>', 'RemoveAll<IMailSender>'], 'the fixture fakes something else of Application');
  });

  test('Scaffold AC-13: the migrations templates hold the runner as a callable method with embedded scripts in name order, one transaction per script, and the program with the connection string from the argument or the environment variable, exit code 2 without one, a code other than 0 on failure, and no wait for a key; the Unit test checks the names and the prefixes', () => {
    const runner = scaffold('MigrationRunner.cs.txt');
    must(runner, [/public static DatabaseUpgradeResult Run\(string connectionString, IUpgradeLog\? log = null\)/, /\.WithScriptsEmbeddedInAssembly\(typeof\(MigrationRunner\)\.Assembly/, /\.WithTransactionPerScript\(\)/, /\.PerformUpgrade\(\)/], 'MigrationRunner');
    const program = scaffold('MigrationsProgram.cs.txt');
    must(program, [/ConnectionStringVariable = "ConnectionStrings__Database"/, /args\.Length > 0 \? args\[0\] : Environment\.GetEnvironmentVariable\(ConnectionStringVariable\)/, /string\.IsNullOrWhiteSpace\(connectionString\)[\s\S]*?return 2;/,
      /if \(!result\.Successful\)[\s\S]*?return 1;/, /MigrationRunner\.Run\(connectionString, new ConsoleUpgradeLog\(\)\)/], 'MigrationsProgram');
    assert.doesNotMatch(codeOf(program) + codeOf(runner), /ReadKey|ReadLine|Server=|Data Source=|EnsureDatabase/, 'the migrations wait for a key or hold a default connection string');
    assert.match(scaffold('InitialScript.sql'), /^-- Goes to: src\/Migrations\/Scripts\/2026120701_Initial\.sql/);
    const names = scaffold('MigrationScriptNameTests.cs.txt');
    must(names, [/\[Trait\("Rule", "BR-12"\)\]/, /\[GeneratedRegex\(@"\^\\d\{10\}_\[A-Z\]\[A-Za-z0-9\]\*\\\.sql\$"\)\]/, /GetManifestResourceNames\(\)/, /Select\(name => name\[\.\.10\]\)\.ShouldBeUnique\(\)/], 'MigrationScriptNameTests');
  });

  test('Scaffold AC-7 (Q-10): the two blazor-wasm-azure templates carry balanced sign-in markers; with sign-in the code is the template without the marker lines, and without it no sign-in part is left', () => {
    for (const name of ['ApiCrossSiteSetup.cs.txt', 'CookieHandler.cs.txt']) {
      const text = wasm(name);
      const open = (text.match(/^\s*\/\/ <sign-in>$/gm) ?? []).length;
      const close = (text.match(/^\s*\/\/ <\/sign-in>$/gm) ?? []).length;
      assert.ok(open > 0 && open === close, `${name}: ${open} openings, ${close} closings`);
      // With sign-in: the template without the marker lines and without the commented alternative of each <without sign-in> part.
      const expected = [];
      let alternative = false;
      for (const line of text.split(/\r?\n/)) {
        const marker = line.trim();
        if (marker === '// <sign-in>' || marker === '// </sign-in>') alternative = false;
        else if (marker === '// <without sign-in>') alternative = true;
        else if (!alternative) expected.push(line);
      }
      assert.equal(applySignIn(text, true), expected.join('\n'), `${name}: with sign-in the code is not the template's`);
      const without = applySignIn(text, false);
      assert.doesNotMatch(codeOf(without), /AddAuthentication|SessionToken|ISessionTokenStore|AddDataProtection|AuthenticationHeaderValue|<sign-in>|<\/sign-in>|<without sign-in>/, `${name}: a sign-in part is left without sign-in`);
    }
    must(applySignIn(wasm('CookieHandler.cs.txt'), false), [/^public sealed class CookieHandler : DelegatingHandler$/m, /SetBrowserRequestCredentials\(BrowserRequestCredentials\.Include\)/], 'CookieHandler without sign-in');
    must(applySignIn(wasm('ApiCrossSiteSetup.cs.txt'), false), [/AddCors/, /app\.UseCors\(CorsPolicy\)/, /Status403Forbidden/, /MapHealthChecks\("\/health"/], 'ApiCrossSiteSetup without sign-in');
  });
});

// ScaffoldPack slice 3 (kit 3.13.0, AC-12): the sample slice's templates as text. The script writing them, and not writing
// them with --no-sample, is in scaffold.test.mjs.
describe('Scaffold slice 3: the sample slice as text (AC-12)', () => {
  const sample = (...names) => scaffold(...names.map((name) => `sample/${name}`));

  test('Scaffold AC-12: the module in its four folders: the entity with its one rule returning Error.Invalid and the repository interface in Domain; the handler on the repository, the unit of work and the clock, saving once, never on EF Core and never catching; the queries on the read-only view, never saving, the one by id returning Error.NotFound', () => {
    const domain = sample('Sample.cs.txt', 'ISampleRepository.cs.txt');
    must(domain, [/^namespace <Application\.Namespace>\.Samples\.Domain;$/m, /public sealed class Sample$/m, /public static Either<Error, Sample> Create\(string name, DateTimeOffset now\)/, /Error\.Invalid\(NameRule\)/, /public interface ISampleRepository/, /Task AddAsync\(Sample sample, CancellationToken cancellationToken\)/], 'SampleDomain');
    assert.doesNotMatch(codeOf(domain), /using Microsoft\.|DateTimeOffset\.(?:Now|UtcNow)|DateTime\.(?:Now|UtcNow|Today)/, 'Domain depends on a framework or reads the system clock');
    const handler = sample('IAddSampleHandler.cs.txt', 'AddSampleHandler.cs.txt');
    must(handler, [/^namespace <Application\.Namespace>\.Samples\.Handlers\.AddSample;$/m, /public interface IAddSampleHandler/, /Task<Either<Error, SampleDto>> Handle\(AddSampleCommand command, CancellationToken cancellationToken\);/,
      /public sealed class AddSampleHandler\(ISampleRepository repository, IUnitOfWork unitOfWork, IClock clock\) : IAddSampleHandler/, /Sample\.Create\(command\.Name, clock\.Now\)/, /await repository\.AddAsync\(sample, cancellationToken\)/], 'AddSampleHandler');
    assert.equal((codeOf(handler).match(/SaveAsync\(/g) ?? []).length, 1, 'the handler does not save exactly once');
    assert.doesNotMatch(codeOf(handler), /EntityFrameworkCore|IConfiguration|HttpClient|DataStore|\bcatch\b|\btry\b/, 'the handler depends on EF Core, configuration, an HTTP client or the data store, or catches');
    const list = sample('IGetSamplesQuery.cs.txt', 'GetSamplesQuery.cs.txt');
    must(list, [/^namespace <Application\.Namespace>\.Samples\.Queries\.GetSamples;$/m, /public interface IGetSamplesQuery/, /Task<Either<Error, IReadOnlyList<SampleDto>>> Execute\(CancellationToken cancellationToken\);/, /public sealed class GetSamplesQuery\(IReadOnlyDataStore store\) : IGetSamplesQuery/, /store\.Query<Sample>\(\)/], 'GetSamplesQuery');
    const byId = sample('IGetSampleByIdQuery.cs.txt', 'GetSampleByIdQuery.cs.txt');
    must(byId, [/^namespace <Application\.Namespace>\.Samples\.Queries\.GetSampleById;$/m, /public interface IGetSampleByIdQuery/, /Task<Either<Error, SampleDto>> Execute\(Guid id, CancellationToken cancellationToken\);/, /public sealed class GetSampleByIdQuery\(IReadOnlyDataStore store\) : IGetSampleByIdQuery/, /Error\.NotFound\(/], 'GetSampleByIdQuery');
    for (const [name, text] of [['GetSamplesQuery', list], ['GetSampleByIdQuery', byId]]) assert.doesNotMatch(codeOf(text), /Repository|IUnitOfWork|SaveAsync|SaveChanges/, `${name} uses a repository or saves`);
    const infrastructure = sample('SampleConfiguration.cs.txt', 'SampleRepository.cs.txt');
    must(infrastructure, [/^namespace <Application\.Namespace>\.Samples\.Infrastructure;$/m, /class SampleConfiguration : IEntityTypeConfiguration<Sample>/, /ToTable\("Samples"\)/, /HasMaxLength\(Sample\.MaximumNameLength\)/, /public sealed class SampleRepository\(DataStore store\) : ISampleRepository/], 'SampleInfrastructure');
    assert.doesNotMatch(codeOf(infrastructure), /SaveChanges|SaveAsync|EnsureCreated|Migrate\(/, 'the repository saves on its own or lets EF Core make the schema');
  });

  test('Scaffold AC-12: the command, the DTO and the Refit interface are records and an interface in Contracts, each route equal to the controller\'s; the controller takes the three interfaces, maps through ToActionResult and holds no mapping, no try and no catch of its own; the table\'s script', () => {
    const contracts = sample('AddSampleCommand.cs.txt', 'SampleDto.cs.txt', 'ISamplesApi.cs.txt');
    must(contracts, [/^namespace <Solution>\.Contracts\.Samples;$/m, /public sealed record AddSampleCommand\(string Name\);/, /public sealed record SampleDto\(Guid Id, string Name, DateTimeOffset AddedAt\);/, /public interface ISamplesApi/,
      /\[Get\("\/api\/samples"\)\]/, /\[Get\("\/api\/samples\/\{id\}"\)\]/, /\[Post\("\/api\/samples"\)\]/], 'SampleContracts');
    const controller = sample('SamplesController.cs.txt');
    must(controller, [/^namespace <Api\.Namespace>\.Controllers;$/m, /\[ApiController\]/, /\[Route\("api\/samples"\)\]/, /public sealed class SamplesController\(IAddSampleHandler addSample, IGetSamplesQuery getSamples, IGetSampleByIdQuery getSampleById\) : ControllerBase/,
      /\[HttpGet\]/, /\[HttpGet\("\{id:guid\}"\)\]/, /\[HttpPost\]/, /\.ToActionResult\(this, Ok\)/, /CreatedAtAction\(nameof\(GetById\), new \{ id = sample\.Id \}, sample\)/, /^\/\/ <sign-in>$/m, /^\[Authorize\]$/m, /^\/\/ <\/sign-in>$/m], 'SamplesController');
    assert.doesNotMatch(codeOf(controller), /\btry\b|\bcatch\b|Problem\(|StatusCode\(|BadRequest\(|NotFound\(|Conflict\(|Forbid\(/, 'the controller maps an error itself');
    const script = sample('SampleScript.sql');
    must(script, [/^-- Goes to: src\/Migrations\/Scripts\/2026120702_Samples\.sql/, /CREATE TABLE dbo\.Samples/, /Id uniqueidentifier NOT NULL/, /Name nvarchar\(100\) NOT NULL/, /AddedAt datetimeoffset/], 'SampleScript');
  });

  test('Scaffold AC-12: the client as blazor-wasm-azure structures it: the page injects its view model and holds no logic, the view model calls the service delegate and never a Refit client or an HttpClient, the delegate wraps the Refit client, catches its failure and returns a result; the registration template carries the sample lines between markers', () => {
    const page = sample('SamplesPage.razor.txt');
    must(page, [/^@\* Goes to: src\/Host\/<SubSystem>\/Client\/Samples\/Pages\/SamplesPage\.razor/, /^@page "\/samples"$/m, /ViewModel\.Samples/, /@bind="ViewModel\.NewName"/, /ViewModel\.Message/], 'SamplesPage.razor');
    assert.doesNotMatch(page, /@code|@inject|HttpClient|ISamplesApi/, 'the page holds logic or a client of its own');
    const codeBehind = sample('SamplesPage.razor.cs.txt');
    must(codeBehind, [/^namespace <Client\.Namespace>\.Samples\.Pages;$/m, /public partial class SamplesPage/, /\[Inject\]/, /ISamplesViewModel ViewModel/, /ViewModel\.LoadAsync\(/, /ViewModel\.AddAsync\(/], 'SamplesPage.razor.cs');
    assert.doesNotMatch(codeOf(codeBehind), /\bif\b|\bforeach\b|HttpClient|ISamplesApi|ISamplesServiceDelegate/, 'the code-behind holds logic or skips the view model');
    const viewModel = sample('ISamplesViewModel.cs.txt', 'SamplesViewModel.cs.txt');
    must(viewModel, [/^namespace <Client\.Namespace>\.Samples;$/m, /public interface ISamplesViewModel/, /IReadOnlyList<SampleDto> Samples \{ get; \}/, /string NewName \{ get; set; \}/, /string\? Message \{ get; \}/, /Task LoadAsync\(CancellationToken cancellationToken\);/, /Task AddAsync\(CancellationToken cancellationToken\);/,
      /public sealed class SamplesViewModel\(ISamplesServiceDelegate samples\) : ISamplesViewModel/], 'SamplesViewModel');
    assert.doesNotMatch(codeOf(viewModel), /ISamplesApi|HttpClient|ApiException/, 'the view model calls the Refit client or an HttpClient');
    const serviceDelegate = sample('ISamplesServiceDelegate.cs.txt', 'SamplesServiceDelegate.cs.txt');
    // Since slice 4 the result and the failure handling are the client's Shared/Services (ServiceResult.cs.txt), shared by every delegate.
    must(serviceDelegate, [/^namespace <Client\.Namespace>\.Samples;$/m, /public interface ISamplesServiceDelegate/, /public sealed class SamplesServiceDelegate\(ISamplesApi api\) : ISamplesServiceDelegate/, /ServiceCalls\.CallAsync\(/], 'SamplesServiceDelegate');
    must(scaffold('ServiceResult.cs.txt', 'ServiceCalls.cs.txt'), [/catch \(ApiException exception\)/, /catch \(HttpRequestException/, /GetContentAsAsync<ProblemDetails>\(\)/, /record ServiceResult<T>/], 'ServiceResult');
    const registration = scaffold('ClientRegistration.cs.txt');
    const inside = [];
    let open = false;
    for (const line of registration.split(/\r?\n/)) {
      if (line.trim() === '// <sample>') open = true;
      else if (line.trim() === '// </sample>') open = false;
      else if (open) inside.push(line);
    }
    assert.ok(inside.length > 0, 'ClientRegistration has no sample marker block');
    must(inside.join('\n'), [/AddRefitGeneratedClient<ISamplesApi>\(ApiJsonContext\.Default\)\.ConfigureHttpClient\(client => client\.BaseAddress = api\)\.AddHttpMessageHandler<CookieHandler>\(\)/, /AddScoped<ISamplesServiceDelegate, SamplesServiceDelegate>\(\)/, /AddScoped<ISamplesViewModel, SamplesViewModel>\(\)/], 'the sample block of ClientRegistration');
    assert.doesNotMatch(codeOf(applyMarkers(registration, 'sample', false)), /Sample/, 'without the sample a sample name is left in ClientRegistration');
    // The JSON context is a file of its own since 3.32.0; the sample's types in it stand between the same markers.
    const context = scaffold('ApiJsonContext.cs.txt');
    must(applyMarkers(context, 'sample', true), [/\[JsonSerializable\(typeof\(AddSampleCommand\)\)\]/, /\[JsonSerializable\(typeof\(SampleDto\)\)\]/, /\[JsonSerializable\(typeof\(IReadOnlyList<SampleDto>\)\)\]/, /public sealed partial class ApiJsonContext : JsonSerializerContext;/], 'ApiJsonContext with the sample');
    assert.doesNotMatch(codeOf(applyMarkers(context, 'sample', false)), /Sample/, 'without the sample a sample name is left in ApiJsonContext');
    assert.doesNotMatch(applyMarkers(registration, 'sample', true), /^\s*\/\/ <\/?sample>$/m, 'with the sample a marker line is left in ClientRegistration');
  });

  test('Scaffold AC-12: a test at each level: the rule as a data-driven unit test; the handler on fakes at its interfaces; the API on the real database with the four answers (201, 400 and 404 as problem details, 500 as problem details without exception text when the handler\'s repository throws); the page with bUnit on the client\'s real registrations, faking only the API client', () => {
    const domainTests = sample('SampleDomainTests.cs.txt');
    must(domainTests, [/^namespace <Solution>\.Test\.Unit\.Samples;$/m, /\[Theory\]/, /\[InlineData\(/, /\[Trait\("Rule", "BR-9"\)\]/, /Sample\.Create\(/, /Sample\.NameRule/], 'SampleDomainTests');
    assert.ok((domainTests.match(/\[InlineData\(/g) ?? []).length >= 4, 'the rule has fewer than four rows');
    const handlerTests = sample('AddSampleHandlerTests.cs.txt');
    must(handlerTests, [/^namespace <Solution>\.Test\.Unit\.Samples;$/m, /Substitute\.For<ISampleRepository>\(\)/, /Substitute\.For<IUnitOfWork>\(\)/, /Substitute\.For<IClock>\(\)/, /new AddSampleHandler\(_repository, _unitOfWork, _clock\)/, /\[Trait\("Rule", "BR-6"\)\]/,
      /Received\(1\)\.SaveAsync\(/, /DidNotReceive\(\)\.SaveAsync\(/], 'AddSampleHandlerTests');
    const apiTests = sample('SamplesApiTests.cs.txt');
    must(apiTests, [/^namespace <Solution>\.Test\.Integration\.Samples;$/m, /public sealed class <SubSystem>SamplesApiTests\(ApiFixture<<Api\.Namespace>\.Program, <SubSystem>SamplesApiTests> api\)/, /IClassFixture<ApiFixture<<Api\.Namespace>\.Program, <SubSystem>SamplesApiTests>>/, /\[Trait\("Rule", "BR-9"\)\]/,
      /public async Task Add_answers_201_with_the_sample_and_its_location_for_a_valid_name\(\)/, /public async Task Add_answers_400_as_problem_details_for_the_broken_business_rule\(\)/, /public async Task Get_by_id_answers_404_as_problem_details_for_an_unknown_id\(\)/,
      /public async Task Add_answers_500_as_problem_details_without_exception_text_when_the_handler_s_repository_throws\(\)/, /HttpStatusCode\.Created/, /HttpStatusCode\.BadRequest/, /HttpStatusCode\.NotFound/, /HttpStatusCode\.InternalServerError/,
      /application\/problem\+json/, /sp_rename/, /ShouldNotContain\("SqlException"\)/, /ShouldNotContain\("   at "\)/], 'SamplesApiTests');
    assert.doesNotMatch(codeOf(apiTests), /Substitute\.For|RemoveAll</, 'the API tests fake something of Application');
    const pageTests = sample('SamplesPageTests.cs.txt');
    must(pageTests, [/^namespace <Solution>\.Test\.Integration\.Samples;$/m, /public sealed class <SubSystem>SamplesPageTests : BunitContext/, /Services\.AddClient\(configuration\)/, /Services\.RemoveAll<ISamplesApi>\(\)/, /Substitute\.For<ISamplesApi>\(\)/, /Render<SamplesPage>\(\)/,
      /\[Trait\("Rule", "BR-13"\)\]/, /Find\("input"\)\.Change\(/, /Find\("button"\)\.Click\(\)/, /WaitForAssertion\(/], 'SamplesPageTests');
    assert.deepEqual((pageTests.match(/RemoveAll<(\w+)>/g) ?? []), ['RemoveAll<ISamplesApi>'], 'the page tests fake something else of the client');
  });

  test('Scaffold AC-12: the guideline names the sample as the reference feature until the first real one exists, and where each of its templates goes', () => {
    const rule = scaffoldRule();
    must(rule, [/^## The reference feature$/m, /`Samples`[^\n]*reference feature/, /until the first real one exists/, /`--no-sample`/], 'the guideline');
    const section = rule.slice(rule.indexOf('## The reference feature'));
    for (const name of SAMPLE_TEMPLATES) assert.match(section, new RegExp('^\\| `[^|]+` \\| [^|]*`' + name.replace(/[.]/g, '\\.') + '`[^|]*\\|', 'm'), `the guideline does not say where ${name} goes`);
  });
});

// ScaffoldPack slice 4 (kit 3.14.0, AC-14 to AC-19): the sign-in's templates as text. The script writing them, and not writing
// them with --no-auth, is in scaffold.test.mjs. The texts of AC-15 to AC-19 are security checks: each weak form is asserted absent.
describe('Scaffold slice 4: the sign-in as text (AC-14 to AC-19)', () => {
  const identity = (name) => scaffold(`identity/${name}`);
  const SIGN_IN_CODE = ['IdentityDomain.cs.txt', 'RequestSignInCodeHandler.cs.txt', 'VerifySignInCodeHandler.cs.txt', 'VerifySignInLinkHandler.cs.txt', 'SignOutHandler.cs.txt', 'SignOutEverywhereHandler.cs.txt', 'GetCurrentUserQuery.cs.txt', 'IdentityInfrastructure.cs.txt', 'AuthController.cs.txt', 'ApiIdentitySetup.cs.txt'];
  /** The test methods of the sign-in API test template, with the criterion each carries. */
  const signInTests = () => {
    const found = [];
    const lines = identity('SignInApiTests.cs.txt').split(/\r?\n/);
    lines.forEach((line, i) => {
      const m = /^\s+public (?:async )?(?:void|Task) (\w+)\(\)/.exec(line);
      if (!m) return;
      const above = lines.slice(Math.max(0, i - 5), i).join('\n');
      if (!/\[Fact/.test(above)) return;
      found.push({ name: m[1], ac: [...above.matchAll(/\[Trait\("AC", "(AC-\d+)"\)\]/g)].map((t) => t[1]), rules: [...above.matchAll(/\[Trait\("Rule", "(BR-\d+)"\)\]/g)].map((t) => t[1]), skipped: /Skip\s*=/.test(above), empty: /^\s*\{\s*\n\s*\}/.test(lines.slice(i + 1, i + 4).join('\n')) });
    });
    return found;
  };

  test('Scaffold AC-14: the module in its four folders: the user, the challenge and the session with their rules in Domain, with the repository, server key and current session interfaces; one handler per use case on interfaces only, saving once; the query on the read-only view; the mapping and the repositories in Infrastructure; the controller on the use cases\' interfaces, holding no logic; the identity setup sets the fallback policy', () => {
    const domain = identity('IdentityDomain.cs.txt');
    must(domain, [/^namespace <Application\.Namespace>\.Identity\.Domain;$/m, /public sealed class User$/m, /public sealed class SignInChallenge$/m, /public sealed class Session$/m, /public sealed class SignInRequestEntry$/m,
      /public interface IUserRepository/, /public interface ISignInChallengeRepository/, /public interface ISessionRepository/, /public interface ISignInRequestEntryRepository/, /public interface IServerKey/, /public interface ICurrentSession/,
      /public static readonly TimeSpan Lifetime = TimeSpan\.FromMinutes\(10\);/, /public const int MaximumAttempts = 5;/, /public const int CodeLength = 6;/, /public static readonly TimeSpan IdleLifetime = TimeSpan\.FromDays\(30\);/, /public static readonly TimeSpan MaximumLifetime = TimeSpan\.FromDays\(90\);/,
      /public const int RequestsPerWindow = 5;/, /public static readonly TimeSpan Window = TimeSpan\.FromMinutes\(15\);/, /public const string FailureMessage = "The code is not valid or has expired\.";/], 'IdentityDomain');
    assert.doesNotMatch(codeOf(domain), /using Microsoft\.|DateTimeOffset\.(?:Now|UtcNow)|DateTime\.(?:Now|UtcNow|Today)/, 'Domain depends on a framework or reads the system clock');
    for (const name of ['RequestSignInCodeHandler.cs.txt', 'VerifySignInCodeHandler.cs.txt', 'VerifySignInLinkHandler.cs.txt', 'SignOutHandler.cs.txt', 'SignOutEverywhereHandler.cs.txt']) {
      const handler = identity(name);
      const useCase = name.replace('Handler.cs.txt', '');
      must(handler, [new RegExp(`^namespace <Application\\.Namespace>\\.Identity\\.Handlers\\.${useCase};$`, 'm'), new RegExp(`public interface I${useCase}Handler`), new RegExp(`public sealed class ${useCase}Handler\\(`), new RegExp(`Handle\\(${useCase}Command command, CancellationToken cancellationToken\\)`)], name);
      assert.doesNotMatch(codeOf(handler), /EntityFrameworkCore|IConfiguration|HttpClient|DataStore|\bcatch\b|\btry\b|ILogger/, `${name} depends on EF Core, configuration, an HTTP client, the data store or a logger, or catches`);
      assert.ok((codeOf(handler).match(/SaveAsync\(/g) ?? []).length >= 1, `${name} never saves`);
    }
    const query = identity('GetCurrentUserQuery.cs.txt');
    must(query, [/^namespace <Application\.Namespace>\.Identity\.Queries\.GetCurrentUser;$/m, /public interface IGetCurrentUserQuery/, /public sealed class GetCurrentUserQuery\(ICurrentUser currentUser, IReadOnlyDataStore store\) : IGetCurrentUserQuery/, /store\.Query<User>\(\)/], 'GetCurrentUserQuery');
    assert.doesNotMatch(codeOf(query), /Repository|IUnitOfWork|SaveAsync|SaveChanges/, 'the query uses a repository or saves');
    const infrastructure = identity('IdentityInfrastructure.cs.txt');
    must(infrastructure, [/^namespace <Application\.Namespace>\.Identity\.Infrastructure;$/m, /IEntityTypeConfiguration<User>/, /IEntityTypeConfiguration<SignInChallenge>/, /IEntityTypeConfiguration<Session>/, /IEntityTypeConfiguration<SignInRequestEntry>/,
      /ToTable\("Users"\)/, /ToTable\("SignInChallenges"\)/, /ToTable\("Sessions"\)/, /ToTable\("SignInRequestEntries"\)/, /class UserRepository\(DataStore store\) : IUserRepository/, /class SignInChallengeRepository\(DataStore store\) : ISignInChallengeRepository/, /class SessionRepository\(DataStore store\) : ISessionRepository/, /class SignInRequestEntryRepository\(DataStore store\) : ISignInRequestEntryRepository/], 'IdentityInfrastructure');
    assert.doesNotMatch(codeOf(infrastructure), /SaveChanges|SaveAsync|EnsureCreated|Migrate\(/, 'a repository saves on its own or lets EF Core make the schema');
    const contracts = identity('IdentityContracts.cs.txt');
    must(contracts, [/^namespace <Solution>\.Contracts\.Identity;$/m, /public sealed record RequestSignInCodeCommand\(/, /public sealed record VerifySignInCodeCommand\(/, /public sealed record VerifySignInLinkCommand\(/, /public sealed record SignOutCommand;/, /public sealed record SignOutEverywhereCommand;/,
      /public sealed record SignInRequestedDto\(string Message\);/, /public sealed record SignedInDto\(Guid UserId, Guid SessionId, string SessionToken, DateTimeOffset ExpiresAt\);/, /public sealed record CurrentUserDto\(Guid Id, string Name, string Email\);/, /public interface IAuthApi/,
      /\[Post\("\/api\/auth\/request-code"\)\]/, /\[Post\("\/api\/auth\/verify-code"\)\]/, /\[Post\("\/api\/auth\/verify-link"\)\]/, /\[Post\("\/api\/auth\/sign-out"\)\]/, /\[Post\("\/api\/auth\/sign-out-everywhere"\)\]/, /\[Get\("\/api\/auth\/me"\)\]/], 'IdentityContracts');
    assert.doesNotMatch(contracts, /\[Get\("\/api\/auth\/verify|\{token\}|\{code\}/, 'the code or the token travels in a path or a query');
    const controller = identity('AuthController.cs.txt');
    must(controller, [/^namespace <Api\.Namespace>\.Controllers;$/m, /\[ApiController\]/, /\[Route\("api\/auth"\)\]/, /public sealed class AuthController\(\s*IRequestSignInCodeHandler requestCode,\s*IVerifySignInCodeHandler verifyCode,\s*IVerifySignInLinkHandler verifyLink,\s*ISignOutHandler signOut,\s*ISignOutEverywhereHandler signOutEverywhere,\s*IGetCurrentUserQuery currentUser\) : ControllerBase/,
      /\[HttpPost\("request-code"\)\]\s*\[AllowAnonymous\]\s*\[EnableRateLimiting\(ApiIdentitySetup\.AnonymousPolicy\)\]/, /\[HttpPost\("verify-code"\)\]\s*\[AllowAnonymous\]\s*\[EnableRateLimiting\(ApiIdentitySetup\.AnonymousPolicy\)\]/, /\[HttpPost\("verify-link"\)\]\s*\[AllowAnonymous\]\s*\[EnableRateLimiting\(ApiIdentitySetup\.AnonymousPolicy\)\]/,
      /\[HttpPost\("sign-out"\)\]/, /\[HttpPost\("sign-out-everywhere"\)\]/, /\[HttpGet\("me"\)\]/, /\.ToActionResult\(this, /], 'AuthController');
    assert.equal((controller.match(/\[AllowAnonymous\]/g) ?? []).length, 3, 'not exactly the three anonymous endpoints are public');
    assert.doesNotMatch(codeOf(controller), /\btry\b|\bcatch\b|\bif\b|Problem\(|StatusCode\(|BadRequest\(|Hash|Random|SignInAsync|SignOutAsync|Claim/, 'the controller holds a part of the flow');
    const setup = identity('ApiIdentitySetup.cs.txt');
    must(setup, [/^namespace <Api\.Namespace>\.Identity;$/m, /public const string AnonymousPolicy = "anonymous-sign-in";/, /public static WebApplicationBuilder AddApiIdentity\(this WebApplicationBuilder builder\)/, /public static WebApplication UseApiIdentity\(this WebApplication app\)/,
      /AddAuthorizationBuilder\(\)[\s\S]*?\.SetFallbackPolicy\(new AuthorizationPolicyBuilder\(\)\.RequireAuthenticatedUser\(\)\.Build\(\)\)/, /AddSingleton<ICurrentUser, HttpCurrentUser>\(\)/, /AddSingleton<ICurrentSession, HttpCurrentSession>\(\)/, /AddScoped<ISessionTokenValidator>\(/,
      /app\.UseRateLimiter\(\)/, /OnValidatePrincipal/], 'ApiIdentitySetup');
  });

  test('Scaffold AC-15: the sign-in templates draw the code and the token from the cryptographic generator, store the HMAC and the hash and never the values, read the server key from configuration and refuse to start outside Development without it, and compare in constant time; no template holds Random, a fixed code, or a comparison with == on a hash', () => {
    const domain = codeOf(identity('IdentityDomain.cs.txt'));
    must(domain, [/RandomNumberGenerator\.GetInt32\(0, 1_000_000\)/, /RandomNumberGenerator\.GetBytes\(32\)/, /HMACSHA256\.HashData\(/, /SHA256\.HashData\(/, /CryptographicOperations\.FixedTimeEquals\(/], 'IdentityDomain');
    assert.equal((domain.match(/CryptographicOperations\.FixedTimeEquals\(/g) ?? []).length, 2, 'the code and the token are not both compared in constant time');
    assert.doesNotMatch(domain, /\bstring\?? (?:Code|Token) \{ get|public string\?? (?:Code|Token)\b|\b(?:code|token) = [^\n]*;\s*\n\s*(?:this\.)?(?:Code|Token) =/, 'the challenge keeps the code or the token as a value');
    must(domain, [/string CodeHash \{ get/, /string TokenHash \{ get/, /HMACSHA256\.HashData\(serverKey, [^\n]*\{id:N\}:\{code\}/], 'the challenge stores the hashes');
    must(domain, [/public static Guid\? IdOf\(/, /!IsOpenAt\(now\) \|\| !Tokens\.Matches\(TokenHash, token\)/, /public bool HasToken\(string token\) => Tokens\.Matches\(TokenHash, token\);/], 'a token is found by its id and checked in constant time');
    must(identity('VerifySignInLinkHandler.cs.txt'), [/Tokens\.IdOf\(command\.Token\)/, /challenges\.FindByIdAsync\(/], 'VerifySignInLinkHandler');
    must(identity('ApiIdentitySetup.cs.txt'), [/Tokens\.IdOf\(sessionToken\)/, /session\.HasToken\(sessionToken\)/], 'the session token is found by its id and checked in constant time');
    const setup = identity('ApiIdentitySetup.cs.txt');
    must(setup, [/ServerKeySetting = "Identity:ServerKey"/, /configuration\[ServerKeySetting\]/, /if \(!environment\.IsDevelopment\(\)\)[\s\S]*?throw new InvalidOperationException\(\$"\{ServerKeySetting\} is not configured/, /Convert\.FromBase64String\(/, /RandomNumberGenerator\.GetBytes\(32\)/], 'the server key');
    for (const name of SIGN_IN_CODE) {
      const code = codeOf(identity(name));
      assert.doesNotMatch(code, /\bnew Random\b|Random\.Shared|\bRandom\(/, `${name} draws from Random`);
      assert.doesNotMatch(code, /"\d{6}"|"000000"|"123456"/, `${name} holds a fixed code`);
      // No template compares a hash with ==, not even in a query: a row is found by the id its token starts with, and the token is then checked in constant time.
      assert.doesNotMatch(code, /Hash\s*==|==\s*\w*Hash\b|Hash\s*!=|!=\s*\w*Hash\b|\.SequenceEqual\(|Hash\.Equals\(|Equals\(\w*Hash|FindByTokenHash/, `${name} compares a hash with == or SequenceEqual, or looks a row up by its hash`);
      assert.doesNotMatch(code, /IsDevelopment\(\)\s*\|\||AlwaysValid|SkipVerification|BypassSignIn|MasterCode/, `${name} holds a bypass`);
    }
    assert.doesNotMatch(codeOf(identity('IdentityDomainTests.cs.txt')) + codeOf(identity('SignInApiTests.cs.txt')), /\bnew Random\b|Random\.Shared/, 'a test draws from Random');
  });

  test('Scaffold AC-16: the sign-in API test template holds one named test, carrying AC-16, for each case of the challenge', () => {
    const tests = signInTests().filter((t) => t.ac.includes('AC-16'));
    for (const statement of [/same_status_and_body_for_a_known_and_an_unknown_address_and_mail_only_for_the_known_one/, /A_right_code_signs_in/, /A_wrong_code_fails_with_the_one_answer/, /The_sixth_attempt_fails_even_with_the_right_code/,
      /A_code_after_ten_minutes_fails/, /A_code_used_twice_fails/, /After_a_second_request_the_first_code_fails_and_the_second_works/, /A_right_link_token_signs_in_and_a_used_one_fails/, /An_unknown_address_with_any_code_gets_the_one_answer/]) {
      assert.ok(tests.some((t) => statement.test(t.name)), `no AC-16 test ${statement}`);
    }
    for (const t of tests) assert.ok(!t.skipped && !t.empty && t.rules.includes('BR-15'), `${t.name} is skipped, empty or does not carry BR-15`);
    const text = identity('SignInApiTests.cs.txt');
    must(text, [/HttpStatusCode\.Accepted/, /SignInChallenge\.FailureMessage/, /api\.Clock\.Advance\(SignInChallenge\.Lifetime/, /api\.Mail\.Sent/, /#token=/], 'SignInApiTests');
    assert.doesNotMatch(codeOf(text), /Substitute\.For|RemoveAll</, 'the API tests fake something of Application');
  });

  test('Scaffold AC-17: the same template holds a test for each limit: the sixth request for one address within 15 minutes answers 429, also for an unknown address; the twenty-first anonymous call from one client address within the hour answers 429', () => {
    const tests = signInTests().filter((t) => t.ac.includes('AC-17'));
    for (const statement of [/The_sixth_request_for_one_address_within_fifteen_minutes_answers_429/, /The_sixth_request_for_an_unknown_address_within_fifteen_minutes_answers_429/, /The_twenty_first_anonymous_call_from_one_client_address_within_the_hour_answers_429/]) {
      assert.ok(tests.some((t) => statement.test(t.name)), `no AC-17 test ${statement}`);
    }
    for (const t of tests) assert.ok(!t.skipped && !t.empty && t.rules.includes('BR-16'), `${t.name} is skipped, empty or does not carry BR-16`);
    must(identity('SignInApiTests.cs.txt'), [/HttpStatusCode\.TooManyRequests/, /SignInRequestEntry\.RequestsPerWindow/, /ApiIdentitySetup\.AnonymousCallsPerHour/], 'SignInApiTests');
  });

  test('Scaffold AC-18: the same template holds a test for each case of the session: sign-out refuses the cookie and the token; sign-out-everywhere refuses a second session on both paths; a session unused for 30 days; a session 90 days old though used the day before; me answers 401 without a session; an endpoint without an attribute answers 401 to an anonymous call', () => {
    const tests = signInTests().filter((t) => t.ac.includes('AC-18'));
    for (const statement of [/After_sign_out_the_cookie_is_refused_and_the_token_is_refused/, /After_sign_out_everywhere_a_second_session_of_the_same_user_is_refused_on_both_paths/, /A_session_unused_for_thirty_days_is_refused/, /A_session_ninety_days_old_is_refused_though_used_the_day_before/,
      /Me_answers_401_without_a_session/, /An_endpoint_without_an_attribute_answers_401_to_an_anonymous_call/]) {
      assert.ok(tests.some((t) => statement.test(t.name)), `no AC-18 test ${statement}`);
    }
    for (const t of tests) assert.ok(!t.skipped && !t.empty && (t.rules.includes('BR-17') || t.rules.includes('BR-18')), `${t.name} is skipped, empty or does not carry BR-17 or BR-18`);
    must(identity('SignInApiTests.cs.txt'), [/Session\.IdleLifetime/, /Session\.MaximumLifetime/, /AuthenticationHeaderValue\("Bearer"/, /HandleCookies = false/], 'SignInApiTests');
    assert.equal(signInTests().filter((t) => t.ac.length === 0).length, 0, 'a sign-in API test carries no criterion');
  });

  test('Scaffold AC-19: no sign-in template logs an e-mail address, a code or a token; the development mail sender is registered only in Development and the start-up check refuses it elsewhere; a log line names a user by id', () => {
    for (const name of [...SIGN_IN_CODE, 'ClientAuthentication.cs.txt', 'SignInViewModel.cs.txt']) {
      const code = codeOf(identity(name));
      for (const call of code.match(/\b(?:Log\w*|logger\.\w+)\([^;]*\)/g) ?? []) {
        assert.doesNotMatch(call, /\b(?:email|address|code|token|mail\.To|normalizedEmail|sessionToken|command\.\w+)\b/i, `${name} logs an e-mail address, a code or a token: ${call}`);
      }
      assert.doesNotMatch(code, /Console\.Write/, `${name} writes to the console`);
    }
    const setup = identity('ApiIdentitySetup.cs.txt');
    must(setup, [/if \(builder\.Environment\.IsDevelopment\(\)\)\s*\{\s*builder\.Services\.AddSingleton<IMailSender, LogMailSender>\(\);/, /sender is LogMailSender && !app\.Environment\.IsDevelopment\(\)[\s\S]*?throw new InvalidOperationException/, /GetService<IMailSender>\(\)[^\n]*\?\? throw new InvalidOperationException/,
      /public sealed partial class LogMailSender\(ILogger<LogMailSender> logger\) : IMailSender/], 'the development mail sender');
    assert.doesNotMatch(codeOf(setup).match(/class LogMailSender[\s\S]*?^}/m)?.[0] ?? '', /mail\.To/, 'the development sender logs the address');
  });

  test('Scaffold AC-14: the client: the page asks the address then the code, reads the link\'s fragment through its code-behind, and holds no logic; the view model calls the service delegate and the authentication state, never a Refit client; the authentication state comes from me and is anonymous when that call fails; the browser holds the token and its expiry only', () => {
    const page = identity('SignInPage.razor.txt');
    must(page, [/^@\* Goes to: src\/Host\/<SubSystem>\/Client\/Identity\/Pages\/SignInPage\.razor/, /^@page "\/sign-in"$/m, /@bind="ViewModel\.Email"/, /@bind="ViewModel\.Code"/, /ViewModel\.CodeRequested/, /ViewModel\.User/, /ViewModel\.Message/, /SignOutEverywhereAsync/], 'SignInPage.razor');
    assert.doesNotMatch(page, /@code|@inject|HttpClient|IAuthApi/, 'the page holds logic or a client of its own');
    const codeBehind = identity('SignInPage.razor.cs.txt');
    must(codeBehind, [/^namespace <Client\.Namespace>\.Identity\.Pages;$/m, /public partial class SignInPage/, /ISignInViewModel ViewModel/, /NavigationManager Navigation/, /\[SupplyParameterFromQuery\(Name = "returnUrl"\)\]/, /\.Fragment/, /ViewModel\.LoadAsync\(/], 'SignInPage.razor.cs');
    assert.doesNotMatch(codeOf(codeBehind), /HttpClient|IAuthApi|IAuthServiceDelegate|localStorage/, 'the code-behind skips the view model');
    const viewModel = identity('SignInViewModel.cs.txt');
    must(viewModel, [/^namespace <Client\.Namespace>\.Identity;$/m, /public interface ISignInViewModel/, /public sealed class SignInViewModel\(IAuthServiceDelegate auth, ApiAuthenticationStateProvider authenticationState\) : ISignInViewModel/, /Task LoadAsync\(string fragment, CancellationToken cancellationToken\)/,
      /Task RequestCodeAsync\(CancellationToken cancellationToken\)/, /Task VerifyCodeAsync\(CancellationToken cancellationToken\)/, /Task SignOutAsync\(CancellationToken cancellationToken\)/, /Task SignOutEverywhereAsync\(CancellationToken cancellationToken\)/, /public static string ReturnTo\(string\? requested\)/], 'SignInViewModel');
    assert.doesNotMatch(codeOf(viewModel), /IAuthApi|HttpClient|ApiException|IJSRuntime/, 'the view model calls the Refit client, an HttpClient or the browser');
    const authentication = identity('ClientAuthentication.cs.txt');
    must(authentication, [/^namespace <Client\.Namespace>\.Identity;$/m, /public interface IClientSession : ISessionTokenStore/, /public sealed class BrowserSession\(IJSRuntime js, TimeProvider clock\) : IClientSession/, /"localStorage\.getItem"/, /"localStorage\.setItem"/, /"localStorage\.removeItem"/,
      /public sealed class ApiAuthenticationStateProvider\(IAuthServiceDelegate auth, IClientSession session\) : AuthenticationStateProvider/, /auth\.MeAsync\(/, /new ClaimsPrincipal\(new ClaimsIdentity\(\)\)/, /NotifyAuthenticationStateChanged\(/,
      /public interface IAuthServiceDelegate/, /public sealed class AuthServiceDelegate\(IAuthApi api\) : IAuthServiceDelegate/, /ServiceCalls\.CallAsync\(/], 'ClientAuthentication');
    assert.doesNotMatch(codeOf(authentication), /"name"|"email"|Name\b[^\n]*setItem|Email\b[^\n]*setItem/, 'the browser storage holds a name or an e-mail address');
    const app = identity('App.razor.txt');
    must(app, [/^@\* Goes to: src\/Host\/<SubSystem>\/Client\/App\.razor/, /<AuthorizeRouteView RouteData="@routeData" DefaultLayout="@typeof\(Layout\.MainLayout\)">/, /<NotAuthorized>\s*<RedirectToSignIn \/>/, /<FocusOnNavigate /], 'App.razor');
    must(identity('RedirectToSignIn.razor.txt'), [/^@\* Goes to: src\/Host\/<SubSystem>\/Client\/Identity\/RedirectToSignIn\.razor/, /@inject NavigationManager Navigation/, /sign-in\?returnUrl=/], 'RedirectToSignIn.razor');
    const result = scaffold('ServiceResult.cs.txt', 'ServiceCalls.cs.txt');
    must(result, [/^namespace <Client\.Namespace>\.Shared\.Services;$/m, /public sealed record ServiceResult<T>\(T\? Value, string\? Error\);/, /public static class ServiceCalls/, /catch \(ApiException exception\)/, /catch \(HttpRequestException/], 'ServiceResult');
    assert.doesNotMatch(scaffold('sample/SamplesServiceDelegate.cs.txt'), /record ServiceResult/, 'the sample still defines ServiceResult');
  });

  test('Scaffold AC-14: a test at each level: the rules as unit tests (the challenge and the session, each case of BR-15 and BR-17); the page with bUnit on the client\'s real registrations, faking only the API client and the browser', () => {
    const domainTests = identity('IdentityDomainTests.cs.txt');
    must(domainTests, [/^namespace <Solution>\.Test\.Unit\.Identity;$/m, /\[Trait\("Rule", "BR-15"\)\]/, /\[Trait\("Rule", "BR-17"\)\]/, /SignInChallenge\.Create\(/, /Session\.Create\(/, /SignInChallenge\.MaximumAttempts/, /SignInChallenge\.Lifetime/, /Session\.IdleLifetime/, /Session\.MaximumLifetime/, /\.VerifyCode\(/, /\.VerifyToken\(/, /\.Revoke\(/], 'IdentityDomainTests');
    assert.ok(facts(domainTests).length >= 10, 'fewer than ten rule tests');
    for (const t of facts(domainTests)) assert.ok(!t.skipped && !t.empty && t.rules.length > 0, `${t.name} is skipped, empty or carries no rule`);
    const pageTests = identity('SignInPageTests.cs.txt');
    must(pageTests, [/^namespace <Solution>\.Test\.Integration\.Identity;$/m, /public sealed class <SubSystem>SignInPageTests : BunitContext/, /Services\.AddClient\(configuration\)/, /Services\.RemoveAll<IAuthApi>\(\)/, /Services\.RemoveAll<IClientSession>\(\)/, /Substitute\.For<IAuthApi>\(\)/, /Substitute\.For<IClientSession>\(\)/, /Render<SignInPage>\(\)/,
      /\[Trait\("Rule", "BR-13"\)\]/, /#token=/, /WaitForAssertion\(/], 'SignInPageTests');
    assert.deepEqual((pageTests.match(/RemoveAll<(\w+)>/g) ?? []).sort(), ['RemoveAll<IAuthApi>', 'RemoveAll<IClientSession>', 'RemoveAll<ISessionTokenStore>'], 'the page tests fake something else of the client');
  });

  test('Scaffold AC-14: the guideline says where each sign-in template goes, and the registration template carries the sign-in lines between markers', () => {
    const rule = scaffoldRule();
    const section = rule.slice(rule.indexOf('## The reference feature'));
    for (const name of IDENTITY_TEMPLATES) assert.match(section, new RegExp(`\\| \`${name.replace(/[.]/g, '\\.')}\` \\| \`[^|]+\``), `the guideline does not say where ${name} goes`);
    assert.match(section, /^\| `[^|]*Client\/Shared\/Services\/` \| [^|]*`ServiceResult\.cs\.txt`/m, 'the guideline does not say where ServiceResult goes');
    const registration = scaffold('ClientRegistration.cs.txt');
    const inside = [];
    let open = false;
    for (const line of registration.split(/\r?\n/)) {
      if (line.trim() === '// <sign-in>') open = true;
      else if (line.trim() === '// </sign-in>') open = false;
      else if (open) inside.push(line);
    }
    must(inside.join('\n'), [/AddAuthorizationCore\(\)/, /AddCascadingAuthenticationState\(\)/, /AddScoped<IClientSession, BrowserSession>\(\)/, /AddScoped<ApiAuthenticationStateProvider>\(\)/, /AddRefitGeneratedClient<IAuthApi>\(ApiJsonContext\.Default\)/, /AddScoped<ISignInViewModel, SignInViewModel>\(\)/], 'the sign-in block of ClientRegistration');
    must(applySignIn(scaffold('ApiJsonContext.cs.txt'), true), [/\[JsonSerializable\(typeof\(SignedInDto\)\)\]/], 'ApiJsonContext with the sign-in');
    assert.doesNotMatch(codeOf(applySignIn(scaffold('ApiJsonContext.cs.txt'), false)), /SignIn|Identity|SignedIn|CurrentUser/, 'without sign-in a sign-in name is left in ApiJsonContext');
    assert.doesNotMatch(codeOf(applySignIn(registration, false)), /Auth|SignIn|Identity|Session/, 'without sign-in a sign-in name is left in ClientRegistration');
    for (const name of ['ApiProgram.cs.txt', 'sample/SamplesPage.razor.txt']) assert.match(scaffold(name), /^\/\/ <sign-in>$/m, `${name} carries no sign-in marker`);
  });
});

describe('Scaffold slice 1: nothing of the reference solution (AC-19, from the first slice on)', () => {
  test('Scaffold AC-19: no file of dotnet-scaffold holds a name, a domain, an identifier or a secret pattern of the reference solution', () => {
    const files = packSources(KIT, SCAFFOLD);
    assert.ok(files.some((s) => s.text.length > 5000), 'the pack holds no guideline to scan');
    for (const source of files) {
      for (const term of REFERENCE_NAMES) assert.doesNotMatch(source.text, term, `${source.rel} holds a name of the reference`);
      assert.doesNotMatch(source.text, GUID, `${source.rel} holds an identifier`);
      assert.deepEqual(source.text.match(/\b[a-z0-9-]+(?:\.[a-z0-9-]+)*\.(?:com|net|be|org|io)\b/g) ?? [], [], `${source.rel} holds a domain`);
      assert.deepEqual(br5Violations(source.text), [], `${source.rel} holds a secret pattern`);
    }
  });
});

// ScaffoldPack slice 5 (kit 3.15.0, AC-21, AC-22): the skill scaffold-solution, as text. The kit cannot run a pack's skill
// in a test: what the skill does is the owner's human check. Its install is checked in installer.test.mjs (AC-22), its
// statement about a job in unattended.test.mjs, the README, the setup skill, plan-roadmap and the version in porting.test.mjs.
const SCAFFOLD_SKILL = 'scaffold-solution';
const scaffoldSkill = () => readFileSync(join(KIT, 'packs', SCAFFOLD, 'skills', SCAFFOLD_SKILL, 'SKILL.md'), 'utf8');
/** The text of a numbered section of the skill: from its heading to the next one of its level. */
const scaffoldSkillSection = (heading) => {
  const lines = scaffoldSkill().split(/\r?\n/);
  const start = lines.findIndex((line) => line.startsWith(`## ${heading}`));
  assert.notEqual(start, -1, `the skill has no section ${heading}`);
  const end = lines.findIndex((line, index) => index > start && line.startsWith('## '));
  return lines.slice(start + 1, end === -1 ? undefined : end).join('\n');
};
/** The text of the skill above its first numbered section. */
const scaffoldSkillTop = () => scaffoldSkill().split(/^## 1\. /m)[0];

describe('Scaffold slice 5: the pack declares the skill scaffold-solution (AC-22)', () => {
  test('Scaffold AC-22: the pack declares the skill scaffold-solution beside its script, and its file exists under that name', () => {
    const pack = readPack(KIT, SCAFFOLD);
    assert.deepEqual(pack.skills, [SCAFFOLD_SKILL]);
    assert.deepEqual(pack.scripts, ['scaffold.mjs']);
    const targets = new Set(packSources(KIT, SCAFFOLD).map((s) => s.target));
    assert.ok(targets.has(`.claude/skills/${SCAFFOLD_SKILL}/SKILL.md`), 'the skill has no file');
    assert.equal(frontmatterName(scaffoldSkill()), SCAFFOLD_SKILL);
    must(frontmatterField(scaffoldSkill(), 'description'), [/once in a project without a solution/, /`scripts\/scaffold\.mjs`/, /`dotnet build` and `dotnet test`/, /Project settings/, /never commits/], 'the skill\'s description');
    must(pack.description, [/skill scaffold-solution/], 'the pack\'s description');
  });

  test('Scaffold AC-22: the guideline names the skill as what writes the solution', () => {
    must(scaffoldRule(), [/skill `scaffold-solution` writes the solution[^\n]*`scripts\/scaffold\.mjs`/], 'the guideline');
  });
});

describe('Scaffold slice 5: the skill scaffold-solution says what it does and never does (AC-21)', () => {
  test('Scaffold AC-21: it reads the guideline and what the folder holds, and stops in a folder that already holds a solution', () => {
    must(scaffoldSkillSection('1. Read'), [/change nothing yet/, /`\.claude\/rules\/architecture-dotnet-solution\.md`/, /`scripts\/scaffold\.mjs`/, /`\.claude\/templates\/dotnet-scaffold\/`/,
      /What the folder holds/, /`\.sln` or `\.slnx`/, /a project under `src\/`/, /stop[^\n]*the script only starts one/i,
      /dotnet --version/, /\.NET 10/], 'step 1');
  });

  test('Scaffold AC-21: it shows what it found and asks four things in one round, recommended answer first: the name (the folder\'s), the subsystems and which have a client, sign-in (yes), the sample (yes)', () => {
    const ask = scaffoldSkillSection('2. Show and ask');
    must(ask, [/Show what was found/, /in one round, each with the recommended answer first/,
      /^\| The solution's name \| the folder's name/m, /^\| The subsystems, and which of them has a browser client \|/m, /^\| Sign-in by e-mail and code \| yes/m, /^\| The sample slice \| yes/m,
      /BR-11/, /In a job, ask nothing/], 'step 2');
    assert.equal(ask.split(/\r?\n/).filter((line) => line.startsWith('| ') && !line.startsWith('| Question')).length, 4, 'the skill asks something other than its four questions');
  });

  test('Scaffold AC-21: it runs plan and shows it, and runs apply only on the owner\'s go', () => {
    must(scaffoldSkillSection('3. Plan, then apply'), [/`node scripts\/scaffold\.mjs plan --name <Solution> --subsystems <A>\[,<B>\]/, /`--api-only <B>`/, /`--no-auth`/, /`--no-sample`/,
      /Show the plan/, /only on the owner's go/, /`node scripts\/scaffold\.mjs apply`/, /without a go[^\n]*nothing is written/i,
      /A refusal or a failed `dotnet` command[^\n]*stop/i], 'step 3');
  });

  test('Scaffold AC-21: it proves the result with dotnet build and dotnet test, repairs only what it wrote, and says plainly when the integration tests could not run', () => {
    must(scaffoldSkillSection('4. Prove the result'), [/`dotnet build`/, /`dotnet test`/, /repairs only what it wrote/i, /never[^\n]*turns a rule off|never[^\n]*skip/i,
      /`TEST_SQLSERVER`/, /local instance `\.`/, /When no SQL Server answers[^\n]*say so plainly[^\n]*name what is missing[^\n]*not proven/i, /Do not claim the solution is proven/], 'step 4');
  });

  test('Scaffold AC-21: it writes the Project settings: the Verification Commands, the Test levels with the three projects, the reference feature, the Human check, the risk areas Identity and Migrations', () => {
    must(scaffoldSkillSection('5. Write the Project settings'), [/`CLAUDE\.md` § Project settings/, /Verification Commands/, /`\.claude\/spec-driven\.json`/, /`verify\.commands`/,
      /Test levels/, /`src\/Test\/Unit\/`/, /`src\/Test\/Integration\/`/, /`src\/Test\/Architecture\/`/, /\*\*Test projects\*\*/,
      /\*\*Reference feature\*\*: `Samples`/, /with `--no-sample`[^\n]*`Identity`/, /\*\*Human check\*\*/, /\*\*Risk areas\*\*[^\n]*`Identity`[^\n]*`Migrations`/,
      /\*\*Criterion ids on tests\*\*[^\n]*\[Trait\("AC", "AC-<n>"\)\]/], 'step 5');
  });

  test('Scaffold AC-21: in a port it runs inside the first roadmap item, P-000, on that item\'s branch, takes the name and subsystems from the roadmap, and writes the sample only when no item crosses every layer', () => {
    const line = scaffoldSkillTop().split(/\r?\n/).find((l) => l.startsWith('**In a port**')) ?? '';
    must(line, [/porting process leads/, /first roadmap item, `P-000`/, /on that item's branch/, /name and the subsystems come from the roadmap/, /sample slice[^\n]*only when the roadmap has no item yet that crosses every layer/, /architecture of the target/], 'the skill\'s In a port line');
  });

  test('Scaffold AC-21: it never commits, pushes, signs in anywhere, creates a database outside the tests, or writes a secret; for the server key it writes the setting\'s name and user secrets', () => {
    const top = scaffoldSkillTop();
    must(top, [/never commits, never pushes, never signs in anywhere, never creates a database outside the tests, and never writes a secret/, /`Identity:ServerKey`/, /user secrets/], 'the skill, above its steps,');
    assert.doesNotMatch(scaffoldSkill(), /\bgit (?:commit|push)\b|\baz login\b|sqlcmd|CREATE DATABASE/i, 'the skill names a command that commits, signs in or creates a database');
  });

  test('Scaffold AC-21: it ends by naming setup-azure-deploy as the next step, and its final answer says what was written, proven and taken', () => {
    must(scaffoldSkillSection('6. Final answer'), [/what the script wrote and kept/i, /build and the tests said/i, /values taken without asking/i, /`setup-azure-deploy`[^\n]*next step/, /Nothing is committed/], 'step 6');
  });

  test('Scaffold AC-21: it names no agent or skill outside its pack and the packs it needs', () => {
    assert.deepEqual(references(scaffoldSkill()), []);
    const own = new Set([SCAFFOLD, 'dotnet-shared', 'blazor-wasm-azure', 'azure-deploy']);
    const others = ['setup', 'new-feature', 'investigate', 'write-spec', 'build-slice', 'amend-spec', 'bugfix', 'spec-critic', 'spec-reviewer',
      ...packs.filter((name) => !own.has(name)).flatMap((name) => { const p = readPack(KIT, name); return [...p.agents, ...p.skills]; })];
    assert.ok(others.includes('plan-roadmap') && others.includes('port-item'), 'the porting pack\'s skills');
    for (const name of others) assert.doesNotMatch(scaffoldSkill(), new RegExp(`(?:^|[\\s\`/(])${name}(?:[\\s\`.,;:)]|$)`, 'm'), `the skill names ${name}, which is not of its pack or a pack it needs`);
  });
});

// OneTypePerFile slice 1 (kit 3.32.0, AC-2): every C# template of dotnet-scaffold (the sign-in's, under identity/, follow in slice 2)
// and of blazor-wasm-azure declares one top-level type, or types that differ only in their type parameters, is named after it,
// says in its header that it goes to a file of that name, and is listed in its pack.json.
describe('OneTypePerFile AC-2: one type per template', () => {
  const sources = (pack, folder) => readdirSync(join(KIT, 'packs', pack, 'templates', folder), { recursive: true })
    .map((rel) => String(rel).split('\\').join('/'))
    .filter((rel) => rel.endsWith('.cs.txt') && !rel.startsWith('identity/') && !rel.endsWith('.razor.cs.txt'))
    .map((rel) => ({ pack, folder, rel, text: readFileSync(join(KIT, 'packs', pack, 'templates', folder, rel), 'utf8') }));
  const all = [...sources(SCAFFOLD, SCAFFOLD), ...sources(WASM, WASM)];

  test('each C# template declares one type, is named <Type>.cs.txt and goes to <Type>.cs (a placeholder prefix or suffix, as <SubSystem>, aside)', () => {
    assert.ok(all.length > 50, `the scan found ${all.length} templates`);
    const broken = [];
    for (const { rel, text } of all) {
      const types = topLevelTypes(text.replace(/<(?:SubSystem|Solution|Application\.Namespace|Client\.Namespace|Api\.Namespace)>/g, 'X'));
      const base = rel.split('/').pop().replace(/\.cs\.txt$/, '');
      const goes = /^\/\/ Goes to: (\S+)/.exec(text)?.[1]?.split('/').pop()?.replace(/\.cs$/, '');
      const named = (name) => name === base || name.endsWith(base) || base.endsWith(name);
      if (types.length !== 1 || !named(types[0]) || goes === undefined || !named(goes) || (goes !== base && !goes.endsWith(base) && !base.endsWith(goes))) broken.push(`${rel}: types ${types.join(', ') || 'none'}, goes to ${goes}`);
    }
    assert.deepEqual(broken, []);
  });

  test('no grouped template of the split is left, and every template of the scan is listed in its pack.json', () => {
    for (const gone of ['SharedDomain', 'SharedInfrastructure', 'sample/SampleContracts', 'sample/SampleDomain', 'sample/SampleInfrastructure']) {
      assert.ok(!existsSync(join(KIT, 'packs', SCAFFOLD, 'templates', SCAFFOLD, `${gone}.cs.txt`)), `${gone}.cs.txt is left`);
    }
    for (const pack of [SCAFFOLD, WASM]) {
      const listed = new Set(JSON.parse(readFileSync(join(KIT, 'packs', pack, 'pack.json'), 'utf8')).templates);
      for (const { rel } of all.filter((s) => s.pack === pack)) assert.ok(listed.has(`${pack}/${rel}`), `${rel} is not in the pack.json of ${pack}`);
    }
  });
});

// Unreleased (the .NET best-practice review of 2026-12-16, and Central's answers for the owner the same day): the language rules
// of every C# repository are the coding guideline of dotnet-shared (C-1 to C-11); the dotnet-scaffold guideline keeps BR-20 and
// BR-21 for what its architecture adds; the build settings make the build check what it can, the private field names among them.
const codingRule = () => readFileSync(join(KIT, 'packs', 'dotnet-shared', 'rules', 'coding-csharp.md'), 'utf8');
/** The text of rule C-<n> of the coding guideline: from its heading to the next heading. */
const codingC = (n) => {
  const lines = codingRule().split(/\r?\n/);
  const start = lines.findIndex((line) => new RegExp(`^### C-${n}: `).test(line));
  assert.notEqual(start, -1, `the coding guideline has no heading for C-${n}`);
  const end = lines.findIndex((line, i) => i > start && /^#{1,3} /.test(line));
  return lines.slice(start, end === -1 ? undefined : end).join('\n');
};
/** The lines of the coding guideline's fenced block of the given language, without the blank ones. */
const fenced = (language) => {
  const match = new RegExp('```' + language + '\\r?\\n([\\s\\S]*?)```').exec(codingRule());
  assert.ok(match, `the coding guideline has no ${language} block`);
  return match[1].split(/\r?\n/).map((line) => line.trim()).filter(Boolean);
};

describe('Unreleased: the coding guideline of dotnet-shared (C-1 to C-11) and the build settings that enforce it', () => {
  const scaffoldTemplate = (name) => readFileSync(join(KIT, 'packs', SCAFFOLD, 'templates', SCAFFOLD, name), 'utf8');

  test('it is a guideline of role coding, loaded for the C# and Razor files and the build files of any C# repository', () => {
    const rule = codingRule();
    assert.deepEqual(frontmatterList(rule, 'paths'), ['**/*.cs', '**/*.razor', '**/*.csproj', 'Directory.Build.props', '.editorconfig']);
    assert.equal(rule.replace(/^---\r?\n[\s\S]*?\r?\n---\r?\n/, '').split(/\r?\n/)[0], '<!-- guideline: coding -->');
  });

  const CODE = {
    // The owner's rule, moved with its wording (OneTypePerFile BR-1).
    1: [/Every `\*\.cs` file under `src\/`, outside `obj` and `bin`, declares at most one top-level type \(class, interface, record, struct, enum or delegate\), and the file is named after it: `<Type>\.cs`, the name without its type parameters\. Types that differ only in their type parameters \(`ServiceResult<T>` and `ServiceResult`\) share that file\. A Razor component's code-behind `<Component>\.razor\.cs` counts as named after `<Component>`\. Nested types stay inside their type\. A file with no type \(global usings\) passes\./,
      /\*\*Enforced by\*\*: the architecture tests/],
    2: [/A private instance field is `_camelCase`; a private static field, `static readonly` included, is `s_camelCase`; a constant is PascalCase/, /An interface starts with `I`/,
      /\*\*Enforced by\*\*: the build \(IDE1006 on the naming rules/],
    3: [/File-scoped namespaces; usings outside the namespace, `System` first, none unnecessary/, /the project's root namespace followed by the folder path/,
      /\*\*Enforced by\*\*: the build \(IDE0161, IDE0065, IDE0005, IDE0130, IDE0011, IDE0049/],
    4: [/no `#nullable disable`/, /`ArgumentNullException\.ThrowIfNull`/, /\*\*Enforced by\*\*: the build \(the nullable warnings, CA1510 to CA1513\)/],
    5: [/No `catch \(Exception\)` and no bare `catch` outside the tests; never an empty catch; a rethrow is `throw;`/, /never `Exception`, `SystemException` or `ApplicationException`/,
      /\*\*Enforced by\*\*: the build \(CA1031 outside the test projects, CA2200, CA2201\)/],
    6: [/No `async void`/, /no `\.Result`, no `\.Wait\(\)`, no `\.GetAwaiter\(\)\.GetResult\(\)`/, /takes a `CancellationToken` as its last parameter when its caller has one, and passes it/,
      /No `ConfigureAwait\(false\)` in application code[^\n]*CA2007 off/, /A class library meant for other applications awaits with `ConfigureAwait\(false\)`/,
      /\*\*Enforced by\*\*: the build \(CA2016[^\n]*`async void` and a blocking wait by the reviewers, on purpose: no threading analyzer package is added/],
    7: [/injected `ILogger<T>`, with a constant message template whose named placeholders are PascalCase, never an interpolated string/, /`\[LoggerMessage\]` partial method/,
      /\*\*Enforced by\*\*: the build \(CA1848, CA2254, CA1727, CA1873\)/],
    8: [/A class is `sealed` unless it is a base class on purpose/, /`sealed record`s, immutable once made/, /no service locator/, /\*\*Enforced by\*\*: the reviewers/],
    9: [/`ValidateOnStart`/, /No secret in code, in `appsettings\*\.json` or in any tracked file/, /A missing required secret stops the host at start outside Development/, /\*\*Enforced by\*\*: /],
    10: [/does not track \(`AsNoTracking`, or a context that never tracks\) and projects to what it returns with `Select`; no lazy loading/, /No query inside a loop over rows/,
      /never `FromSqlRaw` or `ExecuteSqlRaw` with input in it/, /\*\*Enforced by\*\*: [^\n]*EF1002/],
    11: [/named for the behavior and the outcome it proves/, /three parts, arrange, act, assert, in that order, with one act/, /No logic in a test[^\n]*T-7/, /\*\*Enforced by\*\*: the reviewers/],
  };
  for (const [n, statements] of Object.entries(CODE)) {
    test(`the coding guideline states C-${n} with what enforces it`, () => must(codingC(n), statements, `C-${n}`));
  }

  test('C-9 is a security rule (⚠️), every rule says how it is checked, and the rules are C-1 to C-11', () => {
    assert.match(codingRule(), /^### C-9: Configuration and secrets ⚠️$/m);
    for (let n = 1; n <= 11; n++) assert.match(codingC(n), /\*\*Enforced by\*\*: /, `C-${n} has no Enforced by`);
    assert.doesNotMatch(codingRule(), /^### C-12: /m);
  });

  test('§ The build settings: every line it lists is in the scaffold\'s editorconfig.txt and Directory.Build.props, so a scaffolded solution checks what the guideline says', () => {
    const editorconfig = scaffoldTemplate('editorconfig.txt').split(/\r?\n/).map((line) => line.trim());
    const ini = fenced('ini');
    assert.ok(ini.length > 30, `the ini block holds ${ini.length} lines`);
    assert.deepEqual(ini.filter((line) => !editorconfig.includes(line)), [], 'lines of the guideline missing from editorconfig.txt');
    const props = scaffoldTemplate('Directory.Build.props');
    assert.deepEqual(fenced('xml').filter((line) => !props.includes(line)), [], 'lines of the guideline missing from Directory.Build.props');
  });

  test('the scaffold\'s .editorconfig: IDE1006 and the four naming rules as warnings, IDE0005, IDE0130, CA1031 and CA2201 as warnings, CA1031 off only in the tests, CA2007 off with its reason', () => {
    const editorconfig = scaffoldTemplate('editorconfig.txt');
    must(editorconfig, [/^dotnet_diagnostic\.IDE1006\.severity = warning$/m,
      /^dotnet_naming_style\.underscore_camel_case\.required_prefix = _$/m, /^dotnet_naming_symbols\.private_fields\.applicable_accessibilities = private$/m,
      /^dotnet_naming_style\.s_camel_case\.required_prefix = s_$/m, /^dotnet_naming_symbols\.private_static_fields\.required_modifiers = static$/m,
      /^dotnet_naming_symbols\.constant_fields\.required_modifiers = const$/m,
      /^dotnet_diagnostic\.IDE0005\.severity = warning$/m, /^dotnet_style_namespace_match_folder = true$/m, /^dotnet_diagnostic\.IDE0130\.severity = warning$/m,
      /^dotnet_diagnostic\.CA1031\.severity = warning$/m, /^dotnet_diagnostic\.CA2201\.severity = warning$/m, /^dotnet_diagnostic\.CA2007\.severity = none$/m,
      /have no\s+#\s+synchronization context/], '.editorconfig');
    for (const rule of ['interfaces_start_with_i', 'constants_are_pascal_case', 'private_static_fields_are_s_camel_case', 'private_fields_are_underscore_camel_case']) {
      assert.match(editorconfig, new RegExp(`^dotnet_naming_rule\\.${rule}\\.severity = warning$`, 'm'), `${rule} is not a warning`);
    }
    assert.doesNotMatch(editorconfig, /camelCase without a prefix/, 'the old field convention is left in a comment');
    const tests = editorconfig.slice(editorconfig.indexOf('[src/Test/**.cs]'));
    assert.match(tests, /^dotnet_diagnostic\.CA1031\.severity = none$/m, 'CA1031 is not off in the tests');
    assert.doesNotMatch(editorconfig.slice(0, editorconfig.indexOf('[src/Test/**.cs]')), /CA1031\.severity = none/, 'CA1031 is off outside the tests');
  });

  test('Directory.Build.props hands the build what IDE0005 and IDE0130 need, and normalizes a build agent\'s paths', () => {
    must(scaffoldTemplate('Directory.Build.props'), [/<GenerateDocumentationFile>true<\/GenerateDocumentationFile>/, /<NoWarn>\$\(NoWarn\);CS1591<\/NoWarn>/,
      /<CompilerVisibleProperty Include="RootNamespace" \/>/, /<CompilerVisibleProperty Include="ProjectDir" \/>/,
      /<PropertyGroup Condition="'\$\(CI\)' == 'true' or '\$\(TF_BUILD\)' == 'true'">\s*<ContinuousIntegrationBuild>true<\/ContinuousIntegrationBuild>/], 'Directory.Build.props');
  });

  // C-2 over every C# template of every pack, read as text: what IDE1006 reports in a scaffolded solution, without the SDK.
  test('C-2: every private field a C# template declares is _camelCase, s_camelCase when static, PascalCase when const', () => {
    const FIELD = /^\s*private\s+(?<mods>(?:(?:static|readonly|const|volatile)\s+)*)(?<type>[^=;()]+?)\s+(?<name>\w+)\s*(?:=(?!>)|;)/;
    const broken = [];
    let fields = 0;
    for (const pack of packs) {
      const root = join(KIT, 'packs', pack, 'templates');
      if (!existsSync(root)) continue;
      for (const rel of readdirSync(root, { recursive: true }).map(String).filter((name) => name.endsWith('.cs.txt'))) {
        readFileSync(join(root, rel), 'utf8').split(/\r?\n/).forEach((line, index) => {
          const match = FIELD.exec(line);
          if (!match) return;
          fields++;
          const { mods, name } = match.groups;
          const ok = /\bconst\b/.test(mods) ? /^[A-Z][A-Za-z0-9]*$/.test(name) : /\bstatic\b/.test(mods) ? /^s_[a-z][A-Za-z0-9]*$/.test(name) : /^_[a-z][A-Za-z0-9]*$/.test(name);
          if (!ok) broken.push(`${pack}/${rel.split('\\').join('/')}:${index + 1} ${name}`);
        });
      }
    }
    assert.ok(fields > 60, `the scan found ${fields} private fields`);
    assert.deepEqual(broken, []);
  });

  test('the dotnet-scaffold guideline refers to the coding guideline and keeps BR-20 and BR-21 for what its architecture adds, repeating no language rule', () => {
    const rule = scaffoldRule();
    must(rule, [/is the `dotnet-shared` pack's coding guideline, `\.claude\/rules\/coding-csharp\.md`[^\n]*C-1 to C-11/, /One type per file is C-1; BR-19 is its architecture test here/,
      /\*\*The code inside a file\*\*[^\n]*is the `dotnet-shared` pack's coding guideline/, /as the coding guideline's C-11 says/], 'the scaffold guideline');
    must(scaffoldBr(20), [/hold every setting of the coding guideline's § The build settings/, /`_camelCase` private fields, `s_camelCase` private static fields/, /\*\*Enforced by\*\*: the build/], 'BR-20');
    must(scaffoldBr(21), [/`Either<Error, T>`/, /Nothing under Application reads configuration \(BR-4\)/, /read-only data store, which does not track/, /\*\*Enforced by\*\*: /], 'BR-21');
    for (let n = 22; n <= 27; n++) assert.doesNotMatch(rule, new RegExp(`^#{2,3} BR-${n}: `, 'm'), `the scaffold guideline still has BR-${n}`);
    assert.doesNotMatch(rule, /No `catch \(Exception\)`|`\[LoggerMessage\]`|`ConfigureAwait\(false\)`|`\.GetAwaiter\(\)\.GetResult\(\)`|CA1848|FromSqlRaw/, 'the scaffold guideline repeats a language rule');
  });

  test('the anti-pattern rows of the language rules are the coding guideline\'s', () => {
    must(codingRule(), [/\| More than one top-level type in a file, or a file not named after its type[^\n]*\(C-1\) \|/, /\| A private field without its prefix[^\n]*\(C-2\) \|/,
      /\| `catch \(Exception\)` that logs and goes on[^\n]*\(C-5\) \|/, /\| `async void`[^\n]*\(C-6\) \|/, /\| A log message built by string interpolation[^\n]*\(C-7\) \|/,
      /\| A secret in `appsettings\.json`[^\n]*\(C-9\) \|/, /\| A query in a loop over rows[^\n]*\(C-10\) \|/, /\| A test with an `if` or a loop, or two acts[^\n]*\(C-11\) \|/], 'Anti-patterns');
    assert.doesNotMatch(scaffoldRule(), /\(BR-2[2-7]\)/, 'the scaffold guideline cites a rule it no longer has');
  });

  test('the testing guideline leaves a test\'s name and shape to the coding guideline\'s C-11', () => {
    assert.match(readFileSync(join(KIT, 'packs', 'dotnet-shared', 'rules', 'testing-for-agents.md'), 'utf8'), /a test's name and its arrange, act, assert shape are the coding guideline's C-11/);
  });

  test('spec-reviewer checks every guideline rule whose Enforced by names the reviewers, and reads the coding guideline', () => {
    const reviewer = readFileSync(join(KIT, '.claude', 'agents', 'spec-reviewer.md'), 'utf8');
    assert.match(reviewer, /A rule of any guideline whose \*\*Enforced by\*\* names the reviewers \(no tool checks it\) is read the same way, over the whole diff/);
    assert.match(reviewer, /Read the \*\*coding\*\* guideline, when the project has one, over the whole diff/);
  });
});
