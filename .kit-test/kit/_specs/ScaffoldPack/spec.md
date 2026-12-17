# Spec: Scaffold pack

## Status

- 2026-12-07: branch `feature/scaffold-pack` from `feature/porting-pack` (f5912d2), not from `main`: the pack builds on `blazor-wasm-azure` and `azure-deploy`, which are on `feature/porting-pack` and not yet on `main` (checked: `git merge-base --is-ancestor f5912d2 origin/main` says no). Decided by the owner on 2026-12-07. This branch is merged after `feature/porting-pack`.
- 2026-12-07: investigation done. Spec not written.
- 2026-12-07: the owner took every recommendation of the investigation (a new spec on its own branch; a skill that generates a compiling solution, with literal templates only for the files that must be exactly right; five projects with the onion enforced by an architecture test; separate test projects with integration tests on a real SQL Server migrated by the DbUp scripts) and decided: the built-in dependency injection container, LanguageExt, and the test framework most used on modern .NET, which is xUnit.
- 2026-12-07: spec written. Not approved. Critic not run. Q-1 to Q-10 are open, each written on its recommended answer.
- 2026-12-07: Q-4 decided by the owner: the integration tests use the local SQL Server instance `.`, or the server an environment variable names; no container.
- 2026-12-07: Q-1 to Q-3 and Q-5 to Q-10 decided by the owner, each on its recommended answer. Spec approved by the user.
- 2026-12-08: slices 1 to 5 and the final review accepted by the owner at 0bfdf7c (slice 1 at 4fc0d62, 2 at 306933c, 3 at e7d6aab, 4 at a745cae, 5 at 7a2d650; the final review's correction of AC-15 at 0bfdf7c). The Slices table says accepted for each. Not shipped.
- 2026-12-08: amended: the spec is brought in line with the built code on three deviations the owner accepted: a sign-in token is the id of its row followed by 32 random bytes, the row found by that id (BR-15, BR-17, AC-15); the Scaffold of slices 3 and 4 names what was built (the second sample query, the client's root and redirect, the shared service result, one template per sign-in use case, the two packages of sign-in, the templates of earlier slices each slice changed, the analyzer settings in `.editorconfig`), and Behavior's sample has two queries; `plan-roadmap` keys on the skill `scaffold-solution`, not on the pack's name (AC-22, the Scaffold of slice 5). No code depends on it: the code was there first. Critic not run. The three deviations were decided by the owner; the amended text was written in an unattended job. Not approved.

## Goal

**As a** developer who starts a .NET project, or who starts the target of a port, **I want to** run one skill and get a solution that builds, tests green and already holds the architecture (the folders, the projects and their references, one vertical slice from page to database, sign-in by e-mail and code, the migrations and the test projects), **so that** every later slice or roadmap item has a reference to follow and a test that fails when it leaves the architecture.

The architecture is the one of the reference solution (`D:\source\salon25-api`), read critically: what it does well is kept, what it does in several ways is reduced to one way, and what it lacks (an enforced domain layer, separated test kinds, tested migrations, a sign-in without the gaps found) is designed here.

## Findings

Read on 2026-12-07 in `D:\source\salon25-api` (branch `chain-demo`, c17added) and in this kit (f5912d2). Each finding says how it is known.

### The kit

- **Reference feature**: the two packs of 2026-12-07, `blazor-wasm-azure` (an architecture guideline with templates) and `azure-deploy` (a rule, templates and the skill `setup-azure-deploy`), and `dotnet-shared` (a script, `mutation-check.mjs`, installed in the project's `scripts/` folder and tested end to end with a fake `dotnet`). Read: their `pack.json`, rules, skill and templates; `tests/mutation-check.test.mjs`.
- **What a pack is**: a folder under `packs/` with `pack.json` (description, `recommend`, `needs`, agents, skills, rules, templates, scripts). Rules, skills and templates land under the project's `.claude/`, scripts in the project's `scripts/` (`tools/packs.mjs`). The installer refuses a pack without the packs it needs.
- **What the kit's tests assert for every pack**: the list of packs in order (`tests/pack-sources.test.mjs`, `tests/lean.test.mjs`, `tests/installer.test.mjs`), the kit's version in five test files, `.claude/rules/spec-driven.md` line 1 and `.claude-plugin/plugin.json`, the secret patterns of `tools/pack-checks.mjs` on every pack file, and that no pack file holds a name of the reference solution.
- **The gate**: the kit has no `CLAUDE.md` and no `.claude/spec-driven.json`; its tests run with `node --test "tests/*.test.mjs"` (README). The slice gate of this spec is that command.
- **An architecture guideline** is found by its first line, `<!-- guideline: architecture -->`. A project may hold more than one; `investigate` and `write-spec` read them all.
- **`blazor-wasm-azure` already states**, and this pack must not restate: what runs where, what may stand in the browser, the client's structure (feature folders, pages, view models, Refit interfaces in the contracts project, service delegates), CORS, the session (cookie plus a revocable session token), the Data Protection keys, the state-changing requests, the controllers, health. Its template `ApiCrossSiteSetup.cs.txt` declares `ISessionTokenValidator` and `SessionTokens`, to be implemented "over the project's session store"; "how a user proves who they are is the project's".
- **`azure-deploy` fixes the folder `infrastructure/`**: its rule and the `blazor-wasm-azure` guideline are scoped to `infrastructure/**`, and `setup-azure-deploy` writes there.
- **A port**: the first roadmap item, P-000, builds "the target's skeleton and the first parity test" (`packs/porting/skills/plan-roadmap/SKILL.md`). Nothing in the kit says what that skeleton is.
- **Risk areas touched**: a script that runs commands and writes files in a project; code templates for authentication and sessions.

### The reference solution: what holds and is kept

- **Layout**: `src/` with `Application`, `Contracts`, `Migrations`, `Test` and `Host/<SubSystem>/{Client,Server}`. The client references only Contracts; the server references Application and Contracts; Contracts references no project (the `.csproj` files).
- **One interface per use case, no mediator**: a controller takes `IMarkNoShowHandler` or `IGetBillByIdQuery` in its constructor; a class named `...Handler` writes, one named `...Query` reads; results are LanguageExt `Either<Error, T>` (`Application/Checkout/Handlers/MarkNoShow/MarkNoShowHandler.cs`, read).
- **Vertical slices**: the cleanest module layout is `Handlers/<UseCase>/` beside `Queries/` (Billing, CustomerNotes).
- **Registration by convention**: one module of the application registers every class by its name's suffix (`ApplicationModulesAutofacModule.cs`, read).
- **Sign-in without a password**: a link token of 32 random bytes and a six-digit code from the cryptographic generator, both stored only as hashes, single use, five attempts, compared in constant time; then an opaque session token stored hashed, no JWT and no outside identity provider (`CustomerAuthTokenService.cs`, read).
- **Migrations**: a console project on DbUp with embedded scripts named `yyyyMMddNN_Description.sql`, one transaction per script (`Migrations/Program.cs`, read).
- **Acceptance criteria as test categories** (`[Category("AC-n")]`), which is the kit's own rule.

### The reference solution: what the request assumed and is not there

- **No onion and no domain layer.** No aggregate, value object or domain event; the entities are EF classes without behavior in `Application/Shared/Storage`, the "domain" is extension methods on them, 38 of 65 handlers take the `DbContext`, several take `IConfiguration` or `HttpClient`, and no test enforces a layer (the Application report; `MarkNoShowHandler.cs` read).
- **The kinds of test are not separated.** One test project, split only by a namespace filter; 43 unit test files carry another namespace and run as integration tests. "End2End" runs in process, not in a browser. Integration tests run on SQLite created from the EF model, so no test ever runs a migration script. No component test: "markup tests" read the `.razor` file as text (`Salon25.Test.csproj` read; the Test report).
- **`_docs` and `_infrastructure` do not exist**: the folders are `docs/` and `infrastructure/`; `scripts/` and `_scripts/` both exist; `_plans` and `_qa` are stale; `_tools` holds a real application.

### The reference solution: what is not taken over

| Found | Where | Instead |
|---|---|---|
| Four module layouts; `Execute` and `Handle` mixed; interfaces sometimes inline | `src/Application` | One layout and one method name per kind (BR-5, BR-6) |
| Commands defined in Contracts and again in Application | `CreateDiaryAppointmentCommand` twice | Commands and DTOs live in Contracts only (BR-6) |
| "Service" means a business module, a helper, a writer to the database and an entity | 23 classes | One meaning (BR-8) |
| Host wiring (CORS, health) inside Application; ASP.NET Core packages referenced there | `Application/Shared/Hosting` | Application references no web framework (BR-4) |
| A failure answered with HTTP 200, or as a bare string, or as an anonymous object; exception text returned to the caller | the controllers; every handler's `catch` | One mapping of errors to problem details (BR-9) |
| `DateTime.Now` in 53 places beside a clock interface | `src/Application` | The clock only (BR-4) |
| The sign-in written twice, once in a controller | both `AuthController`s | One module (BR-14) |
| After five wrong codes the next older code becomes the one to guess | `ConsumeByCodeAsync`, read | A new request ends every earlier one (BR-15) |
| Limits counted in memory, per instance; no limit per address in one flow | `RateLimitingService` | BR-16 |
| A cookie that cannot be revoked; sessions of 365 days, sliding | both servers | BR-17 |
| An answer that says whether an e-mail address has an account | Appointment `send-link` | BR-15 |
| The link's token in the path of an API call | `GET verify/{token}` | BR-15 |
| The tenant filter is off when the claim is missing | `Salon25DbContext` line 119, read | Out of scope, with one statement (BR-10) |
| No shared build settings, no central package versions, warnings pass | no `Directory.Build.props` | BR-2 |
| Images, logs, emulator data and a credential-named file tracked at the root | `git ls-files` | BR-3 |
| A commercial licence on the assertion library since its version 8 | `FluentAssertions` 8.10 | Shouldly (Q-8) |

### Options considered, and chosen with the owner

- **What produces the solution.** Chosen: a script, `scaffold.mjs`, runs `dotnet new`, `dotnet sln add`, `dotnet add reference` and `dotnet add package`, and writes the pack's templates with the project's names filled in; a skill asks, runs it, proves the result and writes the Project settings. Project files and package versions are then those of the SDK and of the day, and the same input gives the same tree, which a test can assert. Not chosen: a file-for-file template tree (stale with every .NET release); a skill that writes every file from prose (not repeatable, not testable).
- **The onion.** Chosen: the five projects the owner named, each Application module with `Domain/`, `Handlers/`, `Queries/` and `Infrastructure/`, and an architecture test project that fails on a forbidden dependency. Not chosen: a Domain project of its own.
- **Tests.** Chosen: three test projects under `src/Test/`, and integration tests on a real SQL Server migrated by the migration scripts. Not chosen: one project with categories.

## Constraints

- ⚠️ The script runs commands and writes files in the developer's project. It starts `dotnet` with an argument list, never through a shell; it takes names only in the form of BR-11; it writes only under the folder it is given and never overwrites a file. The owner checks AC-9 and AC-10.
- ⚠️ The sign-in templates are security code. Every rule of BR-14 to BR-18 is stated in full and each has a test in the generated solution that carries its criterion. The owner checks AC-15 to AC-19 and reads the templates.
- No file of the pack holds a name, a domain, an identifier or a secret of the reference solution; every pack file passes the kit's secret patterns.
- The pack restates nothing of `blazor-wasm-azure` or `azure-deploy`: where they speak, the guideline names them.
- A C# template ends in `.cs.txt`, and every template but a JSON file starts with a comment that says where it goes and what is replaced, as the kit's other packs do.
- The existing tests of the kit stay green; only the list of packs and the version they expect change.

## Behavior

### The pack

`dotnet-scaffold`, needing `dotnet-shared` and `blazor-wasm-azure` (which needs `azure-deploy`): Q-1. It holds one rule, the guideline `architecture-dotnet-solution`; one skill, `scaffold-solution`; one script, `scaffold.mjs`; and its templates under `.claude/templates/dotnet-scaffold/`. `recommend`: when the project has no solution file yet, and for a port whose target is modern .NET.

### The solution it produces

```
<Solution>.sln or .slnx          Directory.Build.props   Directory.Packages.props
global.json   .editorconfig   .gitignore   CLAUDE.md (the project's, not written by this pack)
_specs/   _docs/   _tools/                     not shipped: for the people and agents who work here (Q-2)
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

### Rules

The guideline states each rule; "Enforced by" says what fails when it is broken. A rule without an enforcing test is a statement a reviewer quotes.

| # | Rule | Enforced by |
|---|------|-------------|
| BR-1 | **Folders.** A root folder whose name starts with `_` is not shipped and exists for the people and agents who work on the repository: `_specs/` (the specs), `_docs/` (what is true of the system and worth keeping: decisions, how-tos; never a log of a finished change), `_tools/` (scripts and small tools used while working), and `_port/` in a port. Everything that is built or deployed has no underscore: `src/`, `infrastructure/`. No `_plans`, `_qa` or `_reviews`: a plan is a spec, a check is a test | AC-7 |
| BR-2 | **One build setting for all.** `Directory.Build.props` turns on nullable reference types, implicit usings, the analyzers at their recommended level, code style in the build, and warnings as errors. `Directory.Packages.props` holds every package version; no project file holds one. `global.json` pins the SDK. `.editorconfig` holds the style the format check reads | The build; AC-6 |
| BR-3 | **A clean root.** The root holds the solution file, the build files, `README.md`, `CLAUDE.md`, the agent and editor configuration, and the folders of BR-1 and BR-2's layout. `.gitignore` covers build output, logs, test results, user files, local emulator data and local settings files. No image, log, database file, key or credential file is tracked there | An architecture test over the tracked root entries; AC-7 |
| BR-4 | **The onion, inside one project.** `Domain` depends on nothing of the solution and on no framework but the base library and LanguageExt. `Handlers` depend on `Domain`, on Contracts and on interfaces; never on `Infrastructure`, on EF Core, on configuration or on an HTTP client. `Queries` depend on Contracts and on the read-only view of the data store; never on a repository, and they never save. `Infrastructure` implements the interfaces `Domain` and `Shared/Domain` declare. Application references Contracts and no host, and no web framework. The time comes from the clock interface, never from the system clock directly | Architecture tests; AC-5 |
| BR-5 | **A module is a vertical slice.** One folder per business capability, with the four folders above and no other layout. A module reaches another module only through that module's query interfaces or through Contracts, never through its `Handlers`, `Domain` or `Infrastructure`. `Shared` holds only what two modules use | Architecture tests; AC-5 |
| BR-6 | **Handlers and queries.** One use case, one folder, one interface, one class. A handler has one method, `Handle`, taking the command and a cancellation token; a query has one method, `Execute`. Both return `Either<Error, T>`. A command, and every DTO that crosses the API, is a record in Contracts and nowhere else. A handler loads what it changes through a repository and saves once, through the unit of work. A handler never calls another handler; what two handlers share is a domain rule or a service. No mediator and no dispatcher: the controller takes the interface | Architecture tests (names, folders, one interface, the method); AC-5 |
| BR-7 | **Registration.** One extension method of Application registers every handler, query, repository and gateway by convention from its own assembly, on the built-in container; each API calls it and registers only what is the host's (the current user, the session, the mail sender). Nothing of Application is registered by hand in a host | An integration test that resolves every handler and query interface from the API's real container; AC-8 |
| BR-8 | **A service is a helper without a use case of its own**: a domain service in `Domain/` (logic over several entities, no outside dependency) or a gateway in `Infrastructure/` behind an interface (mail, storage, another system). A service is never called from a controller and never saves to the database on its own. The suffixes in use are `Handler`, `Query`, `Repository`, `Gateway`, `Service`; no `Dao`, `Manager`, `Provider`, `Helper` | Architecture tests on the suffixes and on controllers' dependencies; AC-5 |
| BR-9 | **Errors.** An expected failure is one of four kinds: not found, invalid, conflict, forbidden. The API maps them in one place to problem details with 404, 400, 409 and 403; it never answers 200 for a failure and never puts exception text in an answer. A handler does not catch an exception to turn it into an error: an unexpected exception reaches the API's exception handler, which answers 500 as problem details without detail and logs it. The shape of a command is validated at the API boundary; a business rule is checked in `Domain` and comes back as invalid or conflict | Integration tests of the sample slice; AC-12 |
| BR-10 | **Not in the scaffold, and how to add it.** Tenants: when a project adds them, a query filter fails closed (no tenant, no rows), and a handler takes the tenant from the current user, never from the caller. Roles and policies: the API's fallback policy already refuses an anonymous call (BR-18) | The guideline's statement |
| BR-11 | **Names.** The solution name and each subsystem name are one or more segments of a letter followed by letters and digits, joined by dots for the solution name only. Any other value is refused before anything is written, with "scaffold: `<value>` is not a valid name" | AC-9 |
| BR-12 | **Migrations.** One project, a console application on DbUp that is also a library: the runner is a method the integration tests call. The scripts are embedded, named `yyyyMMddNN_Description.sql`, each prefix used once, run in name order, one transaction per script, journaled. The connection string comes from the first argument or from an environment variable, never from a default in the code; without one it stops with exit code 2 and says what is missing. A failure ends with a code other than 0. It never waits for a key. A script that has been merged is not edited: a correction is a new script. The schema is the scripts': EF Core creates and migrates nothing | Unit tests on the script names; the integration fixture; AC-13 |
| BR-13 | **Tests.** Three projects on xUnit with Shouldly and NSubstitute. `Unit`: domain rules and handlers with fakes at their interfaces, and the client's view models. `Integration`: the API through its real entry point and real container on a real SQL Server that the migration runner brought to the current schema, and the client's pages rendered with bUnit on the client's real registrations with only the API clients, the clock and the browser faked. `Architecture`: the rules above. The kind of a test is the project it is in, never a name filter. Every integration test class uses a database of its own name, created by the runner, and no test depends on another's rows. The SQL Server is the one an environment variable names (a build agent sets it), and otherwise the developer's local instance, `.`, with Windows sign-in; the fixture starts no container (Q-4). A database a test class created is dropped when the class ends, and its name starts with the solution's name and `_Test_`, so nothing else on the instance is ever touched. Faked in integration tests: the mail sender (it keeps what was sent), the clock, and nothing else of Application | The project layout; AC-11, AC-13 |

#### Sign-in by e-mail and code ⚠️

One module of Application, `Identity`, and one controller per API. No password, no JWT, no outside identity provider. Every rule is applied in full.

| # | Rule |
|---|------|
| BR-14 | **One implementation.** The flow lives in the `Identity` module's handlers; a controller holds none of it. A second subsystem's API calls the same handlers |
| BR-15 | **The challenge.** `POST /api/auth/request-code` with an e-mail address always answers 202 with the same body, whether or not the address has an account, and sends mail only to an address that has one. A request creates a challenge: a six-digit code drawn uniformly from the cryptographic generator, and a link token, which is the challenge's id (32 hex digits, not secret) followed by 32 bytes from that generator. Neither is stored: the code is stored as an HMAC-SHA-256 under a server key over the challenge's id and the code, the token as the SHA-256 hash of the whole token. The challenge of a link is found by the id its token starts with, never by a comparison on a hash, and the whole token is then checked against the stored hash. The server key comes from configuration; outside the Development environment the API does not start without it. A challenge expires after 10 minutes, is used once, and allows 5 wrong codes, after which it is dead. A new request for an address ends every earlier challenge of that address. `POST /api/auth/verify-code` (address and code) and `POST /api/auth/verify-link` (token) take their values in the JSON body, never in a path or a query; the link in the mail carries the token in the fragment of a client URL, so no server logs it. Every failure of either has one answer, 400 "The code is not valid or has expired", whatever the cause: unknown address, no challenge, wrong code, expired, used, dead. Hashes are compared in constant time |
| BR-16 | **Limits.** At most 5 requests per e-mail address per 15 minutes, counted in the database over every request, known address or not, so the limit holds across instances and reveals nothing; at most 20 calls of the three anonymous endpoints together per client address per hour, by the framework's rate limiter. Over a limit: 429 |
| BR-17 | **The session.** A successful verification creates a session row (its id, the user, the SHA-256 hash of its token, created, last used, expires, revoked) and signs the caller in as `blazor-wasm-azure` says: the cookie, and the token returned once in the answer. The token is the session's id (32 hex digits, not secret) followed by 32 random bytes from the cryptographic generator. The cookie carries the session's id, and the cookie and the token are both checked against the session row on a request, so a revoked or expired session is refused on either path: on the token's path the row is found by the id the token starts with, never by a comparison on a hash, and the whole token is then compared with the stored hash in constant time. A session ends after 30 days without use and at the latest 90 days after it was created (Q-5). `POST /api/auth/sign-out` revokes the session; `POST /api/auth/sign-out-everywhere` revokes every session of the user; `GET /api/auth/me` answers the user's id, name and e-mail address, or 401 |
| BR-18 | **Around it.** The API's fallback policy requires a signed-in user: an endpoint is public only when it says so. No e-mail address, code or token is written to a log; a log line names a user by id. In the Development environment the mail sender writes the mail to the log so a developer can sign in; outside it the API does not start while that sender is the registered one. There is no code that always works and no switch that skips the check, in any environment |

An address without an account is not given one: registration is the project's (Q-6).

### The script

`node scripts/scaffold.mjs <plan|apply> --name <Solution> --subsystems <A>[,<B>] [--api-only <B>] [--no-auth] [--no-sample] [--dir <folder>]`

- `plan` prints, as JSON, the commands it would run in order and the files it would write, and changes nothing.
- `apply` does it: the solution and the projects with `dotnet new`; the references and the packages with `dotnet`; the templates, with the names filled in; the files `dotnet new` adds that the layout does not have (sample classes and pages) removed. It then prints what it wrote, what it kept, and the two commands that prove the result (`dotnet build`, `dotnet test`).
- It refuses, writing nothing: a name outside BR-11; a folder that already holds a solution file or a `src/` folder with a project ("scaffold: this folder already holds a solution; the script only starts one"); a `dotnet` that is missing or older than .NET 10; a missing template folder ("the dotnet-scaffold pack is not installed"); a missing `blazor-wasm-azure` template when a subsystem has a client.
- A file that exists (a `.gitignore`, a `README.md`) is kept and listed as kept. For `.gitignore` the lines of BR-3 that are missing are listed, not added.
- A `dotnet` command that fails stops the run: the command, its output and what was already written are printed, and the exit code is 1.
- Without `--no-sample` it writes the sample slice: a module `Samples` with one handler (add a sample, with one business rule), two queries (list them; get one by its id), their controller, the client's page with its view model, the migration script of its table, and a test at each level. It is the project's reference feature until the first real one exists.
- Without `--no-auth` it writes the `Identity` module, its controller, its migration script, the client's sign-in page and its tests, and the sample's endpoints require a signed-in user.
- `MUTATION_CHECK_DOTNET` is the precedent: `SCAFFOLD_DOTNET` names another `dotnet` to start, which is how the kit's tests run the script without the SDK.

### The skill

`scaffold-solution`, run once in a project without a solution. It reads the guideline and what the folder holds; shows what it found; asks, in one round and recommended answer first, the solution's name (the folder's name), the subsystems and which have a client, whether sign-in is wanted (yes) and whether the sample slice is wanted (yes); runs `plan` and shows it; on the owner's go runs `apply`; then runs `dotnet build` and `dotnet test` and repairs only what it wrote. It ends by writing the values the kit asks for into `CLAUDE.md` § Project settings (the Verification Commands, the Test levels with the three projects, the reference feature, the Human check, the risk areas `Identity` and `Migrations`), and by naming `setup-azure-deploy` as the next step.

- **In a port** (the porting process leads): it is run inside the first roadmap item, P-000, on that item's branch; the solution's name and subsystems come from the roadmap, and the sample slice is written only when the roadmap has no item yet that crosses every layer. The guideline is then the architecture of the target.
- **Unattended** (`ZYGGY_JOB` set): it asks nothing, takes each recommended value, runs `apply`, and lists every value it took in its final answer.
- **It never** commits, pushes, signs in anywhere, creates a database outside the tests, or writes a secret: where one is needed (the server key of BR-15) it writes the setting's name and how the developer sets it with user secrets.
- **When the integration tests cannot run** (no SQL Server answers: neither the one the environment variable names nor the local instance `.`): it says so plainly, names what is missing, and does not claim the solution is proven.

### Edge cases

| Case | Expected behavior |
|------|-------------------|
| The folder is a git repository with only a README and a `.gitignore` | Both kept; the missing ignore lines are listed |
| Two subsystems, one without a client | Two APIs, one client; one `Identity` module; both APIs call the one registration method |
| `--no-auth` | No `Identity` module, controller, script or page; the fallback policy is not set and the guideline's sign-in section is said not to apply, as `blazor-wasm-azure` says for an application without sign-in |
| `--no-sample` with sign-in | `Identity` is then the only module, and the Project settings name it as the reference feature |
| The SDK's template writes a file the layout does not expect | The script removes the files it knows; any other is left and listed under "not expected" |
| `apply` is run a second time | Refused: the folder already holds a solution |

## Diagrams

### What happens

```mermaid
flowchart TD
    A[Developer runs scaffold-solution] --> B[Skill reads the guideline and the folder]
    B --> C{Folder already holds a solution}
    C -- yes --> X[Stops and says so]
    C -- no --> D[Skill asks name, subsystems, sign-in, sample]
    D --> E[Script plan: commands and files shown]
    E --> F{Owner says go}
    F -- no --> X2[Nothing written]
    F -- yes --> G[Script apply: dotnet new, references, packages, templates]
    G --> H{A dotnet command fails}
    H -- yes --> X3[Stops with the command and its output]
    H -- no --> I[Skill runs build and tests]
    I --> J{Green}
    J -- no --> K[Repairs what it wrote, or says what is missing]
    K --> I
    J -- yes --> L[Writes the Project settings and names the next step]
```

## Acceptance criteria

Kit tests are Node tests; "the texts" are assertions on the pack's files, as for the kit's other packs. A skill's and a template's behavior in a real project cannot be run by the kit's tests without the SDK: AC-20 runs it where the SDK is, and the human checks prove it otherwise.

| # | Criterion | Check |
|---|-----------|-------|
| AC-1 | The kit has the pack `dotnet-scaffold` between `blazor-wasm-azure` and `dotnet-shared`; it needs the packs of Q-1, declares one rule, and every file it declares exists | Unit: the pack sources |
| AC-2 | Given an empty temporary project, an install with the pack and the packs it needs, at level 1 and at level 3, puts the guideline in place unchanged; without a needed pack the install is refused naming it and writes nothing | Integration: the installer |
| AC-3 | The guideline starts with `<!-- guideline: architecture -->`, is scoped to `src/**` and the root build files, says how to use it before writing code and when judging a diff, and states BR-1 to BR-13 each as a statement a finding can quote, with what enforces it; it names `blazor-wasm-azure` for the hosts and the session and `azure-deploy` for `infrastructure/`, and restates neither | Unit: the texts |
| AC-4 | ⚠️ The guideline states BR-14 to BR-18 in full, every case named (the same answer for a known and an unknown address; the code's and the token's source, length and stored form; the server key and the refusal to start without it; expiry, single use, five attempts, a new request ending earlier ones; values in the body, the token in the fragment; one failure answer for six causes; both limits; the session row, both paths checked, both lifetimes, the three endpoints; the fallback policy, the logs, the development sender, no bypass), and an anti-pattern table with each thing of Findings that is not taken over | Unit: the texts |
| AC-5 | The architecture test template holds a test for each enforced rule of BR-4, BR-5, BR-6 and BR-8, each carrying its rule's number, and none is skipped or empty | Unit: the template's text |
| AC-6 | `plan` for a solution with one subsystem lists, in order: the solution, the eight projects at the paths of Behavior, each project added to the solution, the references of Behavior and no other (the client to Contracts only; the API to Application and Contracts; Application to Contracts; the test projects), the packages per project, and the files of BR-2; it writes nothing | Integration: the installed script, `plan`, in a temporary project |
| AC-7 | `apply` with a fake `dotnet` runs exactly the commands `plan` listed, in that order, each as an argument list; afterwards the folders of BR-1 exist, each `_` folder with a README saying what belongs there; the build files of BR-2 and `.gitignore` are written with every placeholder filled; the root-entries test template is in the Architecture project | Integration: the installed script, `apply`, with a fake `dotnet` |
| AC-8 | The registration template registers by convention from Application's assembly and names no handler or query by hand; the Integration project holds the test that resolves every handler and query interface from the API's container | Unit: the templates' text; integration: `apply` writes both |
| AC-9 | ⚠️ A name outside BR-11 is refused with BR-11's message, exit code 2, and nothing is written or run, for each of: an empty name, a name with a space, with `..`, with a slash, with a backslash, with a quote, with `;`, with `&`, with `$(`, starting with a digit, starting with `-`, and a subsystem name with a dot | Integration: the installed script, one case per value |
| AC-10 | ⚠️ `apply` refuses a folder that holds a solution file or a project under `src/`, a missing or too old `dotnet`, and a missing template folder, each with its message and nothing written; it keeps an existing `.gitignore` and `README.md` and lists them; when a `dotnet` command fails it stops, prints the command and its output, and exits 1; no file is written outside the given folder | Integration: the installed script, one case each |
| AC-11 | `apply` writes the three test projects on xUnit with Shouldly and NSubstitute, bUnit in Integration, and no reference from Unit to a host's API; the integration fixture template takes the SQL Server from the environment variable and otherwise the local instance `.` with Windows sign-in, starts no container, creates one database per test class with the migration runner under the name prefix of BR-13 and drops it afterwards, and fakes only the mail sender and the clock | Integration: `apply` with a fake `dotnet`; unit: the template's text |
| AC-12 | With the sample: `apply` writes the `Samples` module in the four folders, its command and DTO in Contracts only, its controller, the error mapping, the client's page and view model, and a test at each level; the sample's integration test template covers 201 for a valid sample, 400 as problem details for the broken business rule, 404 as problem details for an unknown id, and 500 as problem details without exception text when the handler's repository throws. With `--no-sample` none of these is written | Integration: `apply`; unit: the templates' text |
| AC-13 | The migrations templates hold the runner as a callable method and the program around it: the connection string from the argument or the environment variable and exit code 2 without one, a code other than 0 on failure, no wait for a key, embedded scripts in name order, one transaction per script; the Unit project holds the test that every script name matches the pattern and no prefix is used twice | Unit: the templates' text; integration: `apply` writes them |
| AC-14 | With sign-in: `apply` writes the `Identity` module, one controller per API calling its handlers, its migration script and the client's sign-in page, and sets the fallback policy; with `--no-auth` none of them, and the sample's endpoints are public | Integration: `apply`, both ways, and with two subsystems |
| AC-15 | ⚠️ The sign-in templates draw the code and the token's 32 bytes from the cryptographic generator, put the id of its row in front of each token and find the row by that id, store the HMAC and the hash and never the values, read the server key from configuration and refuse to start outside Development without it, and compare in constant time; no template holds `Random`, a fixed code, a comparison with `==` on a hash, or a lookup of a row by its hash | Unit: the templates' text, including the absence of each weak form |
| AC-16 | ⚠️ The sign-in integration test template holds a test, carrying this criterion, for each of: the same status and body for a known and an unknown address, and mail only for the known one; a right code signs in; a wrong code fails with the one answer; the sixth attempt fails even with the right code; a code after 10 minutes fails (the clock moved); a code used twice fails; after a second request the first code fails and the second works; a right link token signs in and a used one fails; an unknown address with any code gets the one answer | Unit: the template's text, one named test per case |
| AC-17 | ⚠️ The same template holds a test for each of: the sixth request for one address within 15 minutes answers 429, also for an unknown address; the twenty-first anonymous call from one client address within the hour answers 429 | Unit: the template's text |
| AC-18 | ⚠️ The same template holds a test for each of: after sign-out the cookie is refused and the token is refused; after sign-out-everywhere a second session of the same user is refused on both paths; a session unused for 30 days is refused; a session 90 days old is refused though used the day before; `me` answers 401 without a session; an endpoint without an attribute answers 401 to an anonymous call | Unit: the template's text |
| AC-19 | ⚠️ No sign-in template logs an e-mail address, a code or a token (no such value is an argument of a log call); the development mail sender is registered only in Development and the API's start-up check refuses it elsewhere; no pack file holds a name, a domain, an identifier or a secret of the reference solution, and every pack file passes the kit's secret patterns | Unit: the templates' text; the pack sources |
| AC-20 | Where a .NET 10 SDK or later answers and `SCAFFOLD_REAL_DOTNET=1`: `apply` in a temporary folder, with sign-in and the sample, then `dotnet build` ends without a warning and `dotnet test` on the Unit and Architecture projects ends green; elsewhere the test is reported as skipped with its reason | Integration: the installed script with the real `dotnet` |
| AC-21 | The skill `scaffold-solution` says what Behavior has: what it reads and asks, recommended answer first; that it shows the plan and applies on the owner's go; that it proves the result and says plainly when the integration tests could not run; what it writes into the Project settings; what it does in a port and in a job; what it never does. It names no agent or skill outside its pack and the packs it needs | Unit: the texts |
| AC-22 | The pack declares the skill and the script; an install puts `.claude/skills/scaffold-solution/SKILL.md` and `scripts/scaffold.mjs` in place. The README's pack table has the row; the setup skill names when to recommend the pack and `scaffold-solution` as the step after installing it; `plan-roadmap` says the skeleton of P-000 is this skill's when the skill `scaffold-solution` is installed, naming the skill and never the pack `dotnet-scaffold`, because the porting pack names no stack; each slice's version is in the kit's version line and manifest, with a CHANGELOG entry and upgrade notes | Integration: the installer; unit: the texts |

## Slices

Until slice 3 the script writes no sample and until slice 4 no sign-in, whatever the options say, and its report says so. The kit has no page and no API: every outer test is an integration test of the installer or of the installed script against a temporary project, as for the kit's other packs. The kit's own `security-review` runs once, in the final review, because slices 2 to 5 are ⚠️.

| # | Slice | Criteria | Outer test | Human check | State |
|---|-------|----------|------------|-------------|-------|
| 1 | A developer installs `dotnet-scaffold` and has the architecture of a solution as a guideline (kit 3.11.0) | AC-1 to AC-4 | Integration, the installer against an empty temporary project: the pack installs with the packs it needs at level 1 and level 3, the guideline in place unchanged; without a needed pack it is refused and nothing is written | Install into a scratch folder; read the guideline beside the reference solution: every rule is one it keeps, or one of the corrections of Findings; nothing in it is the reference's own | accepted |
| 2 | ⚠️ A developer runs the script and gets a solution skeleton that builds: the projects, their references, the build settings, the folders, the migration runner and the test projects with the architecture tests (kit 3.12.0) | AC-5 to AC-11, AC-13, AC-20 | Integration, the installed script in a temporary project with a fake `dotnet`: `plan` lists the commands and files and writes nothing; `apply --no-sample --no-auth` runs exactly those commands and writes the files; each refusal of AC-9 and AC-10 writes nothing | In a scratch folder with the real SDK: `node scripts/scaffold.mjs apply --name Demo --subsystems Shop --no-sample --no-auth`; `dotnet build` shows no warning; `dotnet test` is green; add a `using` of EF Core to a class under a `Handlers` folder: the Architecture tests go red naming BR-4 | accepted |
| 3 | ⚠️ The skeleton comes with one vertical slice from the page to the database, as the reference feature (kit 3.13.0) | AC-12 | Integration, the installed script with a fake `dotnet`: `apply --no-auth` writes the sample's files at every layer and its tests at each level; `--no-sample` writes none of them | With the real SDK and the local SQL Server instance: `apply --name Demo --subsystems Shop --no-auth`; `dotnet test` is green, the integration tests included; start the API and the client, add a sample on the page and see it listed; add one that breaks the rule and see the message | accepted |
| 4 | ⚠️ The skeleton comes with sign-in by e-mail and code (kit 3.14.0) | AC-14 to AC-19 | Integration, the installed script with a fake `dotnet`: `apply` writes the `Identity` module, one controller per API for two subsystems, the script, the page and the tests; `--no-auth` writes none and leaves the sample public | With the real SDK: `apply --name Demo --subsystems Shop`; set the server key with user secrets as the script says; `dotnet test` is green; start both, ask a code, read it in the API's log, sign in, see the samples, sign out, and see the samples page send you to sign-in; read the sign-in templates against BR-14 to BR-18 | accepted |
| 5 | ⚠️ A developer runs `scaffold-solution` and gets the solution proven and the Project settings written; a port's first item uses it (kit 3.15.0) | AC-21, AC-22 | Integration, the installer against an empty temporary project: the install puts the skill and the script in place. The skill is checked as text: the kit cannot run a pack's skill in a test, so what it does is proven by the human check | In an empty scratch repository with the kit at level 3 and the packs: run `scaffold-solution`; it asks the four things, shows the plan, and after the go writes the solution, runs the build and the tests green, and `CLAUDE.md` § Project settings names the commands, the three test projects and the reference feature; nothing is committed | accepted |

## Scaffold

Every file marked modify was read at f5912d2 and exists. A slice changes the version files after the slice before it.

### Slice 1: the pack and its guideline (kit 3.11.0)

| File | Change | What changes and why |
|------|--------|----------------------|
| `packs/dotnet-scaffold/pack.json` | create | The pack: description, `recommend`, `needs` (Q-1), the rule (AC-1) |
| `packs/dotnet-scaffold/rules/architecture-dotnet-solution.md` | create | The guideline of role `architecture` with its paths scope: how to use it, the layout, BR-1 to BR-18 with what enforces each, the anti-patterns, what it leaves to the two other packs (AC-3, AC-4) |
| `README.md` | modify | The pack table's row with what it needs; the version |
| `.claude/skills/setup/SKILL.md` | modify | The Packs point: when to recommend the pack |
| `.claude/rules/spec-driven.md`, `.claude-plugin/plugin.json`, `CHANGELOG.md` | modify | 3.11.0 and its entry above 3.10.0, with upgrade notes |
| `tests/pack-sources.test.mjs` | modify | The list of packs; the pack's declaration, needs, role line and scope; the guideline's statements; no name of the reference (AC-1, AC-3, AC-4) |
| `tests/installer.test.mjs` | modify | The install at two levels, the refusal without a needed pack (AC-2); the unknown-pack message's list; the version |
| `tests/lean.test.mjs`, `tests/porting.test.mjs`, `tests/unattended.test.mjs` | modify | The list of packs and the version they expect |

- **Wiring**: none.

### Slice 2: the script and the skeleton (kit 3.12.0)

| File | Change | What changes and why |
|------|--------|----------------------|
| `packs/dotnet-scaffold/scripts/scaffold.mjs` | create | `plan` and `apply`: the name check, the refusals, the commands as argument lists, the templates with names filled in, the removal of the SDK's sample files, the five templates of `blazor-wasm-azure` written into the client and the API, the report; `SCAFFOLD_DOTNET` (AC-6, AC-7, AC-9, AC-10) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/Directory.Build.props`, `Directory.Packages.props`, `global.json`, `editorconfig.txt`, `gitignore.txt` | create | The build settings of BR-2 and the ignore lines of BR-3; the two dot files carry `.txt` so that no tool reads them where they lie |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/folder-readme-specs.md`, `folder-readme-docs.md`, `folder-readme-tools.md` | create | What belongs in each `_` folder (BR-1) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/ApplicationRegistration.cs.txt` | create | The one registration method, by convention (BR-7, AC-8) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/SharedDomain.cs.txt` | create | The clock, the four error kinds, the current user and the unit of work as interfaces (BR-4, BR-9) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/SharedInfrastructure.cs.txt` | create | The data store, its read-only view, the system clock (BR-4, BR-6) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/ApiProgram.cs.txt`, `ApiErrorMapping.cs.txt` | create | The API's composition, calling the registration method and the cross-site setup of `blazor-wasm-azure`; the one mapping of errors to problem details and the exception handler (BR-7, BR-9) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/ClientProgram.cs.txt`, `ClientRegistration.cs.txt` | create | The client's composition and its one registration method, as `blazor-wasm-azure` asks |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/MigrationRunner.cs.txt`, `MigrationsProgram.cs.txt`, `InitialScript.sql` | create | The runner as a method, the program around it, the first script (BR-12, AC-13) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/ArchitectureTests.cs.txt`, `RootEntriesTests.cs.txt` | create | One test per enforced rule, numbered; the tracked root entries against the allowed list (AC-5, AC-7) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/MigrationScriptNameTests.cs.txt`, `ApiFixture.cs.txt`, `RegistrationTests.cs.txt` | create | The script name test (Unit); the integration fixture: the API's real host, the SQL Server by variable or the local instance, a database per class, dropped afterwards, the fake mail sender and clock; the resolve-everything test (AC-8, AC-11, AC-13) |
| `packs/blazor-wasm-azure/templates/blazor-wasm-azure/ApiCrossSiteSetup.cs.txt`, `CookieHandler.cs.txt` | modify | Marker comments around the parts that exist only with sign-in, so the script can write either form from the one text; no rule and no line of code changes (Q-10) |
| `packs/dotnet-scaffold/pack.json` | modify | Declares the script and the templates |
| `tests/scaffold.test.mjs` | create | The script's pure parts; the installed script end to end with a fake `dotnet`; every refusal; the opt-in run with the real SDK (AC-6 to AC-11, AC-13, AC-20) |
| `tests/pack-sources.test.mjs` | modify | The templates declared, each with its first comment line, `.cs.txt` for C#, the texts of AC-5, AC-8, AC-11, AC-13 |
| `README.md`, `.claude/rules/spec-driven.md`, `.claude-plugin/plugin.json`, `CHANGELOG.md`, `tests/installer.test.mjs`, `tests/lean.test.mjs`, `tests/porting.test.mjs`, `tests/unattended.test.mjs` | modify | 3.12.0, its entry and the version the tests expect; the installer test that the script lands in `scripts/` |

- **Wiring**: in the generated solution, `ApiProgram` calls Application's registration method and the cross-site setup; the client's `Program` calls its registration method. In the kit: none.

### Slice 3: the sample slice (kit 3.13.0)

| File | Change | What changes and why |
|------|--------|----------------------|
| `packs/dotnet-scaffold/templates/dotnet-scaffold/sample/SampleContracts.cs.txt` | create | The command, the DTO and the Refit interface, in Contracts (BR-6) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/sample/SampleDomain.cs.txt`, `AddSampleHandler.cs.txt`, `GetSamplesQuery.cs.txt`, `GetSampleByIdQuery.cs.txt`, `SampleInfrastructure.cs.txt` | create | The module's four folders: the entity with its rule and the repository interface; the handler; the two queries, each in its own folder (the list; one sample by its id, which answers AC-12's 404 for an unknown id); the mapping and the repository (BR-4 to BR-6) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/sample/SamplesController.cs.txt`, `SampleScript.sql` | create | The controller on the two interfaces and the error mapping; the table's script |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/sample/SamplesPage.razor.txt`, `SamplesPage.razor.cs.txt`, `SamplesViewModel.cs.txt`, `SamplesServiceDelegate.cs.txt` | create | The page, its code-behind, its view model and its service delegate, as `blazor-wasm-azure` structures a client |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/sample/SampleDomainTests.cs.txt`, `AddSampleHandlerTests.cs.txt`, `SamplesApiTests.cs.txt`, `SamplesPageTests.cs.txt` | create | A test at each level: the rule; the handler on fakes; the API on the real database with the four answers of AC-12; the page with bUnit on the real registrations |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/ClientRegistration.cs.txt` | modify | The sample's lines (its Refit client, service delegate and view model) between sample markers, which the script drops with `--no-sample`; the source-generated JSON context of what crosses the API, and the Refit clients registered as generated clients on it, so that nothing is serialized by reflection in the browser |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/SharedDomain.cs.txt`, `SharedInfrastructure.cs.txt` | modify | The read-only view of the data store is declared in `Shared/Domain` and implemented in `Shared/Infrastructure`: a query may not depend on an `Infrastructure` namespace (BR-4) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/editorconfig.txt` | modify | The suffix `Delegate` is allowed (CA1711): the client's service delegates end in it, as `blazor-wasm-azure` names them |
| `packs/dotnet-scaffold/scripts/scaffold.mjs` | modify | Writes the sample unless `--no-sample`, the controller and its API test per API, the page and its files per client, the navigation link put before the body directive of the SDK's layout; reads the markers of any name (sign-in, sample); the plan lists it |
| `packs/dotnet-scaffold/pack.json`, `packs/dotnet-scaffold/rules/architecture-dotnet-solution.md` | modify | The templates declared; the guideline names the sample as the reference feature and where each template goes |
| `tests/scaffold.test.mjs`, `tests/pack-sources.test.mjs` | modify | The sample written and not written; the texts of AC-12; AC-20 now with the sample |
| `README.md`, `.claude/rules/spec-driven.md`, `.claude-plugin/plugin.json`, `CHANGELOG.md`, `tests/installer.test.mjs`, `tests/lean.test.mjs`, `tests/porting.test.mjs`, `tests/unattended.test.mjs` | modify | 3.13.0, its entry and the version the tests expect |

- **Wiring**: in the generated solution, the sample's handler, query and repository are found by the registration convention, with no line added; the client's registration method gains the Refit client, the service delegate and the view model; the page's route is in the navigation.

### Slice 4: sign-in by e-mail and code (kit 3.14.0)

| File | Change | What changes and why |
|------|--------|----------------------|
| `packs/dotnet-scaffold/templates/dotnet-scaffold/identity/IdentityContracts.cs.txt` | create | The three requests, the `me` answer and the Refit interface |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/identity/IdentityDomain.cs.txt` | create | The user, the challenge and the session with their rules (expiry, attempts, single use, both lifetimes), the code and token generation, the hashing, the repository and mail interfaces (BR-15, BR-17) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/identity/RequestSignInCodeHandler.cs.txt`, `VerifySignInCodeHandler.cs.txt`, `VerifySignInLinkHandler.cs.txt`, `SignOutHandler.cs.txt`, `SignOutEverywhereHandler.cs.txt`, `GetCurrentUserQuery.cs.txt` | create | The use cases, one template each because a use case is one folder, one interface and one class (BR-6): request (the limit per address, earlier challenges ended, mail only to a known address); verify by code; verify by link (the challenge found by the id the token starts with); sign-out; sign-out-everywhere; `me` (BR-14 to BR-17) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/identity/IdentityInfrastructure.cs.txt`, `IdentityScript.sql` | create | The mapping and repositories; the tables of users, challenges, sessions and request counts |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/identity/AuthController.cs.txt`, `ApiIdentitySetup.cs.txt` | create | The controller, holding no logic; the API's part: the session validator `blazor-wasm-azure` asks for, the check of the cookie's session, the fallback policy, the rate limiter, the development mail sender and the start-up checks (BR-16 to BR-18) |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/identity/SignInPage.razor.txt`, `SignInPage.razor.cs.txt`, `SignInViewModel.cs.txt`, `ClientAuthentication.cs.txt` | create | The page (address, then code; the link's fragment), its view model, the authentication state from `me` and the token store `blazor-wasm-azure` asks for |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/identity/App.razor.txt`, `RedirectToSignIn.razor.txt` | create | The client's root with sign-in, written in the place of the SDK's: the authorize route view renders a page that requires sign-in for a signed-in user and otherwise the redirect, the one place an anonymous visitor is sent to the sign-in page, with where to return to |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/ServiceResult.cs.txt` | create | What every service delegate of the client answers (the value, or the message to show) and the one failure handling they all call, in the client's `Shared/Services`; written for every client, with or without the sample and sign-in, because the sample's and the sign-in's delegates both use it |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/ApiProgram.cs.txt`, `ClientRegistration.cs.txt` | modify | The sign-in's lines between sign-in markers, which the script drops with `--no-auth`: in the API the calls of the identity setup; in the client the session, the authentication state, and the sign-in's Refit client, service delegate and view model |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/sample/SamplesApiTests.cs.txt`, `SamplesPage.razor.txt`, `SamplesServiceDelegate.cs.txt`, `SamplesViewModel.cs.txt` | modify | With sign-in the sample requires a signed-in user: the page carries the authorize attribute and each API test signs in first, both between sign-in markers; the delegate and the view model use the shared service result instead of one of the sample's own |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/editorconfig.txt` | modify | CA1848 is off for the cross-site setup file only, by a section scoped to that file's path: it is the `blazor-wasm-azure` template taken as it is, and its one warning line is not a logger message delegate |
| `packs/dotnet-scaffold/templates/dotnet-scaffold/identity/IdentityDomainTests.cs.txt`, `SignInApiTests.cs.txt`, `SignInPageTests.cs.txt` | create | The rules as unit tests; one integration test per case of AC-16 to AC-18; the page with bUnit |
| `packs/dotnet-scaffold/scripts/scaffold.mjs` | modify | Writes the module unless `--no-auth`, one controller and one identity setup per API, the client's root in the place of the SDK's and the navigation link to the sign-in page; with sign-in adds two packages, `Azure.Extensions.AspNetCore.DataProtection.Blobs` to each API (the Data Protection keys the cross-site setup of `blazor-wasm-azure` needs for the session cookie) and `Microsoft.AspNetCore.Components.Authorization` to each client (the authentication state, the authorize attribute on a page); writes the service result for every client; the sample's endpoints and page then require sign-in; prints the setting to put in user secrets |
| `packs/dotnet-scaffold/pack.json`, `packs/dotnet-scaffold/rules/architecture-dotnet-solution.md` | modify | The templates declared; where each goes |
| `tests/scaffold.test.mjs`, `tests/pack-sources.test.mjs` | modify | With and without sign-in, two subsystems (AC-14); the texts of AC-15 to AC-19, the absence of each weak form included |
| `README.md`, `.claude/rules/spec-driven.md`, `.claude-plugin/plugin.json`, `CHANGELOG.md`, `tests/installer.test.mjs`, `tests/lean.test.mjs`, `tests/porting.test.mjs`, `tests/unattended.test.mjs` | modify | 3.14.0, its entry and the version the tests expect |

- **Wiring**: in the generated solution, the API's `Program` calls the identity setup after the cross-site setup; the handlers and repositories are found by the convention; the client's registration method gains the session and the token store, the authentication state provider, and the sign-in's Refit client, service delegate and view model; the client's root renders the redirect to the sign-in page for an anonymous visitor of a page that requires sign-in; the sign-in page's route is in the navigation.

### Slice 5: the skill (kit 3.15.0)

| File | Change | What changes and why |
|------|--------|----------------------|
| `packs/dotnet-scaffold/skills/scaffold-solution/SKILL.md` | create | The skill, as Behavior has it (AC-21) |
| `packs/dotnet-scaffold/pack.json`, `packs/dotnet-scaffold/rules/architecture-dotnet-solution.md` | modify | Declares the skill; the guideline names it as what writes the solution |
| `packs/porting/skills/plan-roadmap/SKILL.md` | modify | P-000's skeleton is `scaffold-solution`'s when that skill is installed: the text keys on the skill, not on the pack's name, because the porting pack names no stack (AC-22) |
| `README.md`, `.claude/skills/setup/SKILL.md` | modify | The pack's row and the Packs point name the skill as the step after installing |
| `.claude/rules/spec-driven.md`, `.claude-plugin/plugin.json`, `CHANGELOG.md` | modify | 3.15.0 and its entry, with upgrade notes |
| `tests/pack-sources.test.mjs`, `tests/installer.test.mjs`, `tests/unattended.test.mjs`, `tests/porting.test.mjs`, `tests/lean.test.mjs` | modify | The skill declared and installed; its text, the job's part where the kit's unattended tests live; the `plan-roadmap` line; the version |

- **Wiring**: none.

## Out of scope

- Adding a subsystem or a module to a solution that exists: done by hand from the guideline and the reference feature.
- A subsystem rendered on the server, a mobile client, a background worker.
- Tenants, roles and policies beyond the fallback policy (BR-10); registration of new users (Q-6); a production mail sender, which is the project's first decision.
- Any database but SQL Server, any migration tool but DbUp, any client hosting but the one of `blazor-wasm-azure`.
- A UI component library, localization, logging and telemetry beyond what the SDK's templates bring.
- A browser test project: the kit allows an end-to-end browser test once per feature, and the project adds it when it wants one.
- Changing `azure-deploy` or `blazor-wasm-azure`, apart from the marker comments of Q-10.
- Cleaning up the reference solution. One thing found there is for its owner: a file with a credential-like name is tracked at its root.

## Open questions

No question is open. Q-4 was decided by the owner on 2026-12-07 as written below; Q-1 to Q-3 and Q-5 to Q-10 were decided by the owner on 2026-12-07, each on its recommended answer, which comes first. Changing one changes the part it names, through `amend-spec`.

- [x] **Q-1. Which packs does it need?** Recommended: `dotnet-shared` and `blazor-wasm-azure` (and so `azure-deploy`): a client beside an API is exactly that architecture, and the CORS and session rules then stand in one place. Alternative: `dotnet-shared` only, with the session rules repeated here and any hosting possible, at the price of two texts that must stay equal. Changes the pack, BR-17 and slice 1.
- [x] **Q-2. `_infrastructure/` or `infrastructure/`?** You named `_infrastructure`. Recommended: `infrastructure/`, because BR-1 keeps the underscore for what is not shipped and Bicep is deployed, and because `azure-deploy` writes and scopes its rule there. Alternative: `_infrastructure/`, which changes `azure-deploy`'s rule, skill, templates and workflows and `blazor-wasm-azure`'s scope in this spec. Changes BR-1 and the layout.
- [x] **Q-3. The `_` folders: `_specs`, `_docs`, `_tools` (and `_port` in a port), and no others?** Recommended: yes. Changes BR-1.
- [x] **Q-4. Where does the SQL Server of the integration tests come from?** Decided by the owner on 2026-12-07: the developer's local SQL Server instance, `.`, with Windows sign-in, as the owner works; an environment variable names another server, which is how a build agent supplies one. No container. Changes BR-13 and AC-11.
- [x] **Q-5. Lifetimes and limits.** Recommended: a code lives 10 minutes with 5 attempts; a session ends after 30 days without use and at most 90 days after sign-in; 5 requests per address per 15 minutes and 20 anonymous calls per client address per hour; each a setting with these defaults. Changes BR-15 to BR-17.
- [x] **Q-6. An address without an account.** Recommended: it gets the same answer and no mail, and no account; how users come to exist is the project's. Alternative: the first sign-in creates the account, which suits a public application and lets anyone create accounts. Changes BR-15.
- [x] **Q-7. Is the code's hash keyed?** Recommended: yes, an HMAC under a server key: six digits hashed without a key are found in a moment by whoever reads the table. The price is one secret per environment. Alternative: a plain salted hash, as the reference. Changes BR-15 and AC-15.
- [x] **Q-8. The other test libraries.** Recommended: Shouldly for assertions (FluentAssertions asks a paid licence for commercial use since version 8), NSubstitute for fakes, bUnit for pages, ArchUnitNET for the architecture tests. Changes BR-13.
- [x] **Q-10. How does the script write the cross-site setup for a solution without sign-in?** The template of `blazor-wasm-azure` holds the sign-in parts and says in a comment to leave them out by hand. Recommended: marker comments around those parts in that template and in the cookie handler, which the script reads, so the security code stays in one text. Alternative: a second, smaller copy in this pack, which must then be kept equal by hand. Changes slice 2 and two files of `blazor-wasm-azure`.
- [x] **Q-9. Names.** Recommended: pack `dotnet-scaffold`, guideline `architecture-dotnet-solution`, skill `scaffold-solution`, script `scaffold.mjs`, sample module `Samples`, sign-in module `Identity`, host projects `Api` and `Client`; kit 3.11.0 to 3.15.0.
