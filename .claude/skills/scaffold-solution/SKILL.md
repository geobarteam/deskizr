---
name: scaffold-solution
description: "Start this project's .NET solution with the architecture of the dotnet-scaffold pack: asks the solution's name, the subsystems, sign-in and the sample slice, shows the plan of `scripts/scaffold.mjs` and applies it on the owner's go, proves the result with `dotnet build` and `dotnet test`, and writes the Verification Commands, the Test levels, the reference feature and the risk areas into CLAUDE.md § Project settings. Use once in a project without a solution, or inside the first roadmap item of a port whose target is modern .NET. It never commits, pushes, signs in anywhere, creates a database outside the tests or writes a secret."
argument-hint: "Nothing, or the solution's name"
---

# Start the solution

Writes, for this project, the solution the guideline `.claude/rules/architecture-dotnet-solution.md` describes: the folders, the projects and their references, the build settings, the migrations, the three test projects with the architecture tests, the reference feature and the sign-in by e-mail and code. The script `scripts/scaffold.mjs` writes it, from the SDK's templates and the pack's under `.claude/templates/dotnet-scaffold/`; this skill asks what the script needs, shows its plan, runs it on the owner's go, proves the result and records it in the Project settings. Run it once, in a project without a solution.

**What this skill never does.** It never commits, never pushes, never signs in anywhere, never creates a database outside the tests, and never writes a secret: committing is the owner's, and the only databases it causes are the ones the integration tests create and drop themselves. Where a secret is needed, the server key of the sign-in, it writes the setting's name, `Identity:ServerKey`, and says how the developer sets it with user secrets, as the script's report shows; it asks for no value and puts none in a file.

**In a port** (the porting process leads): it runs inside the first roadmap item, `P-000`, on that item's branch, as the item's skeleton. The solution's name and the subsystems come from the roadmap and the inventory, not from a question; the sample slice is written only when the roadmap has no item yet that crosses every layer (otherwise `--no-sample`, and that item becomes the reference feature once it is built). The guideline is then the architecture of the target.

**Unattended** (`ZYGGY_JOB` set, so nobody is there to answer): it asks nothing, takes each recommended value, runs `apply` without waiting for a go, and lists every value it took in its final answer.

## 1. Read

Read first, and change nothing yet:

1. The guideline, `.claude/rules/architecture-dotnet-solution.md`, the script `scripts/scaffold.mjs` and the templates under `.claude/templates/dotnet-scaffold/`. When one is missing, stop and say that the `dotnet-scaffold` pack is not installed.
2. What the folder holds: a solution file (`.sln` or `.slnx`) anywhere at the root, a project under `src/`, a `README.md`, a `.gitignore`, and the folders of the guideline's layout. When it holds a solution file or a project under `src/`, stop: say that the script only starts one, and that a solution that exists follows the guideline by hand.
3. The SDK: `dotnet --version` and `dotnet --list-sdks`. The script needs .NET 10 or later; when it is missing or older, say so and stop before step 3. The projects target the framework the Project settings name (in a port its target, the porting rule's BR-30: Deskizr, .NET 10); the scaffold never moves them to a newer .NET on its own, and a newer .NET installed or released is no reason to. The solution starts on the latest stable SDK of that .NET, generally available and still supported, never a preview: when `dotnet --list-sdks` shows that the SDK in use is not the latest stable one of the target's .NET installed, say so and recommend installing it before the scaffold. The script then pins it: `global.json` names the SDK with `rollForward` `latestFeature`, and `Directory.Packages.props` holds, for every package, the latest stable version that supports the target framework, each floating major pinned to what the restore resolved, never a prerelease; a newer version that needs a newer framework is not outdated. In a port `node scripts/port.mjs check` runs the version check (BR-30), which compares each package with its latest version for the target, and a package it names as a fault is upgraded before the solution is handed over; outside a port, `dotnet list package --outdated` names the absolute newest version, so a package it names is upgraded only when that version supports the target framework.
4. In a port: the roadmap and the inventory under the port folder, for the solution's name, the subsystems and whether an item already crosses every layer.

## 2. Show and ask

Show what was found: the folder's name, the files that will be kept, the SDK's version, and in a port the values the roadmap gives.

Then ask, in one round, each with the recommended answer first:

| Question | Recommended |
|---|---|
| The solution's name | the folder's name, when it is a valid name (BR-11: segments of a letter followed by letters and digits, joined by dots); otherwise the nearest valid one |
| The subsystems, and which of them has a browser client | one subsystem, with a client |
| Sign-in by e-mail and code | yes |
| The sample slice | yes; in a port, only when the roadmap has no item yet that crosses every layer |

A name outside BR-11 is not passed to the script: say why and ask again. In a job, ask nothing: take each recommended value, and keep the list for the final answer.

## 3. Plan, then apply

1. Run `node scripts/scaffold.mjs plan --name <Solution> --subsystems <A>[,<B>]`, with `--api-only <B>` for a subsystem without a client, `--no-auth` when sign-in is not wanted and `--no-sample` when the sample is not wanted.
2. Show the plan: the commands in their order and the files, grouped by project, with the files that will be kept.
3. Run `node scripts/scaffold.mjs apply` with the same arguments only on the owner's go. Without a go, nothing is written, and the skill ends there. In a job, `apply` runs without a go.
4. A refusal or a failed `dotnet` command: stop, show the script's message, the failed command and its output, and what was already written. Do not run the script again over a half-written folder: what it wrote is the owner's to remove.

5. After `apply`, when the folder already had a `.gitignore`, the `.gitignore` lines the script lists as missing (its kept line, "lines of BR-3 missing: …") are added to the end of the existing `.gitignore`, each once, in the template's order, and nothing else of that file is changed; the script itself only lists them.

Keep the script's report: what it wrote, what it kept, what it did not expect, the missing `.gitignore` lines, an https address it did not find in the launch settings (its Not found list), and, with sign-in, the server key's setting.

## 4. Prove the result

1. Run `dotnet build`. It must end without a warning. When it does not, the skill repairs only what it wrote (a file the script wrote from a template, or a value it filled in), never a file it kept, and never turns a rule off or adds a suppression to get through; then it builds again.
2. Run `dotnet test` on the Unit and the Architecture projects. Repair as in 1.
3. Run `dotnet test` on the Integration project. Its fixture takes the SQL Server the environment variable `TEST_SQLSERVER` names, and otherwise the local instance `.` with Windows sign-in; it creates and drops its own databases.
4. When no SQL Server answers (neither the one `TEST_SQLSERVER` names nor the local instance `.`): say so plainly, name what is missing (a local SQL Server instance, or the variable), and say that the integration tests did not run and the solution is not proven. Do not claim the solution is proven.

A failure the skill cannot repair in what it wrote is reported with its output, and the skill goes on to step 5 with the commands as they are.

## 5. Write the Project settings

Write into `CLAUDE.md` § Project settings, keeping every value the project already has and asking before replacing one (in a job: keep it, and name it in the final answer):

- **Verification Commands**: in `.claude/spec-driven.json` under `verify.commands`, as the section says, in its order: `dotnet build -v q -nologo`; the Unit and the Architecture projects with `dotnet test`; the Integration project with `dotnet test`, named in `verify.integration` with its filter by class; the format check `dotnet format --verify-no-changes`. Every path with forward slashes. **In a port** (`P-000`), also `verify.reference` from the template `.claude/templates/porting-dotnet/verify-reference.json` of the `porting-dotnet` pack: the reference run's Build, the build, the Integration project's command (the same as `verify.integration`'s), its filter, and `PARITY_TARGET` `original` in its env; never Start or Stop as a command, the parity fixture starts and stops the application.
- **Test levels**: the Outer test and the Integration test are the API tests and the page tests of `src/Test/Integration/`, on the real container, the real database and bUnit, as the guideline's BR-13 says; the Unit test is `src/Test/Unit/`; the architecture tests are `src/Test/Architecture/`; the Integration test location is `src/Test/Integration/<Module>/`. Under Pack values, **Test projects** names the three `.csproj` files.
- **Reference feature**: `Samples`; with `--no-sample` and sign-in, `Identity`; with neither, none yet, the first feature built becomes the reference.
- **Human check**: how the developer starts the API and the client, and the client's local address from its launch settings; with sign-in, that the code of a sign-in is read in the API's log in Development.
- **Risk areas**: `Identity` (with sign-in) and `Migrations`, beside any the project already names.
- **Criterion ids on tests**: a trait, `[Trait("AC", "AC-<n>")]`, as the templates carry them.
- **Code analysis**: the analyzers in the build and `dotnet format --verify-no-changes`, as `Directory.Build.props` and `.editorconfig` set them.

## 6. Final answer

- What the script wrote and kept, and what it did not expect; the `.gitignore` lines it listed as missing, each named, and that they were added to the end of the existing `.gitignore`; an https address it did not find, with the fallback the client's settings name.
- What the build and the tests said: each command with its result; for the integration tests, their result or that they did not run and why.
- The values taken without asking (in a job: every recommended value that was taken), and the Project settings written or kept.
- With sign-in: the setting `Identity:ServerKey` and the user secrets the developer sets, as the script's report says.
- `apply-design` as the next step when that skill is installed (it comes with the design files of the .NET pack, on a yes to the setup's Blazor UI question): it puts the client's layout, sample page and sign-in page on the installed design skill's parts, run in a new session, before `setup-azure-deploy`.
- `setup-azure-deploy` as the next step after it: the `azure-deploy` pack's skill, which writes `infrastructure/` and the workflows for the applications this solution now has, run in a new session.
- Nothing is committed: committing is the owner's.
