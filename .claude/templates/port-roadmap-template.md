# Roadmap: <application name>

- **Reference**: `<the original's folder> @ <the full commit>`

## Items

The table's order is the execution order. The first item is the parity harness (it covers `harness`; no other item does). Every `F-`, `X-`, `D-` and `EP-` id of the inventory is covered by at least one item, and every id an item covers is the inventory's. A Drop of a whole project that no other row of the inventory refers to covers that project's `PRJ-` id.

Size: **S** fits in one session, **M** takes two or three, **L** more than three (split it when it can be split); `-` for a Drop, which ports nothing. It follows the Size of the inventory rows the item covers. Risk is ⚠️ when the item touches a risk area of the Project settings, and always when a row of the inventory it covers is ⚠️. Deviations lists every deviation that names the item; a port-wide one (Item `all`) need not be listed. Code is written in backticks.

| # | Item | Covers | Depends on | Class | Size | Why | Deviations | Risk | State | Agent cost | Elapsed | Owner time |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| P-000 | <the target's skeleton, and one parity test green on both, on the original as the reference run starts it> | harness | | <Port, Redesign, Replace or Drop> | <S, M, L, or - for a Drop> | <the justification> | | | todo | | | |

## Costs

The row `analyse` is read from the Cost section of the inventory, where the analysis keeps it.

| Phase | Start | End | Agent cost | Elapsed | Owner time |
|---|---|---|---|---|---|
| reference run | | | | | |
| analyse | <YYYY-MM-DD HH:MM> | <YYYY-MM-DD HH:MM> | pending | <0h 00m> | pending |
| roadmap | | | | | |
| close | | | | | |

## Questions for the owner

A question is decided when it has an answer. The recommended answer comes first.

| Id | Question | Recommended answer | Answer | Date |
|---|---|---|---|---|
| Q-1 | <the question> | <the recommended answer> | | |

## Status

At the close, when an item is ⚠️, the one security review of the ⚠️ items writes its outcome here as one line (BR-22): `- **Security review**: YYYY-MM-DD, the outcome or the report's path`.

- <YYYY-MM-DD>: <what happened>
