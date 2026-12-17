# Spec: One type per file (the dotnet-scaffold pack)

## Status

- 2026-12-16: no branch of its own, by the owner's decision: the work is done on `dev` (from `origin/dev`, bac49df).
- 2026-12-16: investigation done. Spec not written.
- 2026-12-16: interview, decided by the owner: split the templates, not at write time (Q-0); split the two `blazor-wasm-azure` templates the scaffold writes too (Q-1); the rule covers every source file under `src/`, the test projects included (Q-2); types that differ only in their type parameters share a file (Q-3); the test finds top-level types by a scan of the lines at column 0, no new package (Q-4); the guideline's template tables get one row per destination folder (Q-5); two slices, the rule and its test in the second, after the sign-in is split, so that no solution scaffolded between the slices fails its own test (Q-7); existing solutions get the rule text and an upgrade note (Q-8). Taken as defaults, to be corrected at approval: the rule is a new BR-19 (Q-6); a minor version per slice, 3.32.0 and 3.33.0, as in earlier kit specs (Q-9).
- 2026-12-16: spec written. Not approved. Critic not run.
- 2026-12-16: spec approved by the user, with the defaults of Q-6 and Q-9; go for slice 1.
- 2026-12-16: slice 1 built (kit 3.32.0): full suite 1614 pass, 0 fail, 3 skipped (opt-in); real run (`SCAFFOLD_REAL_DOTNET=1`, .NET 10.0.405) 51 pass. Decisions: the cross-site session-token files and `ISessionTokenStore` are written only with the sign-in (without it they would be empty; edge case "templates of a part left out are not written"); the shared test helper that scans for top-level types lives in `tests/helpers.mjs`. Uncommitted; waiting for the user's check.
- 2026-12-16: by the owner's request through Central (the .NET rules follow-up, job 01M9ZYJC): the rule's text of BR-1 now stands, with its wording, as C-1 of the `dotnet-shared` pack's coding guideline (`packs/dotnet-shared/rules/coding-csharp.md`), so that every C# repository has it; the `dotnet-scaffold` guideline says "One type per file is C-1; BR-19 is its architecture test here". Not yet amended here: for slice 2, BR-19 in the guideline (BR-1, AC-6) becomes the architecture test of C-1, quoting C-1 rather than restating it. Waiting for the owner's approval of that amendment before slice 2.

## Goal

The architecture guideline of the `dotnet-scaffold` pack says nothing about how many types a source file holds, and the reference feature, the sign-in and the shared parts the scaffold writes group up to fifteen top-level types in one file. A project copies the reference feature, so it learns grouped files as its convention. Closing the gap: a rule that every source file of the solution holds one top-level type and is named after it, enforced by an architecture test, and a scaffold whose own output keeps that rule from its first build.

## Findings

- **Reference feature**: the pack's own reference feature, the module `Samples` (`packs/dotnet-scaffold/templates/dotnet-scaffold/sample/`), with the sign-in (`identity/`) as the second, larger example. The kit has no `CLAUDE.md`; the conventions of earlier kit specs apply (`_specs/PortLessons/spec.md`, `_specs/ScaffoldPack/spec.md`: a minor version per slice, tests under `tests/`, `node --test` as the gate).
- **The guideline** (`packs/dotnet-scaffold/rules/architecture-dotnet-solution.md`, read): rules BR-1 to BR-18, each with **Enforced by**. None states one type per file. BR-6 says "one use case, one folder, one interface, one class", about use cases, not files. The anti-pattern table already says Never to "an interface declared in another type's file", which the templates break (`sample/AddSampleHandler.cs.txt` declares `IAddSampleHandler` and `AddSampleHandler`). The two template tables in § The reference feature and § The sign-in's templates map each template to one destination file and say what it holds.
- **The templates** (counted with a scan of the lines that start a top-level declaration, column 0, in every `*.cs.txt`): 26 templates of `dotnet-scaffold` hold more than one top-level type, about 100 types in all:
  - root: `SharedDomain` (8: `IClock`, `ErrorKind`, `Error`, `ICurrentUser`, `IUnitOfWork`, `IReadOnlyDataStore`, `Mail`, `IMailSender`), `SharedInfrastructure` (`DataStore`, `SystemClock`), `ServiceResult` (`ServiceResult<T>`, the static `ServiceResult`, `ServiceCalls`), `ApiFixture` (`ApiFixture<TEntryPoint, TTestClass>`, `FakeClock`, `FakeMailSender`), `ClientRegistration` (`ApiJsonContext`, `ClientRegistration`), `ApiErrorMapping` (`ApiErrorMapping`, `UnexpectedExceptionHandler`);
  - `sample/`: `SampleContracts` (`AddSampleCommand`, `SampleDto`, `ISamplesApi`), `SampleDomain` (`Sample`, `ISampleRepository`), `SampleInfrastructure` (`SampleConfiguration`, `SampleRepository`), and an interface with its class in each of `AddSampleHandler`, `GetSamplesQuery`, `GetSampleByIdQuery`, `SamplesViewModel`, `SamplesServiceDelegate`;
  - `identity/`: `IdentityDomain` (15: `Emails`, `Tokens`, `User`, `SignInChallenge`, `Session`, `SignInRequestEntry`, `SignInMail`, `SignInLinkAddress`, `RequestSignInCodeOutcome`, `IServerKey`, `ICurrentSession`, `IUserRepository`, `ISignInChallengeRepository`, `ISessionRepository`, `ISignInRequestEntryRepository`), `ApiIdentitySetup` (10: `ApiIdentitySetup`, `ServerKey`, `SessionClaims`, `SessionTokenValidator`, `HttpCurrentUser`, `HttpCurrentSession`, `LogMailSender`, `IdentityAnswers`, `SignedInResult`, `SignedOutResult`), `IdentityContracts` (9: five commands, three DTOs, `IAuthApi`), `IdentityInfrastructure` (8: four configurations, four repositories), `ClientAuthentication` (5: `IClientSession`, `BrowserSession`, `IAuthServiceDelegate`, `AuthServiceDelegate`, `ApiAuthenticationStateProvider`), and an interface with its class in each of the five handlers, `GetCurrentUserQuery` and `SignInViewModel`.
  - The test templates (`*Tests.cs.txt`) each hold one top-level type; `ApiFixture` is the only test support file that groups.
- **The `blazor-wasm-azure` templates the scaffold also writes** into every solution (`scripts/scaffold.mjs` lines 296 and 304, and `WASM_FILES` at line 48, read): `ApiCrossSiteSetup.cs.txt` (`ApiCrossSiteSetup`, `SessionTokens`, `ISessionTokenValidator`, `SessionTokenAuthenticationHandler`) into each API and `CookieHandler.cs.txt` (`ISessionTokenStore`, `CookieHandler`) into each client. Their guideline (`packs/blazor-wasm-azure/rules/architecture-blazor-wasm-azure.md` lines 56, 161, 162) names them, and `tests/pack-sources.test.mjs` (AC-92 and later) and `tests/installer.test.mjs` (lines 330 to 376) read them by file name.
- **How a template reaches the solution** (`scripts/scaffold.mjs` `planFor`, lines 250 to 365, read): one `file(<destination>, <template>, <project>, options)` call per template, one destination file each; per-subsystem templates loop over the APIs and clients. `pack.json` lists every template (the installer copies exactly those, and on `update` removes an installed template the kit no longer ships when the project did not change it: `tools/install.mjs` lines 267 and 286). Each template's first comment line says `Goes to: <destination>`, which `templateBody` drops.
- **The architecture tests** (`templates/dotnet-scaffold/ArchitectureTests.cs.txt`, read): ArchUnitNET and reflection on the Application assembly, plus one test that reads the sources: BR-4's clock test enumerates `src/Application/**/*.cs` outside `obj` and skips the file `SharedInfrastructure.cs` by name, because the system clock lives there; after the split it lives in `SystemClock.cs`. `SolutionRoot()` finds the folder of the `.sln*` file. The editorconfig sets `csharp_style_namespace_declarations = file_scoped:warning` and the build treats warnings as errors, so in the scaffold's solution every top-level type starts at column 0 and every nested type is indented. Reflection cannot tell a type's file.
- **Files with no type or a partial type**: every `Program.cs` the scaffold writes declares a class `Program` (grep of the three templates). Razor code-behind files are named `<Component>.razor.cs` and declare `partial class <Component>`. Generated files live under `obj/`. The per-subsystem test classes are named `<SubSystem>SamplesApiTests` and so on, and their files the same once filled.
- **The kit's tests** (read): `tests/scaffold.test.mjs` runs the scaffold end to end with a fake `dotnet` and asserts written paths and contents; AC-20 there is the opt-in real run (`SCAFFOLD_REAL_DOTNET=1`, .NET 10 or later): scaffold with the sample and the sign-in, `dotnet build` without a warning, `dotnet test` on Unit and Architecture and on the page tests of Integration. `tests/pack-sources.test.mjs` reads each template by name and asserts its contents (lists at lines 499, 919 to 928; content tests from line 534 and 1025 on). `tests/mutation-check.test.mjs` line 446 reads `ApiFixture.cs.txt` for the lane, which stays in that file. `dotnet --version` answers 10.0.405 on this machine.
- **The kit's version** is carried by `.claude/rules/spec-driven.md` (first line), `.claude-plugin/plugin.json`, `CHANGELOG.md` and the constants of `tests/installer.test.mjs`, `tests/porting.test.mjs`, `tests/lean.test.mjs` and `tests/unattended.test.mjs` (grep of `3.31.0`).
- **Existing projects**: the scaffold runs once, in a project without a solution; `ArchitectureTests.cs` is then the project's own. A kit update brings the new rule text and the split templates into `.claude/`, not the test into `src/`. Deskizr was scaffolded with an earlier kit.
- **Risk areas touched**: the sign-in (guideline § Sign-in by e-mail and code ⚠️, BR-14 to BR-18) and the cross-site rules of `blazor-wasm-azure` (the CORS policy, the session cookie and token). The split changes no behavior, but those files move.
- **Options considered**: how the output gets to one type per file: split the templates (chosen), split at write time, or exempt the scaffold's files. How the test finds top-level types: a scan of the lines at column 0 (chosen: no new package, and the build already guarantees what it relies on) or Roslyn's syntax tree.

## Constraints

- ⚠️ The sign-in's behavior (BR-14 to BR-18) and the cross-site rules of `blazor-wasm-azure` do not change: only where their types live. Every content assertion the kit's tests make about those templates still holds, read over the split files.
- No template changes its code beyond the split: each new file gets the usings it needs, the namespace of the file it came from and its own header comment. No type is renamed, and no type changes namespace, so nothing that uses them changes.
- The test templates that already hold one type are not touched, except where the rule's test needs it.

## Behavior

### Rules

The rule the guideline gains, and what its test reports.

| # | Rule | Error message |
|---|------|---------------|
| BR-1 | The guideline gains **BR-19: One type per file**: every `*.cs` file under `src/`, outside `obj` and `bin`, declares at most one top-level type (class, interface, record, struct, enum or delegate), and the file is named after it: `<Type>.cs`, the name without its type parameters. Types that differ only in their type parameters (`ServiceResult<T>` and `ServiceResult`) share that file. A Razor component's code-behind `<Component>.razor.cs` counts as named after `<Component>`. Nested types stay inside their type. A file with no type (global usings) passes. **Enforced by**: the architecture tests. | |
| BR-2 | The architecture test of BR-19 reads every such file, takes as top-level declarations the lines at column 0 that declare a type, and fails listing every file that breaks the rule, each with the types it found, relative to the solution root. | "BR-19: one top-level type per file, named after it: `<path>` declares `<Type>`, `<Type>`" / "BR-19: `<path>` declares `<Type>`; name the file `<Type>.cs`" |
| BR-3 | The anti-pattern table says Never to "more than one top-level type in a file, or a file not named after its type", with BR-19, in place of the narrower "an interface declared in another type's file". | |
| BR-4 | Every template of `dotnet-scaffold`, and the two `blazor-wasm-azure` templates the scaffold writes, declares one top-level type (or types that differ only in their type parameters) and is named `<Type>.cs.txt`; its header's `Goes to:` names `<Type>.cs` in the folder its grouped template went to. The templates of the module's shared Domain and Infrastructure go in a folder `shared/`. | |
| BR-5 | The scaffold writes one file per such template, at the path the header names, so a scaffolded solution holds one top-level type per source file, with or without the sample and the sign-in. | |
| BR-6 | BR-4's clock test exempts the file of the system clock's implementation, `SystemClock.cs`, in place of `SharedInfrastructure.cs`. | |
| BR-7 | The guideline's two template tables, and the `blazor-wasm-azure` guideline's table, have one row per destination folder: the folder, the templates written there, and what they hold with the rule numbers, as today. | |
| BR-8 | The CHANGELOG's upgrade note says that an existing solution gets the rule as text only, how to copy the BR-19 test from the installed `ArchitectureTests.cs.txt` into its own `ArchitectureTests.cs`, and that its grouped files then need a split before that test passes. | |

### Edge cases

| Case | Expected behavior |
|------|-------------------|
| A file declares a class and a nested enum inside it | Passes: the nested type is indented |
| A file declares `ServiceResult<T>` and `static class ServiceResult` | Passes, when the file is `ServiceResult.cs` |
| A file named `Foo.cs` declares `Bar` | Fails, naming the file and `Bar` |
| `SamplesPage.razor.cs` declares `partial class SamplesPage` | Passes |
| A file under `obj/` or `bin/` (generated) | Not read |
| A file with only `global using` lines | Passes |
| `--no-sample`, `--no-auth`, two subsystems, one API-only | Every written `.cs` holds one top-level type named after it; templates of a part left out are not written |

## Diagrams

### What happens

```mermaid
sequenceDiagram
    actor Owner
    participant Skill as scaffold-solution
    participant Script as scaffold script
    participant Templates as pack templates
    participant Solution as new solution
    participant Tests as architecture tests
    Owner->>Skill: scaffold a solution
    Skill->>Script: apply
    Script->>Templates: read one template per type
    Script->>Solution: write one file per type, named after it
    Skill->>Tests: dotnet test
    Tests->>Solution: read every source file under src
    alt every file holds one top-level type named after it
        Tests-->>Owner: green
    else a file breaks BR-19
        Tests-->>Owner: red, naming each file and its types
    end
```

## Acceptance criteria

| # | Criterion | Check |
|---|-----------|-------|
| AC-1 | Given the scaffold with `--no-auth`, with and without `--no-sample`, when it applies, then every `.cs` file it writes under `src/` declares one top-level type (or types differing only in type parameters) and is named after it, the shared Domain and Infrastructure types included, and the API's and client's `blazor-wasm-azure` files too | Integration: the installed scaffold with the fake dotnet; every written `.cs` scanned by the rule of BR-1 |
| AC-2 | Every template of `dotnet-scaffold` and the two `blazor-wasm-azure` templates hold one top-level type (BR-4), are named after it, are listed in their `pack.json`, and every content assertion the kit made of the grouped templates (the CORS policy, the session cookie, the cookie handler, the sample's contracts, the service calls, the fixture's fakes) holds over the split files | Unit: the pack's template files read and scanned; the existing content tests read the split files |
| AC-3 | Given a kit update of a project that installed the grouped templates unchanged, when the installer updates it, then the grouped templates are removed and the split ones installed | Integration: the installer's `update` from a project with the 3.31.0 templates |
| AC-4 | Given the real SDK, when the scaffold applies with the sample (with and without the sign-in, slice 1 without it), then `dotnet build` passes without a warning and the Unit, Architecture and page tests are green | Integration (opt-in, AC-20's run): the real dotnet |
| AC-5 | Given the scaffold with the sign-in (the default), when it applies, then every `.cs` file it writes, the sign-in's included, holds one top-level type named after it | Integration: the installed scaffold with the fake dotnet, as AC-1 |
| AC-6 | The guideline holds BR-19 as BR-1 states it, with its **Enforced by**, the anti-pattern row of BR-3, the folder tables of BR-7, and BR-4's clock test exempts `SystemClock.cs` | Unit: the guideline's and the test template's text |
| AC-7 | Given a scaffolded solution with the sign-in and the sample, when its architecture tests run, then the BR-19 test passes; given one more file there that declares two top-level types, or one type in a file of another name, then the BR-19 test fails naming that file and its types, and a nested type, a generic pair and a `.razor.cs` code-behind do not fail it | Integration (opt-in, real dotnet): the scaffolded solution, its Architecture tests run clean, then with planted files |
| AC-8 | The CHANGELOG entry of 3.33.0 carries the upgrade note of BR-8 | Unit: the changelog's text |

## Slices

| # | Slice | Criteria | Outer test | Human check | State |
|---|-------|----------|------------|-------------|-------|
| 1 | ⚠️ A solution scaffolded without the sign-in holds one type per file (the shared parts, the sample, the cross-site files) | AC-1, AC-2, AC-3, AC-4 (without the sign-in) | Integration: the installed scaffold with the fake dotnet, `apply --no-auth` with and without `--no-sample` and with two subsystems: every written `.cs` holds one top-level type named after it. Opt-in: the real run without the sign-in builds without a warning and its tests are green | Run `SCAFFOLD_REAL_DOTNET=1 node --test tests/scaffold.test.mjs`; open a scaffolded `src/Application/Samples/` and `src/Application/Shared/` and see one type per file | built |
| 2 | ⚠️ Every scaffolded solution holds one type per file, and its architecture tests enforce it | AC-4 (with the sign-in), AC-5, AC-6, AC-7, AC-8 | Integration: the installed scaffold with the fake dotnet, default `apply`: every written `.cs`, the sign-in's included, holds one top-level type named after it. Opt-in real run: build without a warning, Unit, Architecture and page tests green; then with a planted two-type file and a misnamed file the Architecture tests fail naming them, and with a nested type, a generic pair and a code-behind they pass | Run `SCAFFOLD_REAL_DOTNET=1 node --test tests/scaffold.test.mjs`; read BR-19 in the guideline; in a scaffolded solution add a second class to a file and run `dotnet test src/Test/Architecture`: see the file named | todo |

## Scaffold

Per slice: the files to create, modify or delete, and the wiring. `T` stands for `packs/dotnet-scaffold/templates/dotnet-scaffold`, `W` for `packs/blazor-wasm-azure/templates/blazor-wasm-azure`. A template that keeps its name and loses types is "modify"; every type it loses gets a new template named after the type, in the same folder unless the row says otherwise.

### Slice 1: a solution scaffolded without the sign-in holds one type per file

| File | Change | What changes and why |
|------|--------|----------------------|
| `T/SharedDomain.cs.txt` | delete | split into `T/shared/IClock.cs.txt`, `ErrorKind`, `Error`, `ICurrentUser`, `IUnitOfWork`, `IReadOnlyDataStore`, `Mail`, `IMailSender` (each `.cs.txt`, create), going to `src/Application/Shared/Domain/<Type>.cs` (BR-4) |
| `T/SharedInfrastructure.cs.txt` | delete | split into `T/shared/DataStore.cs.txt` and `T/shared/SystemClock.cs.txt` (create), going to `src/Application/Shared/Infrastructure/<Type>.cs` |
| `T/ServiceResult.cs.txt` | modify | keeps `ServiceResult<T>` and the static `ServiceResult` (one name, BR-1); `ServiceCalls` moves to `T/ServiceCalls.cs.txt` (create), going to `<client>/Shared/Services/ServiceCalls.cs` |
| `T/ApiFixture.cs.txt` | modify | keeps `ApiFixture`; `FakeClock` and `FakeMailSender` move to `T/FakeClock.cs.txt` and `T/FakeMailSender.cs.txt` (create), going to `src/Test/Integration/<Type>.cs` |
| `T/ClientRegistration.cs.txt` | modify | keeps `ClientRegistration`; `ApiJsonContext` moves to `T/ApiJsonContext.cs.txt` (create), beside it in the client, with its markers for the sign-in's types kept |
| `T/ApiErrorMapping.cs.txt` | modify | keeps `ApiErrorMapping`; `UnexpectedExceptionHandler` moves to `T/UnexpectedExceptionHandler.cs.txt` (create), beside it in each API |
| `T/sample/SampleContracts.cs.txt` | delete | split into `AddSampleCommand`, `SampleDto`, `ISamplesApi` (create), going to `src/Contracts/Samples/<Type>.cs` |
| `T/sample/SampleDomain.cs.txt` | delete | split into `Sample` and `ISampleRepository` (create), going to `src/Application/Samples/Domain/` |
| `T/sample/SampleInfrastructure.cs.txt` | delete | split into `SampleConfiguration` and `SampleRepository` (create), going to `src/Application/Samples/Infrastructure/` |
| `T/sample/AddSampleHandler.cs.txt`, `GetSamplesQuery.cs.txt`, `GetSampleByIdQuery.cs.txt`, `SamplesViewModel.cs.txt`, `SamplesServiceDelegate.cs.txt` | modify | each keeps its class; its interface moves to `I<Name>.cs.txt` (create) in the same destination folder |
| `W/ApiCrossSiteSetup.cs.txt` | modify | keeps `ApiCrossSiteSetup`; `SessionTokens`, `ISessionTokenValidator`, `SessionTokenAuthenticationHandler` move to their own templates (create), going to `<api>/CrossSite/<Type>.cs`, sign-in markers kept |
| `W/CookieHandler.cs.txt` | modify | keeps `CookieHandler`; `ISessionTokenStore` moves to `W/ISessionTokenStore.cs.txt` (create), going to `<client>/Shared/Services/` |
| `packs/dotnet-scaffold/pack.json`, `packs/blazor-wasm-azure/pack.json` | modify | the templates list: the deleted out, the created in |
| `packs/dotnet-scaffold/scripts/scaffold.mjs` | modify | one `file(...)` call per new template in `planFor`, at the paths above; `WASM_FILES` names the new `blazor-wasm-azure` templates |
| `T/ArchitectureTests.cs.txt` | modify | BR-4's clock test exempts `SystemClock.cs` (BR-6) |
| `packs/dotnet-scaffold/rules/architecture-dotnet-solution.md` | modify | § The reference feature's table by destination folder (BR-7), the shared and client rows included |
| `packs/blazor-wasm-azure/rules/architecture-blazor-wasm-azure.md` | modify | its template table by destination folder; line 56's file name |
| `tests/scaffold.test.mjs` | modify | the outer test of AC-1 (a helper that scans written `.cs` files by BR-1's rule); the paths the existing tests assert; AC-20's real run also without the sign-in |
| `tests/pack-sources.test.mjs` | modify | the template lists; AC-2's scan of every template; the content tests read the split files (a helper that joins a group) |
| `tests/installer.test.mjs` | modify | the `blazor-wasm-azure` template list; AC-3's update from the grouped templates |
| `.claude/rules/spec-driven.md`, `.claude-plugin/plugin.json`, `tests/installer.test.mjs`, `tests/porting.test.mjs`, `tests/lean.test.mjs`, `tests/unattended.test.mjs` | modify | version 3.32.0 |
| `CHANGELOG.md` | modify | 3.32.0: the split, and that `update` replaces the grouped templates |

- **DI registrations and wiring**: none. No type is renamed or moved to another namespace, so the registrations by convention (BR-7), `ClientRegistration` and each `Program.cs` are unchanged.

### Slice 2: every scaffolded solution holds one type per file, and its architecture tests enforce it

| File | Change | What changes and why |
|------|--------|----------------------|
| `T/identity/IdentityContracts.cs.txt` | delete | split into its nine types (create), going to `src/Contracts/Identity/<Type>.cs` |
| `T/identity/IdentityDomain.cs.txt` | delete | split into its fifteen types (create), going to `src/Application/Identity/Domain/<Type>.cs` |
| `T/identity/IdentityInfrastructure.cs.txt` | delete | split into its four configurations and four repositories (create), going to `src/Application/Identity/Infrastructure/<Type>.cs` |
| `T/identity/ApiIdentitySetup.cs.txt` | modify | keeps `ApiIdentitySetup`; its nine other types move to their own templates (create), going to `<api>/Identity/<Type>.cs` |
| `T/identity/ClientAuthentication.cs.txt` | delete | split into its five types (create), going to `<client>/Identity/<Type>.cs` |
| `T/identity/RequestSignInCodeHandler.cs.txt`, `VerifySignInCodeHandler.cs.txt`, `VerifySignInLinkHandler.cs.txt`, `SignOutHandler.cs.txt`, `SignOutEverywhereHandler.cs.txt`, `GetCurrentUserQuery.cs.txt`, `SignInViewModel.cs.txt` | modify | each keeps its class; its interface moves to `I<Name>.cs.txt` (create) in the same destination folder |
| `T/ArchitectureTests.cs.txt` | modify | the BR-19 test of BR-2, with the rule's trait; the header names BR-19 |
| `packs/dotnet-scaffold/rules/architecture-dotnet-solution.md` | modify | BR-19 (BR-1), the anti-pattern row (BR-3), § The sign-in's templates by destination folder (BR-7) |
| `packs/dotnet-scaffold/pack.json` | modify | the templates list |
| `packs/dotnet-scaffold/scripts/scaffold.mjs` | modify | one `file(...)` call per new sign-in template |
| `tests/scaffold.test.mjs` | modify | AC-5 (the scan with the sign-in); AC-7 in the real run (clean, then planted files); the paths the existing tests assert |
| `tests/pack-sources.test.mjs` | modify | the identity template list; the content tests of the sign-in read the split files; AC-6 (the guideline's and the test template's text) |
| `.claude/rules/spec-driven.md`, `.claude-plugin/plugin.json`, `tests/installer.test.mjs`, `tests/porting.test.mjs`, `tests/lean.test.mjs`, `tests/unattended.test.mjs` | modify | version 3.33.0 |
| `CHANGELOG.md` | modify | 3.33.0, with the upgrade note of BR-8 (AC-8) |

- **DI registrations and wiring**: none, as in slice 1; `ApiIdentitySetup` keeps registering the same types.

## Out of scope

- Changing any existing project's `src/` (Deskizr): the upgrade note only.
- An analyzer (StyleCop SA1402, SA1649) in place of the test.
- Renaming a type, changing a namespace, or any change of behavior in the templates.
- The `porting-dotnet` harness templates, which go to a port's test project; they hold one type each today, and a port's own architecture test, when it adds BR-19, covers them.

## Open questions

None that changes behavior. Q-6 (BR-19 as a new rule) and Q-9 (3.32.0 and 3.33.0) were taken as defaults; correct them at approval if needed.
