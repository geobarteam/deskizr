# Handover: let the owner grant Claude standing permission to commit and merge (porting pack and guard)

From the Deskizr port (TicketDesk 2.5 to .NET 10), kit 3.15.0, level 2, packs `porting`, `porting-dotnet`, `dotnet-shared`, `azure-deploy`, `blazor-wasm-azure`, `dotnet-scaffold`. Found 2026-12-09, at the end of phase 3 (roadmap decided for P-000), before the first item.

**Goal:** a kit change that this project picks up with `/setup` from the kit folder, after which Claude can commit, push the working branch and merge it into `main` through a pull request, when the owner has said so once, without the owner pushing by hand. The guard keeps every protection it has today for a project whose owner has not said so.

## 1. What happened

1. The reference run, the analysis and the roadmap were done on `port/reference-run` (BR-11). The owner then asked Claude to commit, and to merge that branch into `main` so that P-000's branch, cut "from the up-to-date base", has the port's artefacts.
2. The owner said: *"I propose to allow you to commit and merge when necessary."* That is a standing permission. Nothing in the kit can record it.
3. Claude ran `git checkout main && git merge --ff-only port/reference-run && git push origin main port/reference-run`. The guard blocked the whole command: `"main" is a protected branch and is never pushed to by Claude; it changes through a pull request.` (`.claude/hooks/guard.mjs:390-391`).
4. A pull request was then impossible: **the remote has no `main` at all.** The only remote branch is `port/reference-run`, and it is also the remote's default branch (`git ls-remote --symref origin HEAD` gives `ref: refs/heads/port/reference-run`). The owner's set-up pushed the working branch, never `main`. The local `main` (`ffb0c60`, the kit set-up commit) is an ancestor of `port/reference-run`.
5. Claude stopped and asked the owner to run `git push origin main`, change the default branch on GitHub, and run `git remote set-head origin -a` by hand.

## 2. The gaps in the kit

| # | Gap | Where |
|---|---|---|
| G-1 | **No standing permission.** BR-11 says Claude commits "only on request … in the session or in the text of the job". Every commit and push of an attended session is put to the owner (`judgeGitCommand` returns `ask`, `guard.mjs:399-404`), even after the owner has said once that Claude may commit. The permission cannot be recorded in `.claude/spec-driven.json`, and no rule says that a standing request counts. | `.claude/rules/porting.md` BR-11; `guard.mjs:393-404` |
| G-2 | **No merge step for Claude.** Phase 6 says "the owner … merges". No phase merges `port/reference-run` into `main` after the roadmap. Yet BR-11 cuts every item's branch "from the up-to-date base", so P-000 starts from a `main` that has no `_port/` (13 commits behind here). No skill opens or merges a pull request, so the guard's own message ("it changes through a pull request") points to a path the kit never takes. | `porting.md` phases 3, 4 and 6, BR-11; `port-item` |
| G-3 | **No check that the remote has the protected base branch and that it is the default.** The set-up does not check that the remote has `main` or that `main` is its default branch. BR-22 needs exactly that at the close (`git ls-remote --symref origin HEAD` must name the protected base branch). The gap is found only at the close, or, as here, at the first merge. | `/setup`; `porting.md` BR-22 |
| G-4 | **The base branch cannot be created on the remote.** Creating the protected branch on the remote is refused like any push to it. The unborn-branch exception of BR-11 covers only the first *commit*. A project whose remote never received `main` cannot get it there without the owner's hand, and then has no base for a pull request. | `guard.mjs:390-391`; BR-11 |
| G-5 | **`gh pr merge` is not judged at all.** The guard judges `git commit` and `git push` only. `gh pr merge` (and `gh pr create`) pass silently whatever the owner said. Today the kit is strict about `git push` to `main` and blind to the command that actually changes `main` on the host. | `guard.mjs:367-405` |

## 3. What is asked of the kit

Proposed. The kit's maintainer decides each point and may change it.

### R-1: A recorded standing permission (G-1)

- A key in `.claude/spec-driven.json`, written only by `/setup` on the owner's answer or by the owner by hand, never by Claude: `"ownerGrants": { "commit": true, "push": true, "mergeByPullRequest": true }` (default: all `false`, today's behaviour).
- With `commit` granted, `judgeGitCommand` passes `git commit` on a non-protected branch instead of asking. With `push` granted, it passes `git push` of a non-protected branch. Never a force-push, a delete, or a push or commit on a protected branch: those stay blocked whatever is granted.
- BR-11 and the `spec-driven` rule's § Commit and push say that a grant in `spec-driven.json` is the owner's standing request. It is read from the file, never from the conversation, and never from Claude's memory.
- The guard refuses an edit of `ownerGrants` by Claude, as it already refuses other files in some places.

### R-2: Merge through a pull request, by Claude when granted (G-2, G-5)

- A procedure (a small skill `merge-branch`, or a step of `port-item` and of `plan-roadmap`):
  1. Check that the branch is pushed and the base exists on the remote (see R-3).
  2. `gh pr create --base <protected base> --head <branch>` with the commit attribution.
  3. Wait for the required checks.
  4. `gh pr merge --merge` (no squash: the port's history keeps its commits; the maintainer may prefer otherwise).
  5. Switch to the base and `git pull --ff-only`.
- Where the porting rule uses it:
  - after phase 3, `port/reference-run` into `main`, before the first item, so that P-000 branches from a base with `_port/`;
  - in phase 6, each item's branch after `accepted`. With `mergeByPullRequest` granted, Claude merges when the owner accepts. Without it, the owner merges, as today.
- The guard judges `gh pr merge`:
  - **pass** with `mergeByPullRequest` granted and the PR's base the protected base branch;
  - **ask** without the grant;
  - **block** with `--admin`, which bypasses the checks.

  `gh pr create` passes when `push` is granted.

### R-3: The remote's base branch at set-up (G-3, G-4)

- `/setup`, and `port.mjs check` when a remote exists, read `git ls-remote --symref origin HEAD` and `git ls-remote --heads origin <base>`. When the base is missing on the remote, or the default branch is not the base, they say so with the owner's two steps (`git push origin <base>`; change the default branch on the host, then `git remote set-head origin -a`). `check` reports it as a line, not as red, until the close, where BR-22 needs it.
- Optionally, one guard exception like the unborn first commit: `git push <remote> <base>` passes, put to the owner, **only when the remote has no branch of that name**. It creates the branch and never changes it. With this exception the bootstrap in § 1 step 4 needs no shell outside Claude.

## 4. Acceptance

- [ ] With no `ownerGrants`, every guard verdict of today is unchanged (existing guard tests green).
- [ ] With `commit` and `push` granted, `git commit` and `git push origin port/x` on `port/x` pass without a question. `git push origin main`, `git push -f`, and a commit on `main` are still blocked.
- [ ] With `mergeByPullRequest` granted, `gh pr merge 12 --merge` passes. Without the grant it asks. `gh pr merge --admin` is blocked always.
- [ ] Claude's edit of `ownerGrants` in `.claude/spec-driven.json` is refused.
- [ ] `port.mjs check` names a remote without the base branch, or a remote whose default is not the base, in one line each.
- [ ] The porting rule says when `port/reference-run` is merged into the base (after phase 3, before the first item), and who merges an accepted item with and without the grant.
- [ ] Optional R-3 exception: `git push origin main` passes, asked, when `origin` has no `main`, and is blocked once it has one.

## 5. Applying it to Deskizr

After the kit release:

1. `/setup` from the kit folder updates the project. The owner answers yes to the three grants, written into `.claude/spec-driven.json`.
2. `/setup` (or `port.mjs check`) reports that the remote has no `main` and that its default is `port/reference-run`. The owner, or Claude under the R-3 exception, pushes `main` (`ffb0c60`). The owner changes the default branch on GitHub, then runs `git remote set-head origin -a`.
3. Claude opens the PR `port/reference-run` → `main` and merges it (R-2). `main` then holds `_port/` up to `8b4a2e0` (the owner's decisions on DEV-1, DEV-27 and roadmap Q-3).
4. `port.mjs next` names P-000, and `port-item` cuts `port/P-000-…` from the updated `main`.

Until then, the workaround in this project: the owner runs steps 2 and 3 by hand. Claude's memory holds the owner's permission, but the guard (rightly) does not read memory.
