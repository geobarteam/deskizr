# Reference run: <application name>

What the original needs to be built, to start and to be used, read from its code at the recorded commit, and how it is made to run from its disposable copy. Every need has an id and a source path, in backticks, relative to the original's folder. Ids never change once written. A bare `Q-5` is one of this artefact's Questions; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `roadmap Q-3`, never put in backticks. No secret is written here: a need says that something is needed and where it stands, never its content.

## Reference

- **Path**: `<the original's folder>`
- **Commit**: `<the full commit>`
- **Reference run folder**: `<the disposable copy's folder>`
- **Date read**: <YYYY-MM-DD>
- **Parity data**: <the data set the parity tests use and what seeds it, or: none>

## Needs

Kind is Build, Data, Configuration, Licence, Machine, External service or Install step. Supplied by is Claude or owner. For the owner, Where is the place where the supplied thing stands: an absolute path in backticks, outside this project and outside the original. For Claude, Where says what makes it available. State is provided, stubbed (a stand-in takes its place), scripted (its script exists under `_port/reference/`, named in backticks in Where, and has not run yet), waiting, or left out (with the id of the answered question that says so in Where, a question of this reference run, written without backticks: Where holds the id as plain text, as in `Q-1` or `reference run Q-1` without their backticks, which here only show the form, since a text in backticks is code, not an id; a question of another artefact, `inventory Q-1` or `roadmap Q-1`, does not count). A need the original itself leaves switched off (a telemetry key it ships empty) is provided, supplied by Claude, with Where beginning: off in the original.

| # | Need | Kind | Source | Supplied by | Where | State |
|---|---|---|---|---|---|---|
| N-1 | <what the original needs> | <the kind> | `<path>` | <Claude or owner> | <the place, or what makes it available> | <the state> |

## Commands

Each is run from the project's root, and stands here only once it ran. A command that cannot be given yet is written as: not established yet.

- **Build**: `<the command that builds the original in its copy>`
- **Reset**: `<the command that puts the copy's data back in its first state>`
- **Start**: `<the command that starts the original from its copy>`
- **Smoke check**: `<the command that shows the original answers>`
- **Stop**: `<the command that stops the original>`

## Scripts not run yet

A script that exists under `_port/reference/` and has not run yet stands here, by the label of its command, while its command above is not established yet; once it ran, its line moves to Commands. Remove the line below when there is none.

- **<Build, Reset, Start, Smoke check or Stop>**: `<the command that runs the script>`

## Proof

The smoke check's last output line and its date, written only after it ran; until then: not established yet. When Parity data names a data set, the smoke check, run after Reset and Start, also reads something only the seeded data shows (a record the seed writes and an empty database lacks), and that line stands under Seeded data with its date; until then: not established yet, and the reference run is not green. Remove the Seeded data line when Parity data is none.

- **Smoke check**: <the smoke check's last output line>, <YYYY-MM-DD>
- **Seeded data**: <the smoke check's line that reads what only the seeded data holds>, <YYYY-MM-DD>

## Questions

A question is decided when it has an answer. The recommended answer comes first.

| Id | Question | Recommended answer | Answer | Date |
|---|---|---|---|---|
| Q-1 | <the question> | <the recommended answer> | | |

## Cost

- **Start**: <YYYY-MM-DD HH:MM>
- **End**: <YYYY-MM-DD HH:MM>
- **Elapsed**: <0h 00m>
- **Agent cost**: pending
- **Owner time**: pending
