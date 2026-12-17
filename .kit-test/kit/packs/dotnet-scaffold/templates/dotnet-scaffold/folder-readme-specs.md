<!-- Goes to: <root>/_specs/README.md, written by scripts/scaffold.mjs. Replace: nothing. BR-1: what belongs in this folder. -->

# `_specs/`: the specs

Not shipped: this folder is for the people and agents who work on the repository (BR-1 of the architecture guideline).

- One folder per feature, `_specs/<FeatureName>/spec.md`, written and approved before the feature's first slice is built, with each slice's mutation evidence `mutation-<n>.md` beside it.
- A spec is history once its feature has shipped: from then on the code is the truth.
- No plan files: the spec, with its Scaffold, is the plan.
