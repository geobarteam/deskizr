# Reference run: <application name>

What the original needs to be built, to start and to be used, read from its code at the recorded commit, and how it is made to run from its disposable copy. Every need has an id and a source path, in backticks, relative to the original's folder. Ids never change once written. No secret is written here: a need says that something is needed and where it stands, never its content.

## Reference

- **Path**: `<the original's folder>`
- **Commit**: `<the full commit>`
- **Reference run folder**: `<the disposable copy's folder>`
- **Date read**: <YYYY-MM-DD>

## Needs

Kind is Build, Data, Configuration, Licence, Machine, External service or Install step. Supplied by is Claude or owner. For the owner, Where is the place where the supplied thing stands: an absolute path in backticks, outside this project and outside the original. For Claude, Where says what makes it available. State is provided, stubbed (a stand-in takes its place), waiting, or left out (with the id of the answered question that says so in Where).

| # | Need | Kind | Source | Supplied by | Where | State |
|---|---|---|---|---|---|---|
| N-1 | <what the original needs> | <the kind> | `<path>` | <Claude or owner> | <the place, or what makes it available> | <the state> |

## Commands

Each is run from the project's root. A command that cannot be given yet is written as: not established yet.

- **Build**: `<the command that builds the original in its copy>`
- **Reset**: `<the command that puts the copy's data back in its first state>`
- **Start**: `<the command that starts the original from its copy>`
- **Smoke check**: `<the command that shows the original answers>`
- **Stop**: `<the command that stops the original>`

## Proof

The smoke check's last output line and its date, written only after it ran; until then: not established yet.

- **Smoke check**: <the smoke check's last output line>, <YYYY-MM-DD>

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
