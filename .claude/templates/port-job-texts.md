# Job texts for an item's chain of steps

The four job texts of one roadmap item run in steps (BR-41 of `.claude/rules/porting.md`), for a job runner that sends each step as its own job, one after the other: the next job only when the step before it ended green and, when commits are asked or granted, committed. Replace `<id>` with the item's id and `<branch>` with its branch. Every text holds the same habits, so a job that reads only its own text keeps them:

- one shell command per call, no chains (`&&`, `;`, `|`), no `$` or `~` in a command; in a worktree job, stay on the worktree's branch (BR-39);
- a progress line at least every 10 minutes, and before every command expected to take longer;
- every gate and the mutation check in the background with a long limit, never in the foreground, which the Bash tool cuts at 10 minutes;
- a commit after each step, with its work, its note and `.claude/gates.json`, when commits are asked or granted (this text asks for it: keep the sentence, or delete it when the owner wants no commits);
- the final answer writes the step's record out in full and ends with what `node scripts/port.mjs step <id>` prints.

## 1. build

Run `/port-item <id> --step build` on `<branch>`. First `node scripts/port.mjs step <id> build`. Build the item up to the item gate green: the reference gate, the parity tests seen red on the port, the code, the item gate, the note's Reference gate, Seen red on the port and Item gate lines. Print a progress line at least every 10 minutes; start every gate in the background with a long limit. Commit the step's work, its note and `.claude/gates.json` (the gate record) after the step. Stop after the step.

## 2. evidence

Run `/port-item <id> --step evidence` on `<branch>`. First `node scripts/port.mjs step <id> evidence`: when it refuses, stop and name the missing line. Run the mutation check (with `--reuse`) and the feature gate, each in the background with a long limit; complete the note, its Mutation line and its Feature gate line; set the item `ported`. Print a progress line at least every 10 minutes. Commit the step's work, its note and `.claude/gates.json` (the gate record) after the step. Stop after the step.

## 3. walk

Run `/port-item <id> --step walk` on `<branch>`, in a session that lists the browser tools the Project settings' Browser tool line names, each allowed by name. First `node scripts/port.mjs step <id> walk`: when it refuses, stop and name the missing line. Start the parity reviewer in the foreground with the item id only; its gates run in the background with a long limit. Write its Verdict and Walk-through lines, and copy its walk record from its report into the note's `## Review` (the table `| Flow | Original | Port | Equivalent |`, one row per flow); set the item `reviewed` on PARITY. Print a progress line at least every 10 minutes. Commit the step's work, its note and `.claude/gates.json` (the gate record) after the step. Stop after the step.

## 4. verify

Run `/port-item <id> --step verify` on `<branch>`, in a session that built none of the item. First `node scripts/port.mjs step <id> verify`: when it refuses, stop and name the missing line. Check the proof lines independently: the mutation check with `--verify` against the committed evidence, the feature gate, `node scripts/port.mjs check`, each in the background with a long limit. When all are green, write the Review line `- **Verified**: green, <YYYY-MM-DD>, <what ran>`; otherwise name what is red and the step that repairs it. Print a progress line at least every 10 minutes. Commit the step's work, its note and `.claude/gates.json` (the gate record) after the step. Stop after the step: the owner accepts the item.
