# Port note: P-029 Application Insights telemetry

## Item

- **Id**: P-029
- **Name**: Application Insights telemetry
- **Class**: Drop

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Insights.cs`
`TicketDesk/TicketDesk.Web.Client/ApplicationInsights.config`
`TicketDesk/TicketDesk.Web.Client/Views/Shared/_Layout.cshtml:32`

## Target paths

None: the item is dropped and nothing of it is carried over.

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| At start, Application Insights telemetry is switched off unless `ticketdesk:InsightsInstrumentationKey` is set, and then sends with that key | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Insights.cs:22-33` | none: dropped under DEV-25, approved by the owner 2026-12-10 |
| When the key is set, the layout adds the Application Insights JavaScript snippet to every page | `TicketDesk/TicketDesk.Web.Client/Views/Shared/_Layout.cshtml:32-35` | none: dropped under DEV-25 |

## Flows

- **None**: the item is dropped (DEV-25): telemetry is off in the original's own configuration, as in the reference run, and a user sees nothing of it.

## Deviations

DEV-25 (Drop, approved by the owner 2026-12-10): no telemetry. Reason: off in the original's own configuration, and a user sees nothing of it (inventory Q-10). The port's own monitoring, when wanted, comes with its deployment, as a new feature.

## Proof

- **Reference gate**: none: a dropped item has no parity test (port-item § 1: an approved Drop is set `dropped`, not ported)
- **Seen red on the port**: none: nothing ported
- **Item gate**: none: no test added
- **Mutation**: none: no production file changed

Leftovers checked by reading the port (2026-12-17): no Application Insights package, setting, instrumentation key or JavaScript snippet under `src/` (the client's `wwwroot` included). The first-run setup page (P-024) shows the original's Application Insights Info panel with "Disabled", the value the original shows without a key, and the only one the port can have: a display, not a feature.

## Review

- **Verdict**: none: a dropped item gets no parity review (nothing ported)

## Questions

None.

## Cost

- **Start**: 2026-12-17 16:30
- **End**: 2026-12-17 16:33
- **Elapsed**: 0h 03m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

None.
