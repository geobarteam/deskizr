# Port note: P-030 Unreferenced project TicketDesk.Search

## Item

- **Id**: P-030
- **Name**: Unreferenced project TicketDesk.Search
- **Class**: Drop

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Search/TicketDesk.Search.csproj`
`TicketDesk/TicketDesk.Search/TicketDeskSearchContext.cs`
`TicketDesk/TicketDesk.Search/SearchContextConfiguration.cs`

## Target paths

None: the item is dropped and nothing of it is carried over.

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| None at run time: a class library of an older search context, kept in the repository outside the solution and referenced by no project, so it is never built or run | `TicketDesk/TicketDesk.Search/TicketDesk.Search.csproj` | none: dropped under DEV-26, approved by the owner 2026-12-10 |

## Flows

- **None**: the project is dead code that no build of the original includes, so it has no behaviour a user can see.

## Deviations

DEV-26 (Drop, approved by the owner 2026-12-10): not carried over. Reason: dead code (inventory Q-14).

## Proof

- **Reference gate**: none: a dropped item has no parity test (port-item § 1: an approved Drop is set `dropped`, not ported)
- **Seen red on the port**: none: nothing ported
- **Item gate**: none: no test added
- **Mutation**: none: no production file changed

Leftovers checked by reading the port (2026-12-17): no project, type or reference under `src/` comes from `TicketDesk.Search`; the names `TicketDesk.Search.Lucene` and `TicketDesk.Search.Common` that appear in comments of the port are the live search projects, ported by P-016.

## Review

- **Verdict**: none: a dropped item gets no parity review (nothing ported)

## Questions

None.

## Cost

- **Start**: 2026-12-17 16:33
- **End**: 2026-12-17 16:35
- **Elapsed**: 0h 02m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

None.
