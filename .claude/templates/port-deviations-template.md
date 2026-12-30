# Deviations: <application name>

Every Drop, Replace and Redesign, and every deliberate change of observable behaviour (kind Change). Claude proposes each row with a recommendation; only the owner writes the decision and its date. The decision is written here and, in the same step and the same commit, in the roadmap row it touches (its Class, Covers and Deviations): a rejected deviation is taken out of the row's Deviations cell, which `node scripts/port.mjs check` faults in any state otherwise. Until then the Decision is `open`, the one way to write an undecided decision, never left empty. A rejected row stays as history.

Item names one roadmap item, or several separated by a comma (`P-002, P-003`), each of which lists the deviation in its Deviations cell; or `all`, for a port-wide deviation that holds for the whole port (such as: every state change is protected against request forgery): it is decided once, no item needs to list it, and until it is approved every item waits for it. What the original does names its source path in backticks; a path with lines (`:210`) is checked like the inventory's. Code is written in backticks. A question is the roadmap's (`Q-3`); a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

| Id | Item | Kind | What the original does | What the port does instead | Why | Recommendation | Decision | Date |
|---|---|---|---|---|---|---|---|---|
| DEV-1 | <P-nnn> | <Drop, Replace, Redesign or Change> | <what the original does> (`<source path>`) | <what the port does instead> | <why> | <approve or reject, and why> | open | |
