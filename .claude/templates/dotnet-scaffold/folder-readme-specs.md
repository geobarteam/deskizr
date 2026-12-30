<!-- Goes to: <root>/_specs/README.md, written by scripts/scaffold.mjs. Replace: nothing. BR-1: what belongs in this folder. -->

# `_specs/`: the specs

Not shipped: this folder is for the people and agents who work on the repository (BR-1 of the architecture guideline).

- One folder per feature, `_specs/<FeatureName>/spec.md`, written and approved before the feature's first slice is built, with the final review's one mutation evidence file `mutation-feature.md` beside it (no slice writes mutation evidence).
- A spec is history once its feature has shipped: from then on the code is the truth.
- No plan files: the spec, with its Scaffold, is the plan.
