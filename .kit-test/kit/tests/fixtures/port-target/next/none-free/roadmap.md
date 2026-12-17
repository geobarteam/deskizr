# Roadmap: TicketDesk (every todo item waits)

- **Reference**: `__ORIGINAL__ @ __COMMIT__`

## Items

| # | Item | Covers | Depends on | Class | Size | Why | Deviations | Risk | State | Agent cost | Elapsed | Owner time |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P-000 | the original and the target both run one parity test | harness | | Port | M | the harness every later item needs | | | accepted | 3.10 USD | 1h 05m | 0h 20m |
| P-001 | tickets are stored and read back | D-1 | P-000 | Port | S | the same entity on the new data layer | | | ported | pending | 2h 10m | pending |
| P-002 | a user submits a ticket | F-1, EP-1 | P-001 | Port | S | the form and its validation, translated | | | todo | | | |
| P-003 | a closed ticket cannot be edited | F-2 | P-000 | Redesign | S | the state rules move into the entity | DEV-1 | | todo | | | |
| P-004 | every page needs a signed-in user | X-1 | P-002 | Port | S | the same cookie code, translated | | ⚠️ | todo | | | |

## Costs

| Phase | Start | End | Agent cost | Elapsed | Owner time |
|---|---|---|---|---|---|
| analyse | 2026-12-05 09:00 | 2026-12-05 10:10 | 2.40 USD | 1h 10m | 0h 15m |
| roadmap | 2026-12-05 10:30 | 2026-12-05 11:00 | pending | 0h 30m | pending |
| close | | | | | |

## Questions for the owner

| Id | Question | Recommended answer | Answer | Date |
|---|---|---|---|---|
| Q-1 | Is the nightly mailer still used? | Yes: port it as EP-2 | No: drop it | 2026-12-05 |
| Q-2 | Keep the old ticket numbers? | Yes, as a column of their own | | |

## Status

- 2026-12-05: DEV-1 and Q-2 wait for the owner; P-001 waits for its parity review.
