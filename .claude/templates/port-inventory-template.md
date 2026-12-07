# Inventory: <application name>

What the original is made of, read from its code at the recorded commit. Every row of Projects, Entry points, Data model, Features and Cross-cutting has an id and at least one source path, in backticks, relative to the original's folder: a file, or a folder ending in `/` (a project may be named by its project file); a path's lines (`:12`, `:40-88`) exist in the file. Ids never change once written. Code (a type, a call, a setting's name) is written in backticks: angle brackets there are code, not a placeholder. An id named in the text exists where it is defined; a text that only looks like an id is written in backticks. A question of another artefact is named with that artefact before its id, `reference run Q-5` or `roadmap Q-3`, never put in backticks; a bare `Q-12` is one of this inventory's Questions, named `inventory Q-12` in the other artefacts.

## Reference

- **Path**: `<the original's folder>`
- **Commit**: `<the full commit>`
- **Date read**: <YYYY-MM-DD>
- **Source stack**: <the original's platform, in words>
- **Target stack**: <the target's platform, in words>

## Projects

Size is the work to port it, in sessions: S fits in one session, M takes two or three, L more than three. It is derived from the lines of the original the row's source paths name: up to about 300 lines of the original S, up to about 1,000 M, more L. Risk is ⚠️ when it touches a risk area of the Project settings, otherwise empty. The roadmap takes both from here.

| Id | Project | Kind | Size | Risk | Source |
|---|---|---|---|---|---|
| PRJ-1 | <name> | <what it builds> | <S, M or L> | <⚠️ or empty> | `<path/>` |

## Dependencies

| Dependency | Version | Used for | Target state |
|---|---|---|---|
| <name> | <version> | <what the original uses it for> | <available, successor or none> |

## Entry points

| Id | Entry point | Kind | Source |
|---|---|---|---|
| EP-1 | <route, page, job or command> | <kind> | `<path>` |

## Data model

| Id | Entity or table | What it holds | Source |
|---|---|---|---|
| D-1 | <name> | <content> | `<path>` |

## Features

Size and Risk as for Projects.

| Id | Feature | What the user or the system can do | Size | Risk | Source |
|---|---|---|---|---|---|
| F-1 | <name> | <behaviour> | <S, M or L> | <⚠️ or empty> | `<path>` |

## Cross-cutting

| Id | Concern | How the original does it | Source |
|---|---|---|---|
| X-1 | <authentication, logging, configuration, ...> | <how> | `<path>` |

## Questions

| Id | Question | Recommended answer |
|---|---|---|
| Q-1 | <what reading could not establish> | <the recommended answer> |

## Cost

The analysis's cost row, kept here (BR-9): Start, End and Elapsed written by `analyse-source`; agent cost by the job runner or the owner after the session or job ended, never estimated; owner time by the owner. `plan-roadmap` and `port.mjs cost` read it from here. Each value in the grammar of the roadmap's cost rows: Start and End a date and a time, never `pending`, and empty until they are written; Elapsed and Owner time hours and minutes, Agent cost a figure with its unit, these three `pending` until they are written; each `not recorded` for a figure nobody recorded and nobody can any more.

- **Start**: <YYYY-MM-DD HH:MM>
- **End**: <YYYY-MM-DD HH:MM>
- **Elapsed**: <0h 00m>
- **Agent cost**: pending
- **Owner time**: pending
