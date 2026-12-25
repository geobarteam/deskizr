---
paths:
  - "src/**"
  - "Directory.Build.props"
  - "Directory.Packages.props"
  - "global.json"
  - ".editorconfig"
---
<!-- guideline: architecture -->
# A .NET solution: its folders and projects, the onion inside Application, sign-in by e-mail and code

The architecture of this project's solution: for a port the architecture of the target, for any other project its own. The skills and agents find it by its first line, `<!-- guideline: architecture -->`, not by its name. It loads for the files under `src/` and for the root build files. A project may hold more than one architecture guideline, and all of them apply: this one says how the solution is built inside; `architecture-blazor-wasm-azure`, of the `blazor-wasm-azure` pack, says what runs where and how the client and the API talk. The names of the solution, its subsystems and its modules are the project's own; this guideline writes them as placeholders in angle brackets.

## How to use it

- **Before writing code**: name the project, the module and the folder each new piece belongs to (`Domain`, `Handlers/<UseCase>`, `Queries/<UseCase>`, `Infrastructure`, Contracts, or a host), and stop when a piece fits none of them: that is a question for the owner, not a new folder.
- **When judging a diff**: report what breaks a statement below, with the statement and its rule's number.
- **When there is no solution yet**: the skill `scaffold-solution` writes the solution this guideline describes, through `scripts/scaffold.mjs`, proves it with the build and the tests, and writes the Project settings; in a port it does so inside the first roadmap item. A solution that exists follows this guideline by hand.

Each statement below is one a finding can quote. Each rule ends with **Enforced by**: what fails when the rule is broken. A rule without an enforcing test is a statement a reviewer quotes. A rule marked ⚠️ is a security rule: it is applied in full, and never weakened for convenience.

## The layout

```
<Solution>.sln or .slnx          Directory.Build.props   Directory.Packages.props
global.json   .editorconfig   .gitignore   README.md   CLAUDE.md
.mcp.json                                       the project's MCP server configuration (Claude Code reads it only at the root)
_specs/   _docs/   _tools/                     not shipped: for the people and agents who work here
infrastructure/                                 shipped: the azure-deploy pack's
src/
  Contracts/        <Solution>.Contracts
  Application/      <Solution>.Application
  Migrations/       <Solution>.Migrations
  Host/<SubSystem>/Api/      <Solution>.Host.<SubSystem>.Api
  Host/<SubSystem>/Client/   <Solution>.Host.<SubSystem>.Client   (left out for a subsystem without a browser client)
  Test/Unit/  Test/Integration/  Test/Architecture/
```

Inside Application:

```
<Module>/Domain/                 entities, value objects, rules, the interfaces of what the module needs from outside
<Module>/Handlers/<UseCase>/     I<UseCase>Handler and <UseCase>Handler: one use case that changes state
<Module>/Queries/<UseCase>/      I<UseCase>Query and <UseCase>Query: one use case that reads
<Module>/Infrastructure/         the EF mapping, the repositories, the gateways to mail, storage and other systems
Shared/Domain/   Shared/Infrastructure/     what modules share: the clock, the errors, the current user, the data store
```

The references between the projects, and no other:

- A client references Contracts only.
- An API references Application and Contracts.
- Application references Contracts.
- Contracts and Migrations reference no project of the solution.
- A test project references what it tests; the Unit project references no API.

## BR-1: Folders

- A root folder whose name starts with `_` is not shipped and exists for the people and agents who work on the repository.
- `_specs/` holds the specs.
- `_docs/` holds what is true of the system and worth keeping: decisions and how-tos, never a log of a finished change.
- `_tools/` holds scripts and small tools used while working.
- `_port/` exists in a port only.
- Everything that is built or deployed has no underscore: `src/`, `infrastructure/`.
- No `_plans`, `_qa` or `_reviews` folder: a plan is a spec, a check is a test.

**Enforced by**: the architecture test over the tracked root entries.

## BR-2: One build setting for all

- `Directory.Build.props` turns on nullable reference types, implicit usings, the analyzers at their recommended level, code style in the build, and warnings as errors.
- `Directory.Packages.props` holds every package version; no project file holds one.
- `global.json` pins the SDK.
- `.editorconfig` holds the style the format check reads.
- No project file turns one of these off for itself.

**Enforced by**: the build.

## BR-3: A clean root

- The root holds the solution file, the build files, `README.md`, `CLAUDE.md`, the agent and editor configuration (`.mcp.json`, the project's MCP server configuration, among it), and the folders of BR-1 and of the layout.
- `.gitignore` covers build output, logs, test results, user files, local emulator data and local settings files.
- No image, log, database file, key or credential file is tracked at the root.

**Enforced by**: the architecture test over the tracked root entries.

## BR-4: The onion, inside one project

- `Domain` depends on nothing of the solution and on no framework but the base library and LanguageExt.
- `Handlers` depend on `Domain`, on Contracts and on interfaces; never on `Infrastructure`, on EF Core, on configuration or on an HTTP client.
- `Queries` depend on Contracts and on the read-only view of the data store; never on a repository, and they never save.
- `Infrastructure` implements the interfaces `Domain` and `Shared/Domain` declare.
- Application references Contracts and no host, and no web framework.
- The time comes from the clock interface, never from the system clock directly.

**Enforced by**: the architecture tests.

## BR-5: A module is a vertical slice

- One folder per business capability, with the four folders of the layout and no other layout.
- A module reaches another module only through that module's query interfaces or through Contracts, never through its `Handlers`, `Domain` or `Infrastructure`.
- `Shared` holds only what two modules use.

**Enforced by**: the architecture tests.

## BR-6: Handlers and queries

- One use case, one folder, one interface, one class.
- A handler has one method, `Handle`, taking the command and a cancellation token; a query has one method, `Execute`.
- Both return `Either<Error, T>`.
- A command, and every DTO that crosses the API, is a record in Contracts and nowhere else.
- A handler loads what it changes through a repository and saves once, through the unit of work.
- A handler never calls another handler; what two handlers share is a domain rule or a service.
- No mediator and no dispatcher: the controller takes the interface.

**Enforced by**: the architecture tests (the names, the folders, one interface, the method).

## BR-7: Registration

- One extension method of Application registers every handler, query, repository and gateway by convention from its own assembly, on the built-in container.
- Each API calls it and registers only what is the host's: the current user, the session, the mail sender.
- Nothing of Application is registered by hand in a host.

**Enforced by**: an integration test that resolves every handler and query interface from the API's real container.

## BR-8: A service is a helper without a use case of its own

- A service is a domain service in `Domain/` (logic over several entities, no outside dependency) or a gateway in `Infrastructure/` behind an interface (mail, storage, another system).
- A service is never called from a controller and never saves to the database on its own.
- The suffixes in use are `Handler`, `Query`, `Repository`, `Gateway`, `Service`; no `Dao`, `Manager`, `Provider`, `Helper`.

**Enforced by**: the architecture tests on the suffixes and on the controllers' dependencies.

## BR-9: Errors

- An expected failure is one of four kinds: not found, invalid, conflict, forbidden.
- The API maps them in one place to problem details with 404, 400, 409 and 403.
- The API never answers 200 for a failure and never puts exception text in an answer.
- A handler does not catch an exception to turn it into an error: an unexpected exception reaches the API's exception handler, which answers 500 as problem details without detail and logs it.
- The shape of a command is validated at the API boundary; a business rule is checked in `Domain` and comes back as invalid or conflict.

**Enforced by**: the integration tests of the reference feature.

## BR-10: Not in the solution from the start, and how to add it

- Tenants: when a project adds them, a query filter fails closed (no tenant, no rows), and a handler takes the tenant from the current user, never from the caller.
- Roles and policies: the API's fallback policy already refuses an anonymous call (BR-18); a project adds its policies on top of it, never in place of it.

**Enforced by**: no test; a statement a reviewer quotes.

## BR-11: Names

- The solution name is one or more segments joined by dots; a subsystem name is one segment.
- A segment is a letter followed by letters and digits.
- A project is named `<Solution>.<Folder path with dots>`, as the layout shows, and its root namespace is its name.

**Enforced by**: no test of the solution; a statement a reviewer quotes.

## BR-12: Migrations

- One project, a console application on DbUp that is also a library: the runner is a method the integration tests call.
- The scripts are embedded, named `yyyyMMddNN_Description.sql`, each prefix used once, run in name order, one transaction per script, journaled.
- The connection string comes from the first argument or from an environment variable, never from a default in the code; without one the program stops with exit code 2 and says what is missing.
- A failure ends with a code other than 0. The program never waits for a key.
- A script that has been merged is not edited: a correction is a new script.
- The schema is the scripts': EF Core creates and migrates nothing.

**Enforced by**: the unit tests on the script names, and the integration fixture, which runs every script.

## BR-13: Tests

- Three projects on xUnit with Shouldly and NSubstitute: `Unit`, `Integration`, `Architecture`.
- `Unit`: domain rules and handlers with fakes at their interfaces, and the client's view models.
- `Integration`: the API through its real entry point and real container on a real SQL Server that the migration runner brought to the current schema, and the client's pages rendered with bUnit on the client's real registrations with only the API clients, the clock and the browser faked.
- `Architecture`: the rules of this guideline that name the architecture tests.
- The kind of a test is the project it is in, never a name filter.
- Every integration test class uses a database of its own name, created by the runner, and no test depends on another's rows.
- The SQL Server is the one an environment variable names (a build agent sets it), and otherwise the developer's local instance, `.`, with Windows sign-in; the fixture starts no container.
- A database a test class created is dropped when the class ends, and its name starts with the solution's name and `_Test_`, so nothing else on the instance is ever touched.
- Faked in integration tests: the mail sender (it keeps what was sent), the clock, and nothing else of Application.
- Every test that proves an acceptance criterion carries the criterion's id as a trait.
- A test is named and shaped as the coding guideline's C-11 says: for the behavior and the outcome it proves, in three parts, arrange, act, assert, with no logic.
- A test waits for the condition it needs, with a time limit, never for a fixed time: no `Thread.Sleep`, no `Task.Delay` with a constant, no browser `WaitForTimeoutAsync` (the testing guideline's T-15).

**Enforced by**: the project layout; a fixed wait by the architecture test over the test sources under `src/Test/`, which names the file and the line; a test's name and shape by the reviewers.

## Sign-in by e-mail and code ⚠️

For a solution with sign-in. One module of Application, `Identity`, and one controller per API. No password, no JWT, no outside identity provider. Every rule of BR-14 to BR-18 is applied in full. A solution without sign-in has no `Identity` module, and BR-14 to BR-18 do not apply to it, as the `blazor-wasm-azure` guideline says of its session rules for an application without sign-in.

An address without an account is not given one: how users come to exist is the project's.

### BR-14: One implementation ⚠️

- The flow lives in the `Identity` module's handlers; a controller holds none of it.
- A second subsystem's API calls the same handlers.

**Enforced by**: the architecture tests on the controllers' dependencies (BR-8).

### BR-15: The challenge ⚠️

- `POST /api/auth/request-code` with an e-mail address always answers 202 with the same body, whether or not the address has an account, and sends mail only to an address that has one.
- A request creates a challenge: a six-digit code drawn uniformly from the cryptographic generator, and a link token of 32 bytes from it.
- Neither is stored: the code is stored as an HMAC-SHA-256 under a server key over the challenge's id and the code, the token as its SHA-256 hash.
- The server key comes from configuration; outside the Development environment the API does not start without it.
- A challenge expires after 10 minutes, is used once, and allows 5 wrong codes, after which it is dead.
- A new request for an address ends every earlier challenge of that address.
- `POST /api/auth/verify-code` (address and code) and `POST /api/auth/verify-link` (token) take their values in the JSON body, never in a path or a query.
- The link in the mail carries the token in the fragment of a client URL, so no server logs it.
- Every failure of either has one answer, 400 "The code is not valid or has expired", whatever the cause: unknown address, no challenge, wrong code, expired, used, dead.
- Hashes are compared in constant time.

**Enforced by**: the sign-in integration tests, one per case.

### BR-16: Limits ⚠️

- At most 5 requests per e-mail address per 15 minutes, counted in the database over every request, known address or not, so the limit holds across instances and reveals nothing.
- At most 20 calls of the three anonymous endpoints together per client address per hour, by the framework's rate limiter.
- Over a limit: 429.

**Enforced by**: the sign-in integration tests.

### BR-17: The session ⚠️

- A successful verification creates a session row: its id, the user, the SHA-256 hash of a token of 32 random bytes, created, last used, expires, revoked.
- It signs the caller in as the `blazor-wasm-azure` guideline says: the cookie, and the token returned once in the answer.
- The cookie carries the session's id, and the cookie and the token are both checked against the session row on a request, so a revoked or expired session is refused on either path.
- A session ends after 30 days without use and at the latest 90 days after it was created.
- `POST /api/auth/sign-out` revokes the session.
- `POST /api/auth/sign-out-everywhere` revokes every session of the user.
- `GET /api/auth/me` answers the user's id, name and e-mail address, or 401.

**Enforced by**: the sign-in integration tests.

### BR-18: Around it ⚠️

- The API's fallback policy requires a signed-in user: an endpoint is public only when it says so.
- No e-mail address, code or token is written to a log; a log line names a user by id.
- In the Development environment the mail sender writes the mail to the log so a developer can sign in; outside it the API does not start while that sender is the registered one.
- There is no code that always works and no switch that skips the check, in any environment.

**Enforced by**: the sign-in integration tests (an endpoint without an attribute answers 401 to an anonymous call) and the API's start-up check.

The lifetimes and limits of BR-15 to BR-17 are settings with these values as their defaults. A project that changes one writes the new value and its reason in its own rules.

## The code inside a file

How the C# in every project of the solution is written is the `dotnet-shared` pack's coding guideline, `.claude/rules/coding-csharp.md` (first line `<!-- guideline: coding -->`), rules C-1 to C-11: one type per file, names, the style the build checks, null, exceptions, async, logging, types, configuration and secrets, data access, and a test's name and its arrange, act, assert. This guideline does not repeat them; it says only what this solution adds. One type per file is C-1; BR-19 is its architecture test here.

### BR-20: The build checks the coding guideline

- The solution's `.editorconfig` and `Directory.Build.props`, written by the scaffold, hold every setting of the coding guideline's § The build settings, the naming rules among them (C-2: `_camelCase` private fields, `s_camelCase` private static fields), and no project file turns one off (BR-2).
- They add what the names of this architecture need: CA1716 off (the folder `Shared` and the type `Error`) and `Delegate` allowed as a suffix (CA1711, the client's service delegates).

**Enforced by**: the build, and the format check in the final review.

### BR-21: The coding rules in this architecture

- An expected failure is an `Error` of `Either<Error, T>`, never an exception, and an unexpected one reaches the API's exception handler (BR-9): these are the result type and the host's exception handler of C-5.
- Nothing under Application reads configuration (BR-4); a host reads a setting in its registration code or binds it there to an options class (C-9); the server key is a required secret that stops the API at start outside Development (BR-15).
- A query reads through the read-only data store, which does not track, and projects to the DTO it returns with `Select` (C-10); it never takes a repository and never saves (BR-4).
- A command, a DTO and a value object are `sealed record`s (C-8), and a command and a DTO live in Contracts only (BR-6).

**Enforced by**: the architecture tests (BR-4), the integration tests of the reference feature (BR-9), the architecture test over the root (BR-3) for credential-named files; the rest by the reviewers.

## The reference feature

The module `Samples` is the reference feature until the first real one exists: one vertical slice from the page to the database, written by `scripts/scaffold.mjs` from the templates under `.claude/templates/dotnet-scaffold/sample/` (left out with `--no-sample`). A later feature follows it: the same four folders, the same names, a test at each level. When the first real feature exists, the project names that one as its reference feature in `CLAUDE.md` § Project settings and may delete the sample (its module, its contract, its controller, its page, its tests, and a migration script that drops its table: the one that created it is not edited, BR-12).

| Destination folder | Templates | What they hold |
|---|---|---|
| `src/Contracts/Samples/` | `sample/AddSampleCommand.cs.txt`, `sample/SampleDto.cs.txt`, `sample/ISamplesApi.cs.txt` | the command, the DTO and the Refit interface, one file each (BR-6) |
| `src/Application/Samples/Domain/` | `sample/Sample.cs.txt`, `sample/ISampleRepository.cs.txt` | the entity with its one rule, and the repository interface (BR-4) |
| `src/Application/Samples/Handlers/AddSample/` | `sample/IAddSampleHandler.cs.txt`, `sample/AddSampleHandler.cs.txt` | the use case that adds, interface and class (BR-6) |
| `src/Application/Samples/Queries/GetSamples/` | `sample/IGetSamplesQuery.cs.txt`, `sample/GetSamplesQuery.cs.txt` | the use case that lists (BR-6) |
| `src/Application/Samples/Queries/GetSampleById/` | `sample/IGetSampleByIdQuery.cs.txt`, `sample/GetSampleByIdQuery.cs.txt` | the use case behind a created sample's location, not found for an unknown id (BR-9) |
| `src/Application/Samples/Infrastructure/` | `sample/SampleConfiguration.cs.txt`, `sample/SampleRepository.cs.txt` | the EF mapping and the repository (BR-8) |
| `src/Application/Shared/Domain/` | `shared/IClock.cs.txt`, `shared/ErrorKind.cs.txt`, `shared/Error.cs.txt`, `shared/ICurrentUser.cs.txt`, `shared/IUnitOfWork.cs.txt`, `shared/IReadOnlyDataStore.cs.txt`, `shared/Mail.cs.txt`, `shared/IMailSender.cs.txt` | what every module shares and Domain may depend on, one type per file, always (BR-4, BR-9, BR-10) |
| `src/Application/Shared/Infrastructure/` | `shared/DataStore.cs.txt`, `shared/SystemClock.cs.txt` | the data store and the one place that reads the system clock, always (BR-4, BR-6, BR-12) |
| `src/Host/<SubSystem>/Api/` | `UnexpectedExceptionHandler.cs.txt` (beside `ApiErrorMapping.cs.txt`) | the exception handler that answers 500 as problem details, once per API, always (BR-9) |
| `src/Host/<SubSystem>/Api/Controllers/` | `sample/SamplesController.cs.txt` | once per API: the controller on the three interfaces and the one error mapping (BR-9) |
| `src/Migrations/Scripts/` | `sample/SampleScript.sql` | `2026120702_Samples.sql`: the table (BR-12) |
| `src/Host/<SubSystem>/Client/` | `ApiJsonContext.cs.txt` (beside `ClientRegistration.cs.txt`) | the source-generated JSON of every type that crosses the API, once per client, always |
| `src/Host/<SubSystem>/Client/Samples/Pages/` | `sample/SamplesPage.razor.txt`, `sample/SamplesPage.razor.cs.txt` | the page, routed at `/samples` and linked from the layout's navigation, and the code-behind that injects the view model |
| `src/Host/<SubSystem>/Client/Samples/` | `sample/ISamplesViewModel.cs.txt`, `sample/SamplesViewModel.cs.txt`, `sample/ISamplesServiceDelegate.cs.txt`, `sample/SamplesServiceDelegate.cs.txt` | the view model and the service delegate over the Refit client, interface and class each |
| `src/Host/<SubSystem>/Client/Shared/Services/` | `ServiceResult.cs.txt`, `ServiceCalls.cs.txt` | always: what every service delegate answers, and the one failure handling they call |
| `src/Test/Unit/Samples/` | `sample/SampleDomainTests.cs.txt`, `sample/AddSampleHandlerTests.cs.txt` | the rule, data-driven, and the handler on fakes at its interfaces (BR-13) |
| `src/Test/Integration/` | `FakeClock.cs.txt`, `FakeMailSender.cs.txt` (beside `ApiFixture.cs.txt`) | the clock and the mail sender of the tests, always (BR-13) |
| `src/Test/Integration/Samples/` | `sample/SamplesApiTests.cs.txt`, `sample/SamplesPageTests.cs.txt` | `<SubSystem>SamplesApiTests.cs` once per API (the four answers of BR-9 on the real database), `<SubSystem>SamplesPageTests.cs` once per client (the page with bUnit on the client's real registrations, only the API client faked, BR-13) |

The registration convention finds the handler, the queries and the repository with no line added (BR-7); the client's one registration method holds the Refit client, the service delegate and the view model.

### The sign-in's templates

The sign-in of BR-14 to BR-18 is written by `scripts/scaffold.mjs` from the templates under `.claude/templates/dotnet-scaffold/identity/` (left out with `--no-auth`). With it the sample's endpoints and page require a signed-in user; the script also adds the client's authorization package and links the sign-in page from the navigation.

| Template | Goes to |
|---|---|
| `identity/IdentityContracts.cs.txt` | `src/Contracts/Identity/IdentityContracts.cs`: the three commands (the values in the body), the sign-out commands, the answers and the Refit interface (BR-15) |
| `identity/IdentityDomain.cs.txt` | `src/Application/Identity/Domain/IdentityDomain.cs`: the user, the challenge, the session and the request count with their rules, the sign-in mail, and the repository, server key and current session interfaces (BR-15 to BR-17) |
| `identity/RequestSignInCodeHandler.cs.txt` | `src/Application/Identity/Handlers/RequestSignInCode/RequestSignInCodeHandler.cs`: the request for a code: the limit per address, earlier challenges ended, mail only to a known address (BR-15, BR-16) |
| `identity/VerifySignInCodeHandler.cs.txt` | `src/Application/Identity/Handlers/VerifySignInCode/VerifySignInCodeHandler.cs`: sign-in by code, the one answer for every failure (BR-15, BR-17) |
| `identity/VerifySignInLinkHandler.cs.txt` | `src/Application/Identity/Handlers/VerifySignInLink/VerifySignInLinkHandler.cs`: sign-in by the link's token (BR-15, BR-17) |
| `identity/SignOutHandler.cs.txt` | `src/Application/Identity/Handlers/SignOut/SignOutHandler.cs`: the session of the request revoked (BR-17) |
| `identity/SignOutEverywhereHandler.cs.txt` | `src/Application/Identity/Handlers/SignOutEverywhere/SignOutEverywhereHandler.cs`: every session of the user revoked (BR-17) |
| `identity/GetCurrentUserQuery.cs.txt` | `src/Application/Identity/Queries/GetCurrentUser/GetCurrentUserQuery.cs`: the user of the request, behind `GET /api/auth/me` (BR-17) |
| `identity/IdentityInfrastructure.cs.txt` | `src/Application/Identity/Infrastructure/IdentityInfrastructure.cs`: the EF mappings and the four repositories (BR-8) |
| `identity/IdentityScript.sql` | `src/Migrations/Scripts/2026120703_Identity.sql`: the tables of the users, the challenges, the sessions and the request count (BR-12) |
| `identity/AuthController.cs.txt` | `src/Host/<SubSystem>/Api/Controllers/AuthController.cs`, once per API: the controller on the use cases' interfaces, holding none of the flow (BR-14) |
| `identity/ApiIdentitySetup.cs.txt` | `src/Host/<SubSystem>/Api/Identity/ApiIdentitySetup.cs`, once per API: the server key, the session validator and the cookie's check, the fallback policy, the rate limiter, the mail sender of Development and the start-up checks, the answers (BR-15 to BR-18) |
| `identity/SignInPage.razor.txt` | `src/Host/<SubSystem>/Client/Identity/Pages/SignInPage.razor`: the page, routed at `/sign-in`: the address, then the code; the signed-in user with sign-out |
| `identity/SignInPage.razor.cs.txt` | `src/Host/<SubSystem>/Client/Identity/Pages/SignInPage.razor.cs`: the code-behind that injects the view model and hands it the link's fragment |
| `identity/SignInViewModel.cs.txt` | `src/Host/<SubSystem>/Client/Identity/SignInViewModel.cs`: the view model, interface and class |
| `identity/ClientAuthentication.cs.txt` | `src/Host/<SubSystem>/Client/Identity/ClientAuthentication.cs`: the session in the browser's storage (the token and its expiry only), the authentication state from `me`, the service delegate |
| `identity/RedirectToSignIn.razor.txt` | `src/Host/<SubSystem>/Client/Identity/RedirectToSignIn.razor`: where an anonymous visitor of a page marked `[Authorize]` is sent |
| `identity/App.razor.txt` | `src/Host/<SubSystem>/Client/App.razor`, in the place of the SDK's: the authorize route view |
| `identity/IdentityDomainTests.cs.txt` | `src/Test/Unit/Identity/IdentityDomainTests.cs`: the rules of the challenge and the session, each case its own test (BR-13) |
| `identity/SignInApiTests.cs.txt` | `src/Test/Integration/Identity/<SubSystem>SignInApiTests.cs`, once per API: one test per case of BR-15 to BR-18 on the real database, each carrying its acceptance criterion |
| `identity/SignInPageTests.cs.txt` | `src/Test/Integration/Identity/<SubSystem>SignInPageTests.cs`, once per client: the page with bUnit on the client's real registrations, only the API client and the browser faked (BR-13) |

The registration convention finds the handlers, the query and the repositories with no line added (BR-7); each API's `Program.cs` calls the identity setup after the cross-site setup; the client's one registration method holds the session store, the authentication state, the Refit client, the service delegate and the view model.

## What it leaves to the other packs

- **The hosts and the session** are the `blazor-wasm-azure` pack's: what runs where, what may stand in the browser, the client's structure and registrations, the cross-site rules, the session's cookie and bearer value, the controllers and health are stated in its guideline, `.claude/rules/architecture-blazor-wasm-azure.md`, and not here. This guideline adds only what lies behind them: how a user proves who they are (BR-14 to BR-18) and the session row that guideline's session token is checked against (BR-17).
- **`infrastructure/`** is the `azure-deploy` pack's: its rule, `.claude/rules/deployment-azure.md`, and its templates. This guideline says nothing of what is deployed or how.
- **The tests' rules** (their order, which tests are worth writing) are the `dotnet-shared` pack's testing guideline; BR-13 says only which project holds which kind.
- **The code inside a file** (one type per file, names, style, null, exceptions, async, logging, types, configuration and secrets, data access, a test's name and shape) is the `dotnet-shared` pack's coding guideline, `.claude/rules/coding-csharp.md`, with its anti-patterns; BR-20 and BR-21 say only what this solution adds.

## Anti-patterns

| Never | Because |
|---|---|
| A module with another layout than `Domain`, `Handlers`, `Queries`, `Infrastructure`; `Execute` on a handler or `Handle` on a query; an interface declared in another type's file | Four layouts and two method names are four things to learn and none to test (BR-5, BR-6) |
| A command or a DTO defined in Contracts and again in Application | Two shapes drift apart, and a mapping between them hides it (BR-6) |
| A mediator or a dispatcher between the controller and the handler | The controller's constructor no longer says what it uses (BR-6) |
| A handler that takes the data store, EF Core, configuration or an HTTP client | The use case cannot be tested at its interfaces, and the onion is gone (BR-4) |
| A handler that calls another handler | Two saves in one use case, and no test owns the pair (BR-6) |
| "Service" for a business module, a class that saves to the database on its own, or an entity | The word then says nothing (BR-8) |
| Host wiring in Application, or a web framework package referenced there | Application then knows its host (BR-4) |
| A failure answered with 200, as a bare string or as an anonymous object; exception text in an answer | The caller cannot tell what happened, and the text tells an attacker what the server runs (BR-9) |
| A `catch` in a handler that turns an exception into an error | A fault is reported as an expected failure and never logged (BR-9) |
| `DateTime.Now`, `DateTime.UtcNow` or `DateTimeOffset.UtcNow` outside the clock's implementation | No test can move the time (BR-4) |
| The sign-in written a second time, or any of it in a controller | Two flows are patched apart, and one keeps the gap (BR-14) |
| An earlier code that still works after a new request or after five wrong codes | The five attempts become five per code, without end (BR-15) |
| A limit counted in memory, or no limit per e-mail address | A second instance doubles the limit, and a restart resets it (BR-16) |
| A cookie or a token that is not checked against the session row; a session of a year; a session that only slides | It cannot be revoked, and a stolen one lives for ever (BR-17) |
| An answer, a status or a delay that says whether an e-mail address has an account | Anyone can list the users (BR-15) |
| The code or the link's token in a path or a query | Paths and queries are logged by every server and proxy on the way (BR-15) |
| A fixed code, a code that works in Development, or a switch that skips the check | It reaches production (BR-18) |
| An e-mail address, a code or a token in a log line | Whoever reads the log can sign in, or knows who did (BR-18) |
| A tenant filter that is off when the tenant is missing | A caller without a tenant then reads every tenant's rows (BR-10) |
| A package version or a build setting in a project file; a warning that passes | Projects drift apart, and the warnings pile up until nobody reads them (BR-2) |
| An image, a log, local emulator data or a credential-named file tracked at the root | The root says nothing any more, and a secret is one commit away (BR-3) |
| A `_plans`, `_qa` or `_reviews` folder | It goes stale beside the specs and the tests (BR-1) |
| Integration tests on SQLite, on an in-memory database or on a schema EF Core created | No test ever runs a migration script, and the tests pass on a database production does not have (BR-12, BR-13) |
| The kind of a test decided by a namespace or a name filter | A unit test moves to the wrong run unseen (BR-13) |
| An edit of a merged migration script | The journal says it ran, so no database gets the change (BR-12) |
| An assertion library that asks a paid licence for commercial use | Shouldly does the same without one (BR-13) |
