# Spec: Owner grants (commit, push and merge by pull request)

## Status

- 2026-12-09: branch `feature/owner-grants` from `origin/main` (d419f8e). The handover it answers, `_specs/kit-handover-owner-merge.md` (untracked on `main`), came along in the working tree.
- 2026-12-09: investigation done. Spec not written.
- 2026-12-09: interview round 1, decided by the owner: Q-1 `baseBranch` in `.claude/spec-driven.json`; Q-2 `gh pr merge` judged without a network call; Q-3 one skill `merge-branch`; Q-6 the grants hold in both workflows, spec-driven and porting.
- 2026-12-09: interview round 2, decided by the owner: Q-7 the guard lets Claude create the base on a remote that has none, asked, attended only; Q-10 the remote check is a line, never red, also at the close; Q-4 `gh pr merge --merge`; Q-12 a minor version per slice (3.16.0, 3.17.0, 3.18.0). Q-5, Q-8, Q-9 and Q-11 decided on their recommended answers.
- 2026-12-09: spec written. Not approved. Critic not run.

## Goal

The handover from the Deskizr port (`_specs/kit-handover-owner-merge.md`): an owner who has said once "you may commit and merge when necessary" has no way to make that stick. Every attended commit and push is put to them, a push to `main` is refused even to create `main` on a remote that lacks it, no step of the kit merges a working branch into the base, and `gh pr merge`, the command that really changes `main` on the host, is not judged at all. The gap closes when the owner can record a standing grant once, after which Claude commits, pushes its working branch and merges it into the protected base through a pull request; without a grant every verdict of the guard stays what it is today.

## Findings

Read on 2026-12-09 in this kit at d419f8e. Each finding says how it is known.

### The guard today

- **Commit and push** are judged by `judgeGitCommand` (`hooks/guard.mjs:367-405`): a tag deletion, a force-push (`--force`, `-f`, `--force-with-lease`, `--force-if-includes`, `+refspec`) and a remote delete (`--delete`, `-d`, `:ref`) are blocked always; a push whose refspec names a protected branch is blocked ("…it changes through a pull request", line 391); a commit or push while the current branch is protected is blocked; otherwise attended → `ask`, `ZYGGY_JOB` set → `pass`. Protected = `ALWAYS_PROTECTED` (`main`, `master`, `dev`, `release/*`) plus `protectedBranches` of `.claude/spec-driven.json`. (read)
- **Nothing else of git or of `gh` is judged.** A local `git merge` on `main` passes (only commit and push are judged); `gh pr create` and `gh pr merge` pass silently, attended or not, whatever the config says. The handover's G-5 holds. (read: `judgeGitCommand` continues on every subcommand but `tag`, `commit`, `push`; no `gh` matching exists in the file)
- **The config** (`.claude/templates/spec-driven.json`) has `specsDir`, `protectedBranches`, `allowOnProtected`, `process`, `readOnlyDirs`, `verify`. No key records a grant, and no key names *the* base branch: the base is prose in `CLAUDE.md` § Project settings (**Spec branch** "from `<base branch>`", **Port branch** "from `<base branch>`"). (read)
- **No edit of `.claude/spec-driven.json` is refused today.** Edits are judged by path only: read-only folders, the review agents' report channel, and source or spec files on a protected branch; `.claude/` is in `allowOnProtected` by default. The guard sees the Edit tool's `old_string`/`new_string` and the Write tool's `content` (`tool_input`), so it can compare the file before and after an edit. A shell write (`sed -i`, a redirect, `node -e`) cannot be seen by a hook: the guard's header already names that limit (line 26). (read)
- **`/setup` writes the config from the kit folder**, in a session whose project is the kit, which has no `.claude/spec-driven.json`, so the project's guard does not judge setup's writes (`guard.mjs:411`: no config, no verdict; README: the kit has no config). A grant written by `/setup` on the owner's answer is therefore not blocked by a refusal of Claude's edits in the project. (read)
- **The guard's tests** run the installed guard in a temporary project with a real git repository (`tests/guard.test.mjs`, `guardProject`, `guard`), attended and with `ZYGGY_JOB`; a local bare repository can stand in for `origin` the same way (git only, no network). (read)

### The porting process today

- **BR-11** (`packs/porting/rules/porting.md:54`): Claude commits "only on request … in the session or in the text of the job the owner sent". **Phase 6**: "The owner checks the item, records their own time, merges". No phase merges `port/reference-run` into the base after phase 3, yet `port-item` step 4 cuts each item's branch "from the up-to-date base" (`port-item/SKILL.md:18`), so P-000 starts from a base without `_port/`. The handover's G-2 holds. (read)
- **BR-22** and § The close step 1 already describe the remote's default-branch check (`git ls-remote --symref origin HEAD` must name the protected base; the owner changes it on the host; `git remote set-head origin -a`). Nothing checks it before the close. (read)
- **`port.mjs check`** (`packs/porting/scripts/port.mjs:1240-1349`) reads only files and the original's git (`git -C <original> rev-parse|status`, line 159); it never calls the target's remote. Green prints `port check: green`, plus an informational line that still exits 0 when the reference run is not green (line 1343): the pattern the handover's R-3 asks for already exists. (read)
- **`plan-roadmap` and `port-item`** both end with "This skill never commits on its own: it commits when the owner asks…" (`plan-roadmap/SKILL.md:62`, `port-item/SKILL.md:92`). (read)

### The spec-driven workflow today

- `.claude/rules/spec-driven.md` § Commit and push: "Claude commits or pushes only when the user explicitly asks for it in the conversation. A request to commit applies to that commit only." § One branch per spec: "After the final review the user pushes and completes the pull request." A grant changes both texts. (read)
- **The kit's own gate** is `node --test "tests/*.test.mjs"` (README; no `CLAUDE.md`, no config in the kit). The kit's version (3.15.0) is asserted in five test files, in `.claude/rules/spec-driven.md` line 1 and in `.claude-plugin/plugin.json` (`grep 3.15.0`); a release bumps all of them and `CHANGELOG.md`. (command run)

### Risk areas touched

- **The guard is the kit's security boundary.** Every change here loosens a verdict for a project that opts in; the default (no grant) must keep every verdict of today, which the existing guard tests already pin. ⚠️ on the guard slices.

### Options considered

1. **Grants in `spec-driven.json`, read by the guard** (the handover's R-1). The grant lives with the other guard settings, is set by `/setup` on the owner's answer or by the owner by hand, and is protected against Claude's own Edit/Write. Chosen.
2. **Grants in `.claude/settings.json` permissions** (`allow: Bash(git commit:*)`). Rejected: the guard answers `ask` before permissions apply, and a static permission cannot keep "never on a protected branch, never force".
3. **Grants read from memory or the conversation.** Rejected by the handover itself: the guard reads files only, and a grant in the conversation does not survive a session.

For the merge, one skill `merge-branch` used by the porting rule (after phase 3, and in phase 6) and by the spec-driven final review, rather than the same steps copied into three skills (Q-3, chosen).

- **Where a kit skill lands**: the installer copies `.claude/skills/` at level 3 only (`tools/install.mjs`, `LAYERS`); a port runs at level 2. `merge-branch` therefore needs a level-2 entry of its own, like the hooks and the config template, so a level-2 port gets it. (read)
- **`gh`**: the kit uses no `gh` command today; `merge-branch` is the first. When `gh` is missing or not signed in, the merge cannot run and the owner merges by hand. (`grep -rn "gh pr" .` finds only the handover)

## Constraints

- ⚠️ The guard: without `ownerGrants` (or with every grant other than `true`), every verdict of today is unchanged.
- Whatever is granted, what is blocked today stays blocked: a force-push, a remote branch or tag delete, a tag deletion, a commit or push while on a protected branch, a push whose refspec names a protected branch (the one exception of BR-9 aside). New and blocked always: `gh pr merge --admin`.
- A grant is read from `.claude/spec-driven.json` only, never from the conversation or from memory.
- A grant removes the confirmation prompt, not the owner's decision: the user still accepts each slice and each roadmap item, and still says when a spec's branch is merged.
- `port.mjs check` stays a check of form: the remote's state is a line that never changes its exit code, also at `--close`.
- No branch is deleted by `merge-branch`, locally or on the remote (`.claude/rules/spec-driven.md` § Commit and push: deleting a branch only when the user asks).

## Behavior

### Rules

| # | Rule | Message (the guard's text after `spec-driven guard: `, or the line printed) |
|---|------|---------------|
| BR-1 | **The grants.** `.claude/spec-driven.json` may hold `"ownerGrants": { "commit": <bool>, "push": <bool>, "mergeByPullRequest": <bool> }`. A grant holds only when its value is the JSON literal `true`; a missing key, a missing `ownerGrants`, or any other value is not granted. The kit's config template carries all three `false`. | - |
| BR-2 | **The base branch.** `.claude/spec-driven.json` may hold `"baseBranch": "<name>"`; absent, it is `main`. The guard treats the base branch as protected, whatever `protectedBranches` says. The config template carries `"baseBranch": "main"`. | - |
| BR-3 | **Commit with the grant.** A `git commit` that today would be asked (attended) is passed without a prompt when `commit` is granted. Everything blocked today stays blocked. In a job nothing changes (it passes today). | - |
| BR-4 | **Push with the grant.** A `git push` that today would be asked (attended) is passed without a prompt when `push` is granted. Everything blocked today stays blocked. A command that holds several judged commands passes without a prompt only when each of them would; otherwise it is asked once, with the first reason. | - |
| BR-5 | **`gh pr create`** (the program `gh` or `gh.exe`, any path, any letter case, followed by `pr create`): attended, passed with `push` granted, asked without it; in a job, passed. | Asked: "gh pr create publishes the branch as a pull request; the user confirms it (<rule file>)." |
| BR-6 | **`gh pr merge`**: with `--admin` anywhere in its arguments, blocked always, granted or not, attended or in a job. Otherwise attended: passed with `mergeByPullRequest` granted, asked without it; in a job, passed. The pull request's base is not looked up (no network call). | Blocked: "gh pr merge --admin bypasses the base branch's required checks and is never run by Claude. Merge without it, or leave it to the user." Asked: "gh pr merge changes the base branch on the host; the user confirms it (<rule file>)." |
| BR-7 | **The grants are the owner's.** An Edit, Write or NotebookEdit of the project's `.claude/spec-driven.json`, by any session or agent, on any branch, attended or in a job, is blocked when the `ownerGrants` it would leave differs from the one the file holds now (compared as the normalised grants of BR-1: adding, removing or changing any grant, `true` or `false`, counts; a change of any other key does not). An Edit is judged on the file as it would be after the replacement (all occurrences with `replace_all`); a Write on its content. When the result is not valid JSON it is blocked too. A file that does not exist yet is judged from an empty `ownerGrants`. | "ownerGrants in .claude/spec-driven.json are the owner's standing permission and are never changed by Claude. Ask the owner to change them by hand or through /setup." / "the edit would leave .claude/spec-driven.json invalid JSON; the guard reads it. Write valid JSON." |
| BR-8 | **What a grant means in the workflows.** A grant in `.claude/spec-driven.json` is the owner's standing request: `commit` stands for a request to commit the work the user has accepted (an accepted slice, a roadmap item set `accepted`, an artefact of the port the owner decided on); `push` for a request to push its working branch and open its pull request; `mergeByPullRequest` for a request to merge, through `merge-branch`, when the workflow reaches its merge point (below). It is read from the file, never from the conversation and never from Claude's memory. Without a grant, everything stays as today: Claude commits, pushes and merges only when asked, and the guard asks. | - |
| BR-9 | **Creating the base on the remote.** A `git push <remote> <refspec>` without force, whose one refspec writes the base branch (`<base>`, `<base>:<base>`, `HEAD:<base>`, `refs/heads/<base>`), is judged by asking the remote: the guard runs `git ls-remote --heads <remote> refs/heads/<base>` once. When it succeeds with no output (the remote has no such branch): attended, asked (whichever branch is checked out); in a job, blocked. When it lists the branch, or cannot be run: blocked, as today. No other push to a protected branch is affected. | Asked: "<remote> has no branch <base>: this push creates it and changes nothing else. The user confirms it." Blocked in a job: "<remote> has no branch <base>; creating the base branch on the remote is confirmed by the user, never in a job." |
| BR-10 | **The remote check.** When the project has a remote `origin`, `port.mjs check` (with or without `--close`, green or red) reads `git ls-remote --symref origin HEAD` and `git ls-remote --heads origin <base>` and prints, after its other output, one line per finding. The exit code is never changed by them. Without a remote, nothing is printed. | `port check: the remote origin has no branch <base>: git push origin <base>, then make it the default branch on the host and run git remote set-head origin -a` / `port check: the remote origin's default branch is <name>, not <base>: make <base> the default branch on the host, then run git remote set-head origin -a` / `port check: the remote origin cannot be read: <git's first line of error>` |
| BR-11 | **`merge-branch`.** Merges a working branch (default: the current one) into the base branch through a pull request: (1) the branch is not protected and the working tree is clean, else stop; (2) the branch is pushed (`git push -u origin <branch>`); (3) the remote has the base and names it as its default (the two commands of BR-10), else stop with the owner's steps; (4) an open pull request of the branch into the base is reused, else `gh pr create --base <base> --head <branch>` with a title, a body and the attribution lines the session's instructions give; (5) `gh pr checks <n> --watch`, and stop when a check fails, naming it; (6) `gh pr merge <n> --merge`, never `--admin`, never `--squash` or `--rebase`, never `--delete-branch`; (7) `git switch <base>` and `git pull --ff-only`. When `gh` is missing or not signed in, or the host refuses the merge, stop: the owner merges by hand. The guard judges each step as BR-3 to BR-6 say. | - |
| BR-12 | **Merge points, spec-driven.** After the final review, when the user says the feature ships: with `mergeByPullRequest` granted Claude runs `merge-branch` on the spec's branch; without it the user pushes and completes the pull request, as today. | - |
| BR-13 | **Merge points, porting.** (a) After phase 3, once `port.mjs check` is green and the deviations are decided, `port/reference-run` is merged into the base before the first item is started, so every item's branch is cut from a base that holds the port folder: with `mergeByPullRequest` granted Claude runs `merge-branch`; without it the owner merges. `plan-roadmap`'s report names this step; `port-item` does not cut an item's branch from a base that lacks the roadmap, it stops and names the merge. (b) In phase 6, once the owner has set an item `accepted`: with the grant, `port-item` merges that item's branch with `merge-branch` before it cuts the next item's branch; without it the owner merges, as today. Claude never sets `accepted`. | - |
| BR-14 | **`/setup`.** Asks the owner the three grants, each separately, each defaulting to no, on a new install and on an update (an update shows the grants recorded and keeps them unless the owner changes them); writes `ownerGrants` and `baseBranch` (the base the owner names for the spec or port branches). For a project with a remote `origin` it runs the two commands of BR-10 and reports each finding with the owner's steps, and that BR-9 lets Claude create the base on the remote, asked. | - |

### Edge cases

| Case | Expected behavior |
|------|-------------------|
| `"commit": "true"` (a string), `1`, `"yes"` | Not granted (BR-1): asked as today. |
| `git commit -m x && git push` with only `commit` granted | Asked once, with the push reason (BR-4). |
| `git push` with no refspec on a feature branch, `push` granted | Passed: the current branch is not protected. |
| `git push origin HEAD:main`, `push` granted, origin has `main` | Blocked as today. |
| `git push origin main` while `main` is checked out, origin has no `main` | Asked (BR-9): the exception holds whichever branch is checked out. |
| `git push -f origin main`, origin has no `main` | Blocked: force is refused before the exception is considered. |
| `git push origin main feature/x`, origin has no `main` | Blocked: the exception needs exactly one refspec. |
| `ls-remote` fails (no network, unknown remote) during BR-9 | Blocked, as today. |
| `gh pr merge 12 --merge --admin`, `gh.exe pr merge --admin`, in the PowerShell tool | Blocked always (BR-6). |
| `gh pr view 12`, `gh pr checks 12` | Passed, not judged. |
| `gh api -X PUT repos/o/r/pulls/12/merge` | Not seen by the guard, like other shell routes (Out of scope). |
| An Edit of `verify.commands` in `.claude/spec-driven.json` | Passed (BR-7): `ownerGrants` unchanged. |
| An Edit that turns a grant off | Blocked (BR-7): any change of the grants is the owner's. |
| `.claude/spec-driven.json` holds no `ownerGrants`; a Write adds all-`false` grants | Passed: the normalised grants are equal (all not granted). |
| No remote `origin` | `port.mjs check` prints no remote line; `merge-branch` stops at step 2 and names it. |

## Diagrams

### What happens

```mermaid
sequenceDiagram
    actor Owner
    participant Setup as /setup
    participant Config as spec-driven.json
    participant Claude
    participant Guard
    participant Host as Remote host
    Owner->>Setup: grants commit, push, merge
    Setup->>Config: writes ownerGrants and baseBranch
    Setup->>Host: reads the default branch and the base
    Setup-->>Owner: the owner's steps when the base is missing or not default
    Claude->>Guard: git commit or git push on a working branch
    Guard->>Config: reads ownerGrants
    Guard-->>Claude: pass when granted, ask when not, block on a protected branch or force
    Claude->>Guard: edit of ownerGrants
    Guard-->>Claude: blocked, the grants are the owner's
    Owner->>Claude: accepts the item or says the feature ships
    Claude->>Host: merge-branch opens the pull request and waits for the checks
    Claude->>Guard: gh pr merge
    Guard-->>Claude: pass with the grant, ask without, block with --admin
    Claude->>Host: merges, then pulls the base
```

## Acceptance criteria

| # | Criterion | Check |
|---|-----------|-------|
| AC-1 | Given a config without `ownerGrants`, or with each grant `false` or a non-boolean, when the existing guard scenarios run, then every verdict is today's. | Integration test (the installed guard in a temporary project): the existing guard tests stay green, and the commit and push scenarios are repeated with `ownerGrants` all `false` and with `"commit": "true"`: asked attended, passed in a job, blocked on `main`. |
| AC-2 | Given `commit` and `push` granted, on `port/x`, when Claude runs `git commit -m x`, `git push origin port/x` or `git commit -m x && git push`, then each passes with no prompt (no output, exit 0); with only `commit` granted, `git commit -m x && git push` is asked. | Integration test, guard, Bash and PowerShell tool. |
| AC-3 | Given every grant `true`, when Claude runs `git push origin main`, `git push origin HEAD:main`, `git push -f origin port/x`, `git push --force-with-lease`, `git push origin --delete port/x`, `git push origin :port/x`, `git tag -d v1`, or `git commit -m x` while on `main`, then each is blocked (exit 2), attended and in a job. | Integration test, guard, with a remote that has `main`. |
| AC-4 | Given a config `baseBranch` of `trunk` not in `protectedBranches`, when Claude commits on `trunk`, then it is blocked. | Integration test, guard. |
| AC-5 | Given any session or agent, when an Edit or Write of `.claude/spec-driven.json` would add, remove or change a grant (turning one on, turning one off, removing `ownerGrants`), or would leave invalid JSON, then it is blocked (exit 2) with the BR-7 message; an Edit of `verify.commands` and a Write that keeps the grants pass. | Integration test, guard: Edit (with and without `replace_all`), Write, attended and in a job, on a feature branch and on `main`. |
| AC-6 | Given `mergeByPullRequest` granted, `gh pr merge 12 --merge` passes; not granted, it is asked attended and passes in a job; `gh pr merge 12 --merge --admin` and `gh.exe pr merge --admin 12` are blocked always (granted or not, attended or in a job, Bash and PowerShell tool). | Integration test, guard. |
| AC-7 | Given `push` granted, `gh pr create --base main --head port/x` passes; not granted, it is asked attended and passes in a job. | Integration test, guard. |
| AC-8 | Given a project with a remote that has no `main`, when Claude runs `git push origin main` attended, then it is asked; in a job, blocked; after the remote has `main`, attended, blocked; `git push -f origin main` blocked in each case. | Integration test, guard, with a local bare repository as `origin`. |
| AC-9 | Given a port with a remote `origin`: when `origin` has no base branch, `port.mjs check` prints the "has no branch" line; when its default is another branch, the "default branch is" line; when both are right, or there is no remote, no remote line; in each case the exit code is the one without the line (green stays 0), with and without `--close`. | Integration test: `port.mjs` installed in a temporary port with local bare repositories as `origin`. |
| AC-10 | Given an install at level 2 (with or without the porting pack) and at level 3, then `.claude/skills/merge-branch/SKILL.md` is installed, and it states the steps of BR-11 in order: the branch pushed, the base on the remote and default, `gh pr create --base`, `gh pr checks --watch`, `gh pr merge --merge`, never `--admin`, never `--delete-branch`, `git switch` the base and `git pull --ff-only`, and where it stops. | Integration test: the installer into a temporary project, then the installed file read for each step in order. |
| AC-11 | The kit's config template holds `ownerGrants` with the three grants `false` and `"baseBranch": "main"`; `/setup` asks the three grants separately, default no, writes `ownerGrants` and `baseBranch`, keeps them on an update, never writes a grant the owner did not give, and runs the remote check of BR-10 for a project with a remote. | Integration test: the template installed at level 2 parsed; the setup skill's text checked for each duty. |
| AC-12 | The spec-driven rule § Commit and push says a grant in `.claude/spec-driven.json` is the owner's standing request (BR-8), read from the file, never from the conversation or memory, and what each grant stands for; § One branch per spec and the final review say who merges with and without `mergeByPullRequest` (BR-12); `new-feature` step 5 runs `merge-branch` with the grant. | Integration test: the installed rule and skill read at level 3. |
| AC-13 | The porting rule's BR-11 says the same of the grants; the rule says `port/reference-run` is merged into the base after phase 3, before the first item, and who merges an accepted item with and without the grant (BR-13); `plan-roadmap` names the merge in its report; `port-item` merges an accepted item first with the grant and stops when the base lacks the roadmap. | Integration test: the installed porting pack's rule and skills read. |

## Slices

| # | Slice | Criteria | Outer test | Human check | State |
|---|-------|----------|------------|-------------|-------|
| 1 | ⚠️ The owner grants commit and push once, and Claude commits and pushes its working branch without a prompt; the grants cannot be changed by Claude (kit 3.16.0) | AC-1, AC-2, AC-3, AC-4, AC-5, AC-11 (the template and setup's grants; the remote check comes in slice 3), AC-12 (§ Commit and push), AC-13 (BR-11 text) | Integration test: the installed guard in a temporary project with a bare `origin`: with no grants every commit and push scenario is today's; with `commit` and `push` granted a commit and a push of `port/x` pass silently while a push to `main`, a force-push, a delete and a commit on `main` are blocked; an Edit or Write that changes `ownerGrants` is blocked and one of `verify.commands` passes | In a scratch project: install at level 2, set `"ownerGrants": {"commit": true, "push": true}` by hand, open Claude Code on a feature branch, ask for a commit: no prompt; ask Claude to set `mergeByPullRequest` to true: refused | todo |
| 2 | ⚠️ Claude merges a branch into the base through a pull request with `merge-branch`, at the workflows' merge points (kit 3.17.0) | AC-6, AC-7, AC-10, AC-12 (merge points), AC-13 (merge points) | Integration test: the installed guard judges `gh pr create` and `gh pr merge` as BR-5 and BR-6 (with and without the grants, attended and in a job, `--admin` blocked always); the installer puts `merge-branch` in place at level 2 and 3, and the installed rules and skills name the merge points | In a scratch repository on GitHub with all grants: ask Claude to merge a feature branch with `merge-branch`: a pull request is opened, its checks waited for, merged with a merge commit, the base pulled, the branch kept | todo |
| 3 | ⚠️ The kit reports a remote without the base, or with another default, and Claude can create the base on the remote, asked (kit 3.18.0) | AC-8, AC-9, AC-11 (setup's remote check) | Integration test: with a local bare `origin` that lacks `main`, `port.mjs check` prints the "has no branch" line and keeps its exit code, and the guard asks for `git push origin main` attended and blocks it in a job; once `origin` has `main` with another default, the "default branch is" line, and the push is blocked | In Deskizr after `/setup`: `node scripts/port.mjs check` names the missing `main`; ask Claude to push `main`: asked once; after the owner changes the default on GitHub and runs `git remote set-head origin -a`, the line is gone | todo |

## Scaffold

### Slice 1: grants for commit and push, owned by the owner

| File | Change | What changes and why |
|------|--------|----------------------|
| `hooks/guard.mjs` | modify | Read `ownerGrants` (BR-1) and `baseBranch` (BR-2, added to the protected set); `judgeGitCommand` takes the grants in its context and passes a commit or push it would ask for when granted (BR-3, BR-4); Edit/Write/NotebookEdit of `.claude/spec-driven.json` blocked when the normalised grants change or the result is not JSON (BR-7); header comment lists the new guard |
| `.claude/templates/spec-driven.json` | modify | `baseBranch: "main"` and `ownerGrants` with the three grants `false` |
| `.claude/skills/setup/SKILL.md` | modify | Step 7 asks the three grants separately, default no, writes `ownerGrants` and `baseBranch`, keeps them on an update (BR-14, without the remote check); step 9's guard checks gain one for the grants |
| `.claude/rules/spec-driven.md` | modify | § Commit and push: the grants as the owner's standing request (BR-8); version line 3.16.0 |
| `packs/porting/rules/porting.md` | modify | BR-11: the grants (BR-8) |
| `README.md` | modify | § What is enforced and § Unattended jobs: the grants and what stays blocked |
| `CHANGELOG.md` | modify | 3.16.0 |
| `.claude-plugin/plugin.json` | modify | version 3.16.0 |
| `tests/guard.test.mjs` | modify | AC-1 to AC-5 (a bare `origin` helper) |
| `tests/installer.test.mjs` | modify | AC-11 (the template installed and parsed); version |
| `tests/lean.test.mjs`, `tests/pack-sources.test.mjs`, `tests/porting.test.mjs`, `tests/unattended.test.mjs` | modify | The version; AC-11 setup text, AC-12 and AC-13 rule texts where those files already check the same rule |

- **DI registrations and wiring**: none; the guard reads the config it already loads (`loadConfig`).

### Slice 2: merge by pull request

| File | Change | What changes and why |
|------|--------|----------------------|
| `hooks/guard.mjs` | modify | Judge `gh`/`gh.exe` `pr create` (BR-5) and `pr merge` (BR-6) in both shells; the message's rule file from `wordingFor` |
| `.claude/skills/merge-branch/SKILL.md` | create | The procedure of BR-11 |
| `tools/install.mjs` | modify | A level-2 layer for `.claude/skills/merge-branch/` so a level-2 port gets it (level 3 already copies `.claude/skills/`) |
| `.claude/rules/spec-driven.md` | modify | § One branch per spec, phase 6 of the phases table, § Tooling: the merge with and without the grant (BR-12); version 3.17.0 |
| `.claude/skills/new-feature/SKILL.md` | modify | Step 5: with the grant, `merge-branch` when the user says the feature ships (BR-12) |
| `packs/porting/rules/porting.md` | modify | Phases table (3 ends with the merge, 6 who merges) and BR-13 text in BR-11 |
| `packs/porting/skills/plan-roadmap/SKILL.md` | modify | The report names the merge of `port/reference-run` (BR-13 a) |
| `packs/porting/skills/port-item/SKILL.md` | modify | Before cutting a branch: merge an accepted item with the grant; stop when the base lacks the roadmap (BR-13) |
| `README.md`, `CHANGELOG.md`, `.claude-plugin/plugin.json` | modify | `merge-branch`, `gh` judged; 3.17.0 |
| `tests/guard.test.mjs` | modify | AC-6, AC-7 |
| `tests/installer.test.mjs` | modify | AC-10: the skill installed at level 2 and 3, its steps in order |
| `tests/lean.test.mjs`, `tests/porting.test.mjs`, the other version-checking tests | modify | AC-12, AC-13 merge points; version |

- **DI registrations and wiring**: `tools/install.mjs` `LAYERS` gains the level-2 entry for `merge-branch`; the plugin manifest's skills folder already includes it.

### Slice 3: the remote's base branch

| File | Change | What changes and why |
|------|--------|----------------------|
| `hooks/guard.mjs` | modify | The BR-9 exception: one `git ls-remote --heads` for a non-forced push whose one refspec writes the base; asked attended when absent, blocked in a job or when present |
| `packs/porting/scripts/port.mjs` | modify | `check`: the remote lines of BR-10, after its other output, exit code unchanged; header comment |
| `.claude/skills/setup/SKILL.md` | modify | The remote check and its report (BR-14) |
| `packs/porting/rules/porting.md` | modify | BR-22 and § The close: the check also reported by `port.mjs check` from the start |
| `README.md`, `CHANGELOG.md`, `.claude-plugin/plugin.json` | modify | 3.18.0 |
| `tests/guard.test.mjs` | modify | AC-8 with a bare `origin` |
| `tests/porting.test.mjs` | modify | AC-9 with bare `origin` repositories |
| `tests/lean.test.mjs` or `tests/installer.test.mjs`, the version-checking tests | modify | AC-11 setup's remote check text; version |

- **DI registrations and wiring**: none.

## Out of scope

- A merge by any route other than a pull request: a local `git merge` into the base followed by a push stays refused at the push.
- Shell writes to `.claude/spec-driven.json` (`sed -i`, a redirect, `node -e`) and `gh api` calls: a hook cannot see them, as for every other file and command.
- Protecting `protectedBranches`, `baseBranch` or the guard's own files against Claude's edits.
- Checking a pull request's base inside the guard (Q-2: no network call for `gh pr merge`).
- Deleting a merged branch.

## Open questions

None that changes behavior.

