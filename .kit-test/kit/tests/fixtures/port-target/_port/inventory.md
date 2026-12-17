# Inventory: TicketDesk

What the original is made of, read from its code at the recorded commit. Every row of Projects, Entry points, Data model, Features and Cross-cutting has an id and at least one source path, in backticks, relative to the original's folder. Ids never change once written.

## Reference

- **Path**: `__ORIGINAL__`
- **Commit**: `__COMMIT__`
- **Date read**: 2026-12-05
- **Source stack**: the legacy web platform
- **Target stack**: the current web platform

## Projects

| Id | Project | Kind | Size | Risk | Source |
|---|---|---|---|---|---|
| PRJ-1 | Web | the web application | L | | `Web/` |
| PRJ-2 | Domain | the domain library | M | | `Domain/` |

## Dependencies

| Dependency | Version | Used for | Target state |
|---|---|---|---|
| a mail library | 2.1 | sending notifications | successor |

## Entry points

| Id | Entry point | Kind | Source |
|---|---|---|---|
| EP-1 | /tickets | page | `Web/Controllers/TicketController.src:40-88` |
| EP-2 | the nightly mailer | background job | `Jobs/Mailer.src` |

## Data model

| Id | Entity or table | What it holds | Source |
|---|---|---|---|
| D-1 | Ticket | a ticket with its state and its comments | `Domain/Ticket.src:12`, `Domain/Model/` |

## Features

| Id | Feature | What the user or the system can do | Size | Risk | Source |
|---|---|---|---|---|---|
| F-1 | Submit a ticket | a user submits a ticket with a title and a text | M | | `Web/Controllers/TicketController.src:40-88` |
| F-2 | Close a ticket | a closed ticket cannot be edited \| only reopened | S | | `Domain/Ticket.src:210` |

## Cross-cutting

| Id | Concern | How the original does it | Source |
|---|---|---|---|
| X-1 | authentication | cookie sign-in on every page | `Web/Startup.src` |

## Questions

| Id | Question | Recommended answer |
|---|---|---|
| Q-1 | Is the nightly mailer still used? | Yes: port it as EP-2 |

## Cost

- **Start**: 2026-12-05 09:00
- **End**: 2026-12-05 10:10
- **Elapsed**: 1h 10m
- **Agent cost**: 2.40 USD
- **Owner time**: 0h 15m
