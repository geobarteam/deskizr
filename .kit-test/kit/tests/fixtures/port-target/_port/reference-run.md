# Reference run: TicketDesk

What the original needs to be built, to start and to be used, read from its code at the recorded commit, and how it is made to run from its disposable copy. Every need has an id and a source path, in backticks, relative to the original's folder. Ids never change once written.

## Reference

- **Path**: `__ORIGINAL__`
- **Commit**: `__COMMIT__`
- **Reference run folder**: `__RUN__`
- **Date read**: 2026-12-05
- **Parity data**: none

## Needs

| # | Need | Kind | Source | Supplied by | Where | State |
|---|---|---|---|---|---|---|
| N-1 | the build tools of the source stack | Build | `Web/` | Claude | the build script installs nothing: they are on the machine | provided |
| N-2 | the ticket database with its first data | Data | `Domain/Model/`, `Domain/Ticket.src:12` | Claude | the reset script makes it from the original's own schema and seeds it | provided |
| N-3 | the licence of the grid component | Licence | `Web/Startup.src` | owner | `__SUPPLY__` | provided |
| N-4 | the mail server | External service | `Jobs/Mailer.src` | Claude | a stand-in that keeps each mail in a folder \| never the live server | stubbed |
| N-5 | the single sign-on of the old intranet | External service | `Web/Startup.src` | owner | Q-1 | left out |

## Commands

Each is run from the project's root.

- **Build**: `node _port/reference/build.mjs`
- **Reset**: `node _port/reference/reset.mjs`
- **Start**: `node _port/reference/start.mjs`
- **Smoke check**: `node _port/reference/smoke.mjs`
- **Stop**: `node _port/reference/stop.mjs`

## Proof

- **Smoke check**: 200 OK from /tickets, 2026-12-05

## Questions

A question is decided when it has an answer. The recommended answer comes first.

| Id | Question | Recommended answer | Answer | Date |
|---|---|---|---|---|
| Q-1 | Does the original start without the single sign-on of the old intranet? | Yes: leave it out, the local sign-in is enough | Yes | 2026-12-05 |

## Cost

- **Start**: 2026-12-05 09:00
- **End**: 2026-12-05 10:10
- **Elapsed**: 1h 10m
- **Agent cost**: pending
- **Owner time**: pending
