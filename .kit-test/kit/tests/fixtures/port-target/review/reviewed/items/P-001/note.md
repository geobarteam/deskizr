# Port note: P-001 tickets are stored and read back

## Item

- **Id**: P-001
- **Name**: tickets are stored and read back
- **Class**: Port

## Source paths

`Domain/Ticket.src`, `Domain/Model/`

## Target paths

`src/Tickets/TicketStore.src`, `tests/Tickets/`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| A stored ticket is read back with its title and state | `Domain/Ticket.src:12-40` | `Ticket_StoredAndRead_KeepsTitleAndState` |
| A ticket keeps its comments in the order they were written \| oldest first | `Domain/Model/Comment.src` | `Ticket_Comments_KeepTheirOrder` |

## Flows

Each flow a user walks in a browser, from the page it starts on to its outcome, as the original does it.

| # | Flow | Outcome |
|---|---|---|
| W-1 | Open the ticket list, choose New, type a title, choose Save | The ticket's page shows the title and the state Open; the list holds the ticket |
| W-2 | Open a ticket, add a comment, then a second one | The ticket's page shows both comments, the oldest first |

## Deviations

none

## Proof

- **Reference gate**: Verification green: reference gate (2 steps, 4.1s)
- **Seen red on the port**: Ticket_StoredAndRead_KeepsTitleAndState: expected state Open, got null
- **Item gate**: Verification green: item gate (3 steps, 6.0s)
- **Mutation**: mutation: score 92% (killed 23, survived 2, no coverage 0, timeout 0)

## Review

- **Verdict**: PARITY, 2026-12-20, artifacts/P-001-parity-report.md
- **Walk-through**: 2 flows EQUIVALENT, 2026-12-20

## Questions

none

## Cost

- **Start**: 2026-12-06 09:15
- **End**: 2026-12-06 11:25
- **Elapsed**: 2h 10m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

none
