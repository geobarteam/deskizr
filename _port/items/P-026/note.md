# Port note: P-026 E-mail preview page

## Item

- **Id**: P-026
- **Name**: E-mail preview page `/EmailTest/Index/{id}`
- **Class**: Drop

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/EmailTestController.cs`
`TicketDesk/TicketDesk.Web.Client/Models/TicketEmail.cs`

## Target paths

None: the item is dropped and nothing of it is carried over. The rendering of the ticket e-mail itself is P-022's.

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| `GET /EmailTest/Index/{id}`, through the conventional route and without sign-in (the controller has no `[Authorize]`), renders the notification e-mail of the ticket with that id (`TicketEmail` with the ticket, its tags and the default site root URL), marked "TODO: Remove/move to admin"; the sending code below it is commented out | `TicketDesk/TicketDesk.Web.Client/Controllers/EmailTestController.cs:33-71` | none: dropped under DEV-22, approved by the owner 2026-12-10; the port has no such page |

## Flows

- **None**: the item is dropped (DEV-22): the port has no e-mail preview page, so there is nothing a user can walk on the port. An address such as `/EmailTest/Index/1` on the port falls to the client's not-found page, the behaviour of every unknown address, approved under DEV-28 and pinned by P-001.

## Deviations

DEV-22 (Drop, approved by the owner 2026-12-10): no such page; the e-mail rendering itself is P-022's. Reason: a test page that discloses ticket content anonymously (inventory Q-3).

## Proof

- **Reference gate**: none: a dropped item has no parity test (port-item § 1: an approved Drop is set `dropped`, not ported)
- **Seen red on the port**: none: nothing ported
- **Item gate**: none: no test added
- **Mutation**: none: no production file changed

Leftovers checked by reading the port (2026-12-17): no controller, route, page, link or setting under `src/` names `EmailTest` or an e-mail preview; the API's `FirstRunSetupController` and every other controller answer only their own routes, and the client's router has no `/EmailTest` page.

## Review

- **Verdict**: none: a dropped item gets no parity review (nothing ported)

## Questions

None.

## Cost

- **Start**: 2026-12-17 15:58
- **End**: 2026-12-17 16:20
- **Elapsed**: 0h 22m
- **Agent cost**: pending
- **Owner time**: pending

The five Drop items P-026 to P-030 were closed in one bookkeeping job; the elapsed time above is the job's reading and research common to all five, written once here, and each later note counts only its own writing.

## Lessons for the pack

None.
