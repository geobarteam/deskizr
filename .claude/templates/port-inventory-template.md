# Inventory: <application name>

What the original is made of, read from its code at the recorded commit. Every row of Projects, Entry points, Data model, Features and Cross-cutting has an id and at least one source path, in backticks, relative to the original's folder. Ids never change once written.

## Reference

- **Path**: `<the original's folder>`
- **Commit**: `<the full commit>`
- **Date read**: <YYYY-MM-DD>
- **Source stack**: <the original's platform, in words>
- **Target stack**: <the target's platform, in words>

## Projects

| Id | Project | Kind | Source |
|---|---|---|---|
| PRJ-1 | <name> | <what it builds> | `<path/>` |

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

| Id | Feature | What the user or the system can do | Source |
|---|---|---|---|
| F-1 | <name> | <behaviour> | `<path>` |

## Cross-cutting

| Id | Concern | How the original does it | Source |
|---|---|---|---|
| X-1 | <authentication, logging, configuration, ...> | <how> | `<path>` |

## Questions

| Id | Question | Recommended answer |
|---|---|---|
| Q-1 | <what reading could not establish> | <the recommended answer> |
