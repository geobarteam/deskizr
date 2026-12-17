# Port note: P-027 Upgrade from TicketDesk 2.0

## Item

- **Id**: P-027
- **Name**: Upgrade from TicketDesk 2.0
- **Class**: Drop

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Infrastructure/Migration/Legacy/LegacyMigrator.cs`
`TicketDesk/TicketDesk.Web.Client/Infrastructure/Migration/Legacy/LegacySecurityMigrator.cs`
`TicketDesk/TicketDesk.Web.Client/Infrastructure/Migration/Legacy/LegacyBackgroundMigrator.cs`
`TicketDesk/TicketDesk.Domain.Legacy/TdLegacyDatabaseInitializer.cs`
`TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs`
`TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/_LegacyDatabase.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/_LegacySecurity.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/CheckUpgradeProgress.cshtml`

## Target paths

None: the item is dropped and nothing of it is carried over.

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| On the first-run setup page, a database of TicketDesk 2.0 (its Settings version 2.0.2) shows the Upgrade Legacy Database panel with its Upgrade Database button, and legacy membership tables show the Migrate Legacy Security panel with its Migrate Users button | `TicketDesk/TicketDesk.Web.Client/Views/FirstRunSetup/Index.cshtml:61-66` | none: dropped under DEV-23, approved by the owner 2026-12-10 |
| `upgrade-database` starts the upgrade of the 2.0 database in the background and sends the user to `check-upgrade-progress`, which shows the upgrade's messages until it is done or failed; `legacy-migration` moves the SQL membership users and roles into Identity | `TicketDesk/TicketDesk.Web.Client/Controllers/FirstRunSetupController.cs:63-95` | none: dropped under DEV-23 |

## Flows

- **None**: the item is dropped (DEV-23): the port has no upgrade path from TicketDesk 2.0, so there is nothing a user can walk on the port. A 2.0 installation upgrades with the original to 2.5 first, then moves to the port.

## Deviations

DEV-23 (Drop, approved by the owner 2026-12-10): no 2.0 upgrade; a 2.0 installation upgrades with the original to 2.5 first, then moves to the port. Reason: the reference run has no 2.0 database to test against, and the path serves a one-off migration (inventory Q-5).

## Proof

- **Reference gate**: none: a dropped item has no parity test (port-item § 1: an approved Drop is set `dropped`, not ported)
- **Seen red on the port**: none: nothing ported
- **Item gate**: none: no test added
- **Mutation**: none: no production file changed

Leftovers checked by reading the port (2026-12-17): the port's first-run setup page (P-024) shows no legacy panel and no upgrade or migrate button, and its API controller says the upgrade actions are not ported; no route answers `upgrade-database`, `check-upgrade-progress` or `legacy-migration` (the client's router falls to its not-found page, DEV-28). One unused string stays: the resource `DbIsLegacy` ("Db Is Legacy TicketDesk 2.1x database") of the data management page's resources, carried over with the resource files of P-025 and shown nowhere. The home page's text "TicketDesk 2.5 can upgrade v2.1.4 databases, but please make a backup first!" is the original's own home page text, carried over as it is by P-001; both are roadmap questions for the owner (Q-9, Q-10).

## Review

- **Verdict**: none: a dropped item gets no parity review (nothing ported)

## Questions

None of its own; roadmap Q-9 and Q-10 come from this item's leftover check.

## Cost

- **Start**: 2026-12-17 16:20
- **End**: 2026-12-17 16:25
- **Elapsed**: 0h 05m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

None.
