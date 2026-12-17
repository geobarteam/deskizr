# Spec: Dev branch flow

## Status

- 2026-12-11: branch `feature/dev-branch-flow` from `origin/main`.
- 2026-12-11: investigation done; spec written in an unattended job (01M9JMPWYEZDD6H2KTW4D8TH38). The owner's decision of 2026-12-11 in the job's text stands for the approval (rules § Commit and push: in a job, the job's instructions stand for the user's request). Kept short, as the job asked.
- 2026-12-11: slice 1 built test first: the 40 tests of `tests/dev-branch-flow.test.mjs` run before the change, 25 red (AC-1, AC-2, AC-4, AC-5); the AC-3 tests pin behaviour kept as it was and were green before and after. Full suite `node --test "tests/*.test.mjs"`: 1579 pass, 0 fail, 2 skipped. Kit 3.29.0. Not yet accepted by the owner; spec-reviewer not run (the job asked for a short process).

## Goal

The owner's decision of 2026-12-11: Zyggy works on a `dev` branch; feature branches are optional and are merged into `dev` by the agent without a pull request; `dev` goes to the main line by a pull request, which Zyggy opens; releases come from the main line. Until 3.28.1 the guard refused every commit and push on `dev` (`dev` was always protected), so a job could not commit on `dev` or merge into it.

## Findings

- **What exists today**: `hooks/guard.mjs` refuses `git commit` and `git push` on `main`, `master`, `dev`, `release/*`, the project's `protectedBranches` and `baseBranch` (main when absent), attended or not, and a push that names one of them; a force-push and a tag deletion always. Edits are refused only on the project's `protectedBranches`. `git merge`, `git branch`, `git reset`, `git rebase` are not judged outside the review agents (read in the code).
- **Settings**: the settings fragment the installer merges holds only the guard's hooks, no `permissions.ask`; an earlier kit's `ask` entries for commit and push are removed by the installer (`tools/install.mjs`). The only prompt on `git commit` is the guard's own `ask`, in attended sessions; a job (`ZYGGY_JOB`) is not asked.
- **Risk areas touched**: ⚠️ the guard (branch protection).

## Behavior

### Rules

| # | Rule |
|---|------|
| BR-1 | The **working branch** is `workingBranch` in `.claude/spec-driven.json`, `dev` when absent. On it `git commit`, `git push` (no force), and from any branch a push that names it, pass without a prompt, attended or in a job. A merge into it was never judged and stays allowed. |
| BR-2 | On the working branch the guard still refuses: a force-push and a deletion (as on any branch), and the rewriting of its history: `git commit --amend`, `git rebase` (but `--abort`, `--quit`), `git reset` with a mode (`--hard`, `--soft`, `--mixed`, `--keep`, `--merge`) or a revision (`HEAD~1`, `ORIG_HEAD`, a hash, `origin/...`), `git filter-branch`, `git filter-repo`. From any branch: `git branch -d/-D/--delete/-m/-M/--move/-f/--force` naming the working branch, `git switch -C`/`--force-create` and `git checkout -B` of it. |
| BR-3 | The main line stays protected as before: `main`, `master`, `release/*`, the project's `protectedBranches` and `baseBranch` (main when absent): no commit, no push, no push naming it. A pull request from `dev` (e.g. `gh pr create`) is not judged by the guard. |
| BR-4 | The working branch is not a working branch, and stays protected as before 3.29.0, when it is the `baseBranch`, when it is in the project's own `protectedBranches`, or when no main line exists (the `baseBranch`, `main` or `master`, as a local branch or on `origin`): then the project's main line is `dev` itself. The refusal names the reason. |
| BR-5 | The kit's texts describe one flow: `dev` is the working branch, created from the up-to-date main line when it does not exist; feature branches are optional, carry a title (never only a job id) and are merged into `dev` by Claude without a pull request; `dev` reaches the main line only through a pull request, which Claude may open; releases come from the main line. |

## Acceptance criteria

| AC | Criterion | Check |
|----|-----------|-------|
| AC-1 | BR-1: on `dev` (main exists) commit, push, `push origin dev`, and from a feature branch `push origin feature/x:dev` pass silently, attended and in a job | `tests/dev-branch-flow.test.mjs` |
| AC-2 | BR-2: on `dev` force-push, `push --delete dev`, `push origin :dev`, amend, rebase, reset to a revision, filter-branch, branch -D/-m dev, switch -C dev are refused; plain `git reset file` passes | same |
| AC-3 | BR-3: on `main`, `master`, `release/1.0` commit and push are refused; `push origin dev:main` from `dev` refused | same |
| AC-4 | BR-4: `dev` stays refused when `baseBranch` is `dev`, when `protectedBranches` lists `dev`, or when no main line exists; `workingBranch: "develop"` moves the flow to `develop` and leaves `dev` protected as before | same |
| AC-5 | BR-5: the rules, setup, new-feature, bugfix, the project-settings template, porting BR-11 and the README say the flow | same |

## Diagrams

```mermaid
flowchart LR
  main -- "created from, when missing" --> dev
  feat["feature/<title> (optional)"] -- "merge by Claude, no PR" --> dev
  dev -- "pull request (Claude opens it)" --> main
  main -- release --> tag
```

## Slices

| # | Slice | Outer test | Human check | State |
|---|-------|-----------|-------------|-------|
| 1 | A job works on `dev` and merges into it; the main line stays protected (3.29.0) | `tests/dev-branch-flow.test.mjs` | Try-it in a project: commit on `dev` in a job | built |

## Scaffold

### Slice 1

| File | Change | Why |
|------|--------|-----|
| `hooks/guard.mjs` | modify: working branch (BR-1, BR-2, BR-4), `dev` out of the always-protected list | BR-1 to BR-4 |
| `tests/dev-branch-flow.test.mjs` | create | AC-1 to AC-5 |
| `tests/guard.test.mjs`, `tests/lean.test.mjs` | modify: `dev` leaves the AC-J3 always-protected cases; the pins of the guard and its tests move | BR-1 |
| `.claude/rules/spec-driven.md`, `.claude/skills/setup/SKILL.md`, `.claude/skills/new-feature/SKILL.md`, `.claude/skills/bugfix/SKILL.md`, `.claude/templates/project-settings.md`, `.claude/templates/spec-driven.json`, `packs/porting/rules/porting.md`, `README.md` | modify: the flow | BR-5 |
| `CHANGELOG.md`, `.claude-plugin/plugin.json`, version pins in tests | 3.29.0 | release |
| Wiring | none: the guard reads `workingBranch` from the config it already loads | |
