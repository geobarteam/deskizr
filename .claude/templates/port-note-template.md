# Port note: <P-nnn> <item name>

## Item

- **Id**: <P-nnn>
- **Name**: <item name>
- **Class**: <Port, Redesign, Replace or Drop>

## Source paths

`<path in the original>`

## Target paths

`<path in the project>`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| <what the original does> | `<path:line>` | `<test name>` |

## Flows

Each flow a user walks in a browser to use a behaviour of the item, from the page it starts on to its outcome, as the original does it (BR-28). The parity reviewer walks them on the original and on the port.

| # | Flow | Outcome |
|---|---|---|
| W-1 | <the steps a user takes, from the page the flow starts on> | <what the user then sees, and what state is left> |

When no behaviour of the item is seen in a browser, this line stands in the place of the table, and its parity tests at the entry point are its end-to-end comparison:

- **None**: <why no behaviour of the item is seen in a browser>

## Deviations

<DEV ids, or none>

## Proof

- **Reference gate**: <the reference gate's last line>
- **Seen red on the port**: <the failure's message>
- **Item gate**: <the item gate's last line>
- **Mutation**: <the mutation check's score line; or its own line when the item changed no mutable line: mutation: no production file or line changed since the base; nothing to mutate; or: no mutation check for this stack>

## Review

- **Verdict**: <PARITY, DIFFERENCES (n) or NOT WALKED>, <YYYY-MM-DD>, <report path>
- **Walk-through**: <n> flows EQUIVALENT, <YYYY-MM-DD> <!-- only for an item with flows; after the owner's manual validation it ends with ", by the owner", and the next port-item run on the item sets it reviewed -->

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
