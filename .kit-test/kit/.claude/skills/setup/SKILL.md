---
name: setup
description: "Install or update the spec-driven kit in a project folder, from this kit folder: survey the project and its existing Claude Code setup, agree with the user what the kit takes over, copy the kit without overwriting the project's own files, and write the project's settings."
argument-hint: "The path of the project folder, e.g. '../my-project'"
disable-model-invocation: true
---

# Setup

This session runs in the kit folder. The project to set up is another folder, given as the argument; ask for it when it is missing. Nothing of the kit is in the project until step 6, and by then the user has seen what will be added and has decided what the kit takes over.

The kit fits into the harness the project already has. It does not replace it: the project's own skills, agents, hooks, rules and settings stay, unless the user decides otherwise for a named file.

Rules for this skill:

- Change files only in the project folder, and only the ones named here. Change nothing in the kit folder.
- Copy kit files with `node tools/install.mjs`, never by hand: the script records what it installed, so a later update or removal knows which files are the kit's.
- Do not commit, push, or switch branches in the project. Do not start on a feature.
- The skills listed in this session are the kit's and the user's own. The project's skills, agents, hooks and rules are not loaded here: read them from the project's `.claude/` folder.

Read `.claude/rules/spec-driven.md` in the kit folder first, so you know what you are installing.

## 1. Check the project folder

- It exists and is not the kit folder. If Claude Code has no access to it, ask the user to grant it (`/add-dir <path>`).
- Git state: whether it is a repository, the current branch, whether the working tree is clean. Advise a clean tree on a branch of its own, so the install is one diff the user can review and revert. Go on when the user prefers otherwise.
- `.claude/spec-driven.install.json` exists: this is an **update**. Read the kit version, level, options and packs recorded there, tell the user what the new version changes for them, and keep the project's existing answers in steps 3 to 5. Update only with the same or a newer kit: an older kit does not know the packs and would plan their files as `remove`. When a project test rule asks for break-on-purpose checks (for example T-4 of `testing-for-agents`), tell the user to align it with the kit's no-break rule (the build never modifies, comments out or breaks production code to see a test fail) and name the rule and its number; the installer does not edit project-owned rules, so the user changes it or keeps it knowingly.
- **Update only**: on an update that keeps the recorded level, options and packs (the usual update to a newer kit), run `node tools/install.mjs update <project>` in place of steps 3 to 9. It keeps what is recorded, installs what is new, updates what the project has not changed, and ends with a checklist of what is left by hand: the upgrade notes of every version after the recorded one, each Pack value of an installed pack that `CLAUDE.md` lacks, each kept file, a new session, the verification run and the commit. Go through the checklist with the user, doing the items that are this skill's (a missing Pack value, step 5 and step 8), then report (step 10). A change of level, options or packs is a full setup, with `apply`.

## 2. Survey the project

Find out, by reading and by running read-only commands in the project folder:

- whether there is working code, or the project is empty or freshly scaffolded;
- the language, framework and build tool, and the commands the project already uses to build, test, lint and format (project files, scripts, CI definitions, README);
- which test levels exist: unit tests, and anything that goes through a real entry point to real persistence; and how existing tests are tagged or named;
- how the application is started locally and where it answers;
- the default branch, the other long-lived branches, how recent branches and commits are named;
- whether `node` is available: the hooks and the verification runner need it.

## 3. Survey the existing harness

Read what the project already has for Claude Code, and sort it by concern:

| Concern | Where to look |
|---|---|
| Planning | `CLAUDE.md`, `.claude/rules/`, skills that plan or brainstorm, a folder of specs, plans or PRDs, plugins enabled in `.claude/settings.json` |
| Test-first procedure | A TDD skill or rule |
| Review | Reviewer agents, review skills, CI checks |
| Verification | A script that runs everything (`npm run verify`, `make check`), pre-commit hooks |
| Commit and branch policy | `permissions` and `hooks` in `.claude/settings.json`, git hooks |

Also note the user-level skills and plugins listed in this session that prescribe a planning or building workflow: they will be active in the project too.

Then run the installer's plan, which writes nothing:

```
node tools/install.mjs plan <project>
```

It reports each kit file as `add`, `same`, `update`, `modified` (a kit file the project changed) or `collision` (the project's own file at the same path), and what it would add to `.claude/settings.json`. On an update it includes the packs recorded for the project.

## 4. Agree with the user what the kit takes over

Present what you found, then ask, with your recommendation first:

- **Process**, before the level: the spec-driven workflow (level 3), or a port (level 2, `porting`, and the stack pack with what it needs). A pack that brings a process says so in its `pack.json` (`process`); for `porting` read its `recommend` line. For a port, also recommend the stack pack whose `recommend` line matches the original (for an original on the .NET Framework: `porting-dotnet`, which needs `porting` and `dotnet-shared`, so recommend the three together); without a matching stack pack the port runs on `porting` alone. Recommend the port when the target is empty and the owner names an original application to port; otherwise the spec-driven workflow. A port is installed at level 2 (or at level 3 with manual skills, which the installer otherwise refuses); the porting rule then leads instead of the spec-driven rules file. After a port, when `node scripts/port.mjs check --close` is green in the project (the porting rule, The close), the update takes it to level 3 with manual skills for its new features: recommend that, keep the pack and its process (the roadmap and the notes stay as history), and write the scope line after a port in step 8. Before the close, an update keeps the port's level.
- **Level.** How much of the kit to install:
  1. the review agents only: nothing changes until one is asked for;
  2. plus the guards: hooks next to the project's own hooks, among them the guard's confirmation on commit and push in attended sessions (an unattended job, `ZYGGY_JOB` set, is not asked; protected branches stay refused);
  3. plus the workflow: skills, templates and the rules file. This changes Claude's default behavior in the project: the Spec Gate applies to every request, and plan mode and plan files are no longer used.
  Recommend 3 for a project without a planning workflow of its own, and 1 or 2 as a first step for a project that has one.
- **Packs.** The kit's packs are the folders under `packs/` in the kit folder, one `pack.json` each with the pack's description, when to recommend it, the packs it needs, and the agents, skills and rules it holds. They are optional, belong to no level, and are not loaded in this session: read `pack.json`. Show every pack with one line, recommend it when the project matches its `recommend` line (for `dotnet-shared`: any `.csproj` in the repository; for `porting-dotnet`: a port whose original is on the .NET Framework; for `azure-deploy`: an `infrastructure/` folder with a `.bicep` file, a workflow that signs in to Azure, or a pack in the list that needs it; for `blazor-wasm-azure`: a `.csproj` on `Microsoft.NET.Sdk.BlazorWebAssembly` or a `staticwebapp.config.json`, and a port whose owner names Blazor WebAssembly on Azure as the target; say that it fixes the hosting (a Static Web App and an App Service), so a project hosted otherwise does not take it, and that it needs `azure-deploy`; for `dotnet-scaffold`: a project without a solution file (no `.sln` or `.slnx`), and a port whose target is modern .NET; say that it needs `dotnet-shared` and `blazor-wasm-azure`, and so `azure-deploy`, which fix the hosting, and that a project with a solution of another architecture does not take it), and ask which to install. A pack that `needs` another is only installed with it: say so when recommending it. With `azure-deploy` installed in a project that deploys to Azure, name `setup-azure-deploy` as the step that follows the installation: the pack's skill, which writes the project's `infrastructure/` folder and workflows, run in a new session in the project. With `dotnet-scaffold` installed in a project without a solution, name `scaffold-solution` as the step that follows the installation, before `setup-azure-deploy`: the pack's skill, which writes the solution, proves it with the build and the tests and writes the Project settings, run in a new session in the project (in a port, inside the first roadmap item). On an update, the recorded packs stay unless the user changes the list; a recorded pack the kit no longer has (kit 3.0.0 removed `operations`, `dotnet-library`, `blazor-server` and `blazor-wasm`) is dropped by the installer: its unchanged files are removed and its changed ones kept and listed; tell the user which. Core skills the project edited show as `modified, kept`: name them, so the user can merge the new text by hand. Then run the plan again with the choice, `node tools/install.mjs plan <project> --packs <name>[,<name>]...` (or `--packs none`), and go through it: a project that already has its own file at a pack path sees `collision` and decides per file in the next point.
- **Each concern, one owner.** For every concern of step 3 where the project has something: the existing piece stays, the kit takes over, or the kit plugs into it. Planning cannot be shared: two planning workflows in one session make Claude unpredictable. Verification is best plugged in: the project's own command becomes the kit's verification command.
- **Manual skills** (level 3): whether `new-feature` and `bugfix` may start on their own when a request matches, or run only when typed (`--manual-skills`). Recommend manual while the kit does not own planning for the whole project.
- **Each kept file.** For every `collision, kept` and `modified, kept` row: keep the project's file (default), or replace it (`--overwrite <path>`). When the project keeps its own file where the kit expects one, say what that means, for example that the kit's `bugfix` skill is absent and the project's is used.
- **Scope**, when the existing planning workflow stays for part of the work: where the kit's workflow applies. It is written into `CLAUDE.md` in step 8.

At levels 1 and 2, skip in the next steps what belongs to a higher level, and say so in the report.

## 5. Ask what the project cannot tell you

Ask in one or two rounds, offering what you found as the default answer:

- **Reference feature**: the existing feature that new features should mirror. In a project without one: "none yet; the first feature built becomes the reference".
- **Risk areas**: where the user wants to give a go before code is written. Propose a short list from what you saw (authentication, personal data, database schema, public contracts). Warn that a long list marks almost every slice ⚠️ and doubles the stops.
- **Branches**: the main line (`main` or `master`), protected, which changes only through a pull request from the working branch `dev`; the working branch (**Working branch**, `dev`), where Claude commits, merges and pushes without a pull request, created from the up-to-date main line when it does not exist; and how an optional feature branch is named (with a title, never only a job id, from `dev`, merged into `dev` by Claude). Propose the naming the project's CI triggers expect. A project whose main line is `dev` itself keeps `dev` protected: write `baseBranch` `dev` and say so.
- **Commit format**, when the history does not show one.
- **Integration test**: what that level goes through in this project, so that "the slice's integration test" has one meaning. When no such level exists yet, agree what it will be.
- **UI test**, when the project has a user interface: how a page is tested on a stubbed service, and how the stub is switched on so the user can open the page without a backend.
- **Human check**: how the user wants to try a slice (run command, address, test account or seed data), and which browser tool Claude may use to try it first.
- **Human check and browser tool, for a port**: the **Human check** is "not established yet: item P-000 establishes it" (how the port is started and where it answers). The **Browser tool** is always recorded, never none: the parity reviewer uses it for the walk-through of each item's flows on the original and on the port (the porting rule, BR-28). Propose the Playwright MCP server as the project's own server (step 8, `node tools/install.mjs browser <project>`): a user-level plugin's server is not started in a job. It is enabled and its tools added to `permissions.allow` of the project's `.claude/settings.json` in step 8, so no session has to ask for it, and a job that ports items must be given it: its tools allowed.
- **Criterion ids on tests**: how a test carries `AC-<n>`. Propose the mechanism the test framework already has (a trait or category, a tag, a marker), and the test name where it has none.
- **Pack values**, one per line of the template's `### Pack values` marked with a chosen pack: the pack's agents, skills and rules read them from `CLAUDE.md` by the line's label. Propose what the project shows. For a port, when every answer is in the request, ask nothing more for the port:
  - `dotnet-shared`, **Test projects**: every test project's `.csproj`, in backticks with forward slashes; propose the projects under `src/Test/` (or whose name ends in `Tests`). **Mutation threshold**: propose `80`.
  - `porting`, five values: **Reference source**, the original's folder (absolute, forward slashes, outside the target) ` @ ` the full commit, offering the commit you read with `git -C <original> rev-parse HEAD` (read-only: run nothing in the original that changes it, and build nothing there); **Port folder**, propose `_port/`; **Port branch**, propose `port/<item id>-<short-name>` from the target's base branch, and write next to it that the reference run, the analysis and the roadmap share the fixed branch `port/reference-run` from the same base; **Stacks**, the source and the target stack in words, from what the original shows; **Reference run folder**, the disposable copy the original is built and run from, outside the original and the target, propose a folder next to the target.

  On an update, keep the lines already in `CLAUDE.md` and ask only the missing ones of the installed packs: a value already written is never asked twice.
- **In a job** (`ZYGGY_JOB` set, nobody to answer), setup for a port asks nothing: a value the request leaves out takes its recommended value (level 2, `_port/`, the branch pattern above, a run folder next to the target, the browser tool proposed above), and the final answer lists each value taken that way. When the request does not name the original's folder, which cannot be recommended, setup writes nothing and its final answer says so.

## 6. Install

Run the installer with what was agreed:

```
node tools/install.mjs apply <project> --level <n> [--manual-skills] [--packs <name>[,<name>]...|none] [--overwrite <path>]...
```

It copies the kit files of that level and the files of the chosen packs, skips the project's own files, merges the guard into `.claude/settings.json` (level 2 and up) next to the project's own hooks and rules, and records the result, packs included, in `.claude/spec-driven.install.json`. On an update from a kit before 2.4.0 it also takes away the eight `permissions.ask` entries for commit and push that kit added: the guard asks now, and a static rule cannot be answered in an unattended job. Show the user its output: it names the packs next to the level and says what it removed.

When it reports that `permissions.deny` already blocks commit or push: that blocks the commands even when the user asks for them, and the guard cannot ask for a denied command. Show the user the entries and remove them only on their say; the guard then asks in attended sessions.

## 7. Establish the Verification Commands

Run, in the project folder, each command you found: build, unit tests, UI tests, integration tests, the format or lint check in its non-modifying form, and one filtered test run. Prefer the project's own command that runs everything, when it has one. Write every command, here and in `CLAUDE.md`, with forward slashes (`src/Test/Unit/X.Tests/bin/Debug/net8.0/X.Tests.exe`, `dotnet test src/Test/Unit/X.Tests/X.Tests.csproj`): Git Bash, PowerShell and the unattended jobs all run that form, and a backslash path breaks in Git Bash.

- A command that fails, or passes with warnings, is reported to the user with its output. Do not repair the project as part of the setup unless the user asks.
- A level that does not exist yet is written down as "not established yet". Do not invent a command you have not run.

Copy the project's `.claude/templates/spec-driven.json` to `.claude/spec-driven.json` (level 2 and up; on an update, keep the existing file) and fill it in:

- `specsDir`, `protectedBranches`;
- `baseBranch`: the project's main line, which `dev` reaches by pull request (`main` unless the owner names another); the guard treats it as protected whatever `protectedBranches` says;
- `workingBranch`: the working branch, `dev` (the template's value): the guard passes commit and push there without a prompt and refuses its rewrite and deletion; never list it in `protectedBranches`, which keeps it protected, as for a project whose main line is `dev`;
- `ownerGrants`: the owner's standing grants, which the guard reads and Claude never changes. Ask the owner the three grants each separately, each defaulting to no: `commit` (Claude commits the work the user has accepted without being asked each time), `push` (Claude pushes its working branch and opens its pull request), `mergeByPullRequest` (Claude merges the branch into the base through a pull request at the workflow's merge point). Write `true` only for a grant the owner gave in this session's answer; setup never writes a grant the owner did not give, and an unanswered grant is `false`. On an update, show the grants recorded and keep them unless the owner changes them. Whatever is granted, a commit or push on a protected branch, a force-push and a deletion stay refused;
- `allowOnProtected`: what may be edited on a protected branch. Keep the defaults (specs, `.claude/`, `CLAUDE.md`); add a path only when the user asks for it;
- `verify.commands`: the commands that work, in the order build, unit, UI, integration, lint;
- `verify.format`: only for a format check that is not a `dotnet format` command, a regular expression matching it (e.g. `"prettier --check"`). The slice gate leaves the format check out; it runs once per feature, in the feature gate of the final review, like the analyzers;
- `verify.integration`: which of `verify.commands` is the integration command and how to filter it to named tests, so the slice gate (`verify.mjs --slice <test>...`) runs only the integration tests written in the slice, while the feature gate (no argument) runs them all: `command` (that entry, verbatim), `filter` (appended to it, `{tests}` for the joined names), `test` (one name, `{name}`) and `separator`. For dotnet on test names: `"filter": "--filter \"{tests}\""`, `"test": "FullyQualifiedName~{name}"`, `"separator": "|"`; on a trait, `"test": "Category={name}"`. Run the filtered form once with a real test name. Leave it `null` when there is no integration level yet: the slice gate then runs every command;
- `verify.shell`: `null` runs the commands in the system's default shell (`cmd.exe` on Windows, `sh` elsewhere). Set `"pwsh"`, `"powershell"` or `"bash"` when the commands need that shell;
- `verify.failPattern`: a regular expression that makes a passing command fail when its output matches, for tools that report warnings with exit code 0 (for example `warning [A-Z]+[0-9]+`). `null` when the build already fails on warnings.
- **For a port**: `process` from the pack's declaration in its `pack.json` (`{ "name", "rule", "unit" }`, for `porting` the name `porting`, the rule `porting`, the unit `roadmap item`); `readOnlyDirs` with the original's folder, the folder of **Reference source** without the commit; and the port folder (**Port folder**, e.g. `_port/`) added to `allowOnProtected`. Without a process pack, `process` stays `null`. `verify.reference` stays `null` until item P-000, the parity harness, establishes the reference gate (`verify.mjs --reference <test>...`): `commands` and `integration` shaped like `verify.commands` and `verify.integration`, run against the original from the **Reference run folder**, and `env` with the values that point the tests at the original. Without a port it stays `null`.
- **Empty target** (a port starts in one): there is no command to run yet. Write `verify.commands` empty, and in `CLAUDE.md` record the Verification Commands and the reference gate as "not established yet: item P-000 establishes them". The reference run records how the original is built and runs (`run-reference`, `_port/reference-run.md`); P-000 establishes the commands and the reference gate on it. Then skip the green run below and say so in the report.

Then run `node <project>/.claude/hooks/verify.mjs`. It must be green, with every command passing through the runner and not only when typed by hand. If it is not, fix the configuration, not the project.

Add `.claude/spec-driven.state.json` and `artifacts/` to the project's `.gitignore`: the runner keeps in the first which state of the tree it last saw green, and the review agents write their reports under the second, to be read once by the session that started them, as the mutation check writes its full reports under `artifacts/mutation/`. A feature's `_specs/<FeatureName>/mutation-<n>.md` is not ignored: it is committed with each slice. With the `porting` pack, add `.playwright-mcp/` to the `.gitignore` too: the browser tool of the walk-through writes its output there, and a change outside `artifacts/` would discard the parity reviewer's verdict. Add `.claude/zyggy.lock` too, at every level: the job runner writes its lock file there while a job runs in the project, and it is never project content.

With the dotnet-shared pack, check that the mutation check can run: `dotnet tool restore` in the project folder must restore `dotnet-stryker` (the installer pins 5.1.0 in `.config/dotnet-tools.json`; the tool comes from nuget.org); when it cannot, tell the user what `dotnet tool restore` printed (README, "The mutation check"), and do not remove the tool.

Advise, and change only on the user's go, the built-in .NET analysis the final review runs (the **Analysis** line): `EnableNETAnalyzers`, an `AnalysisLevel` and `EnforceCodeStyleInBuild` in `Directory.Build.props`, the rule severities in `.editorconfig`, `TreatWarningsAsErrors` where the project chooses it, and `dotnet format --verify-no-changes`. None of it needs a server.

## 8. Write the project settings

Fill in the kit's `.claude/templates/project-settings.md` with the answers, and put the result in the project's `CLAUDE.md`:

- no `CLAUDE.md`: create one with a title line, one or two sentences on what the project is, and the Project settings section;
- an existing `CLAUDE.md`: add the Project settings section and keep everything else. Where it holds instructions that contradict what was agreed in step 4, show the user the lines and propose the change; do not remove them unasked.

Write the outcome of step 4 into that section, in the place the template marks:

- the kit owns planning for the whole project: the line that this workflow leads, naming the competing skills;
- the kit owns part of it: the scope, for example "The spec-driven workflow applies to features started with `/new-feature`; everything else follows the workflow above." The project's own `CLAUDE.md` is what decides between the two, so the line has to be there;
- a port: the template's process line, that the porting process leads, as `.claude/rules/porting.md` says, with the roadmap item as its unit of work. At level 2 it replaces the section's first sentence, since the spec-driven rules file is not installed;
- after a port, on the update to level 3 with manual skills: the template's scope line after a port, which replaces the process line: the porting process leads within its scope (the port folder and a reopened roadmap item), as `.claude/rules/porting.md` says, and everything else, a new feature started with `/new-feature` included, follows the spec-driven workflow. The update keeps the pack, so the porting rule stays installed for that scope.

For a port, also create the port folder (**Port folder**, e.g. `_port/`, with a `.gitkeep`) in the project; its artefacts are written later by the pack's skills. And make the browser tool the project's own MCP server: run `node tools/install.mjs browser <project>`, with `--locale <culture>` and the original's culture (en-US for an en-US original; ask the owner when the inventory does not say): it writes that locale into the server's configuration, `.claude/browser-server.json` (`browser.contextOptions.locale`), and starts the server with `--config` on it, so every walk starts in the original's culture without a script runner (porting BR-38). It extends the server entry only when the kit wrote it; for the project's own entry it names the `--config` argument to add by hand. A job session gets no MCP server from a user-level plugin, only the servers of the project's `.mcp.json` that its settings enable, so a browser the owner has as a plugin is not there in a job. The command adds the Playwright MCP server `playwright` (`npx @playwright/mcp@latest --headless --isolated`, command `npx` on every OS, so a committed `.mcp.json` is the same on every machine) to the project's `.mcp.json` unless that file already has a server of the same package, which it keeps and uses under its own name; it never replaces an entry of `.mcp.json`. It adds the server to `enabledMcpjsonServers` and the browser tool's tools, `mcp__<server>__*`, to `permissions.allow` of the project's `.claude/settings.json`, next to the entries already there. The server's name, command and tools stand in one place, `tools/install.mjs` (`BROWSER_SERVER`, `BROWSER_ARGS`, `BROWSER_TOOLS`); the project's `.mcp.json` may name another. Write the **Browser tool** line as the server the command printed and its tools, e.g. "the MCP server `playwright` of `.mcp.json`; its tools `mcp__playwright__*`", followed by the job tools the command printed one by one (`mcp__playwright__browser_click`, `mcp__playwright__browser_navigate`, `mcp__playwright__browser_snapshot` and the rest of its list): the porting pack's texts read the server and the tools from that line and never name them. The report says a job that ports items must allow those tools one by one: a job runner may refuse a tool rule with a wildcard such as `mcp__playwright__*` and then start the job with no MCP server at all (zyggy up to v0.33.x; a wildcard works there only once its spec 66 ships). `permissions.allow` keeps the wildcard: Claude Code accepts it.

Under `### Pack values`, write only the lines of the installed packs, with the values of step 5; remove the other lines, and without a pack remove the heading. On an update, keep the existing lines. The heading and the labels are the contract the pack items read by: do not rename them.

Write the **Guidelines** line when an installed pack holds guidelines (a rule whose first line is `<!-- guideline: <role> -->`): the roles it installs, for example "testing", "testing, porting" for a port with `dotnet-shared` and `porting-dotnet`, or "testing, architecture" with `dotnet-shared` and `blazor-wasm-azure`. Without such a pack, remove the line. The skills find the guideline files by that first line, not by this line.

No placeholder in angle brackets may remain in the section.

At level 3, create the specs folder (`_specs/`, with a `.gitkeep` when it would otherwise be empty). When the project already has specs or plans in another form, list them for the user and leave them where they are.

## 9. Check the setup

- `node tools/install.mjs plan <project>` reports no `add` or `update` row for the chosen level.
- `CLAUDE.md` § Project settings has a value, or an explicit "not established yet", on every line, and `### Pack values` holds exactly the lines of the installed packs (no heading without a pack).
- `node <project>/.claude/hooks/verify.mjs` was green in this session (level 2 and up); for a port in an empty target it was skipped, as step 7 says, and the report says so.
- The guard answers (level 2 and up). With the project on a protected branch, each of these prints a refusal and exits with code 2:
  `echo '{"tool_name":"Edit","tool_input":{"file_path":"src/x"}}' | node <project>/.claude/hooks/guard.mjs`
  `echo '{"tool_name":"Bash","tool_input":{"command":"git commit -m x"}}' | node <project>/.claude/hooks/guard.mjs`
  On a feature branch the second prints a JSON decision `ask` and exits with code 0; with the environment variable `ZYGGY_JOB` set it prints nothing. When the owner granted `commit` in `ownerGrants`, it prints nothing attended too (no prompt), and still exits with code 2 on a protected branch.
  For a port, an edit of a file in the original, on any branch, prints the read-only refusal and exits with code 2:
  `echo '{"tool_name":"Edit","tool_input":{"file_path":"<original>/x"}}' | node <project>/.claude/hooks/guard.mjs`
- The project's own hooks and permission entries are still in `.claude/settings.json`.
- Mermaid diagrams can be read where the user reviews specs: the editor's Markdown preview or the repository host. If not, say so.

## 10. Report and hand back

Tell the user:

- what was installed at which level, which packs, what was kept and why, and what you wrote yourself (`CLAUDE.md`, `.claude/spec-driven.json`, `.gitignore`);
- who owns each concern now;
- the Verification Commands and their result today, and what is not established yet. When there is no integration test level or no working code, slice 1 of the first spec is the walking skeleton;
- anything in the existing instructions that awaits their decision;
- how to review it: the diff in the project folder. Nothing was committed;
- how to undo it: `node tools/install.mjs remove <project>` from this folder removes the kit's files, pack files included, and its settings entries, and leaves `CLAUDE.md`, `.claude/spec-driven.json`, `.gitignore` and the specs folder for the user to delete; `apply <project> --packs none` takes only the packs away;
- the next step: start Claude Code in the project folder, where the guards load with the new session, and run `/new-feature <name and a sentence of context>` on one feature first. Advise making the approved spec the first commit on the feature branch.
- **For a port, the next step** instead: the owner's first commit of what setup wrote (an empty target has no commit, so no branch can be made from it). Its branch is still unborn, so the guard has no branch to judge: this first commit, the set-up commit of an empty project, passes on the protected branch, as intended (put to the owner attended, passed in a job), and Claude makes it only when the owner asks; for the same reason edits pass on the unborn branch too; from then on a commit or a push on the protected branch is refused. Then `run-reference` in a new session in the project folder, after the owner's first commit: the port's first phase makes the original run before it is analysed.
