# Roadmap: TicketDesk (no item is todo)

- **Reference**: `__ORIGINAL__ @ __COMMIT__`

## Items

| # | Item | Covers | Depends on | Class | Size | Why | Deviations | Risk | State | Agent cost | Elapsed | Owner time |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P-000 | the original and the target both run one parity test | harness | | Port | M | the harness every later item needs | | | accepted | 3.10 USD | 1h 05m | 0h 20m |
| P-001 | tickets are stored and read back | D-1 | P-000 | Port | S | the same entity on the new data layer | | | in progress | pending | 2h 10m | pending |
| P-002 | the nightly mailer | EP-2 | P-000 | Drop | - | the owner sends no nightly mail any more | DEV-1 | | dropped | 0.15 USD | 0h 05m | 0h 02m |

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

## Status

- 2026-12-05: P-001 in progress.
