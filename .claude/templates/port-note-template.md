# Port note: <P-nnn> <item name>

## Item

- **Id**: <P-nnn>
- **Name**: <item name>
- **Class**: <Port, Redesign, Replace or Drop>

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`<path in the original>`

## Target paths

`<path in the project>`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| <what the original does> | `<path:line>` | `<test name>` |

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `<parity test>` | `<in-process twin>` | <the behaviour it pins, and its DEV-n if any> |

## Flows

Each flow a user walks in a browser to use a behaviour of the item, from the page it starts on to its outcome, as the original does it (BR-28). The parity reviewer walks them on the original and on the port.

| # | Flow | Outcome |
|---|---|---|
| W-1 | <the steps a user takes, from the page the flow starts on> | <what the user then sees, and what state is left> |

When no behaviour of the item is seen in a browser, this line stands in the place of the table, and its parity tests at the entry point are its end-to-end comparison:

- **None**: <why no behaviour of the item is seen in a browser>

## Walk findings

Each fault the walk found that no parity test saw (BR-37), with the parity test that now covers it, or none: and why none can. Leave this section out when the walk found nothing new; `node scripts/port.mjs check` refuses reviewed while a finding has neither.

| Finding | Flow | Covered by |
|---|---|---|
| <what the walk found> | <W-n> | `<parity test>` |

## Deviations

<DEV ids, or none>

## Proof

- **Reference gate**: <the reference gate's last line>
- **Seen red on the port**: <each test of Tests with its failure, joined by "; "> <!-- each test of Tests once, in one of these forms: `test` assertion failed: message (each in-process twin fails on an assertion, never on a build error or an exception); `test` red because the page is missing: message, or `test` red because the route is missing: message (only an out-of-process parity test, driven in a browser or over HTTP); a test that pins an approved deviation keeping behaviour the port already has is never seen failing: not seen red: DEV-n keeps behaviour the port already has (`test`), more tests separated by ", ", with the DEV listed under Deviations; node scripts/port.mjs check refuses any other text -->
- **Item gate**: <the item gate's last line>
- **Mutation**: <the mutation check's score line; or its own line when the item changed no mutable line: mutation: no production file or line changed since the base; nothing to mutate; or: no mutation check for this stack>
- **Feature gate**: <the feature gate's last line> <!-- the proof of the evidence step (port-item --step evidence, BR-41): Verification green: ...; optional in a note from before the steps, where port.mjs step then names evidence as the next step -->
<!-- only when a gate failed and passed on an immediate re-run (BR-40): - **Flaky**: <gate> failed and passed on an immediate re-run: `test`, `test` -->
<!-- each Flaky test stays open until a later line names it fixed (BR-40); the next port-item run on the item fixes it first, and node scripts/port.mjs check --close is red while one is open: - **Flaky fixed**: `test` fixed in <commit>, `test` fixed in <commit> -->

## Review

- **Verdict**: <PARITY, DIFFERENCES (n) or NOT WALKED>, <YYYY-MM-DD>, <report path>
- **Walk-through**: <n> flows EQUIVALENT, <YYYY-MM-DD> <!-- only for an item with flows; after the owner's manual validation it ends with ", by the owner", and the next port-item run on the item sets it reviewed -->
- **Verified**: green, <YYYY-MM-DD>, <what the verify step ran> <!-- the proof of the verify step (port-item --step verify, BR-41), written by the independent check; optional until that step has run -->

The walk record (BR-28): the parity reviewer's per-flow record, copied here by port-item, one row per flow of `## Flows`, the differences written out. Only for an item with flows; `node scripts/port.mjs check` refuses `reviewed` while a flow has no row.

| Flow | Original | Port | Equivalent |
|---|---|---|---|
| <W-n> | <what was done and seen on the original> | <what was done and seen on the port> | <yes, or the difference> |

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

<Q ids with the recommended answer first, or none>

## Cost

- **Start**: <YYYY-MM-DD HH:MM>
- **End**: <YYYY-MM-DD HH:MM>
- **Elapsed**: <0h 00m>
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

<what the pack's texts should say after this item, or none>
