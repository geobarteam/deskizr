<!-- Goes to: <root>/_tools/README.md, written by scripts/scaffold.mjs. Replace: nothing. BR-1: what belongs in this folder. -->

# `_tools/`: scripts and small tools used while working

Not shipped: this folder is for the people and agents who work on the repository (BR-1 of the architecture guideline).

- A script that resets a local database, seeds test data, or reads a log; a small tool that is run by hand.
- Nothing here is built, deployed or referenced by the solution: what the product needs lives under `src/`, what the deployment needs under `infrastructure/`.
- No secret in any file here: a script reads its values from the environment or from user secrets.
