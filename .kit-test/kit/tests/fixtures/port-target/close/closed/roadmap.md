# Roadmap: TicketDesk

- **Reference**: `__ORIGINAL__ @ __COMMIT__`

## Items

The table's order is the execution order. The first item is the parity harness (it covers `harness`). Every `F-`, `X-`, `D-` and `EP-` id of the inventory is covered by at least one item.

| # | Item | Covers | Depends on | Class | Size | Why | Deviations | Risk | State | Agent cost | Elapsed | Owner time |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P-000 | the original and the target both run one parity test | harness | | Port | M | the harness every later item needs | | | accepted | 3.10 USD | 1h 05m | 0h 20m |
| P-001 | tickets are stored and read back | D-1 | P-000 | Port | S | the same entity on the new data layer | | | accepted | 4.25 USD | 2h 10m | 0h 30m |
| P-002 | a user submits a ticket | F-1, EP-1 | P-001 | Port | S | the form and its validation, translated | | | accepted | 2.80 USD | 1h 30m | 0h 15m |
| P-003 | a closed ticket cannot be edited \| only reopened | F-2 | P-001 | Redesign | S | the state rules move into the entity | DEV-1 | | accepted | 1.90 USD | 1h 00m | 0h 10m |
| P-004 | every page needs a signed-in user | X-1 | P-000 | Replace | S | the platform's cookie authentication does it | DEV-2 | ⚠️ | accepted | 2.20 USD | 0h 40m | 0h 25m |
| P-005 | the nightly mailer | EP-2 | P-000 | Drop | - | the owner sends no nightly mail any more | DEV-3 | | dropped | 0.15 USD | 0h 05m | 0h 02m |

## Costs

| Phase | Start | End | Agent cost | Elapsed | Owner time |
|---|---|---|---|---|---|
| reference run | 2026-12-04 14:00 | 2026-12-04 15:30 | 1.80 USD | 1h 30m | 0h 20m |
| analyse | 2026-12-05 09:00 | 2026-12-05 10:10 | 2.40 USD | 1h 10m | 0h 15m |
| roadmap | 2026-12-05 10:30 | 2026-12-05 11:00 | 1.05 USD | 0h 30m | 0h 10m |
| close | 2026-12-22 14:00 | 2026-12-22 14:40 | 0.90 USD | 0h 40m | 0h 15m |

## Questions for the owner

A question is decided when it has an answer. The recommended answer comes first.

| Id | Question | Recommended answer | Answer | Date |
|---|---|---|---|---|
| Q-1 | Is the nightly mailer still used? | Yes: port it as EP-2 | No: drop it | 2026-12-05 |
| Q-2 | Keep the old ticket numbers? | Yes, as a column of their own | Yes | 2026-12-06 |

## Status

- 2026-12-05: roadmap written; DEV-1 waits for the owner.
- 2026-12-22: every item ended.
- **Security review**: 2026-12-22, no finding (artifacts/security-review.md)
