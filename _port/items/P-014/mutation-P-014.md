# Mutation check: P-014

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 90.5% (killed 19, survived 2, no coverage 0, timeout 0)
outside the slice: 483 (not scored)

- Base: `60e4dca`
- Threshold: 80%
- Report: `artifacts/mutation/P-014/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 145, 262-263, 623-661, 831
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 57-65, 119-137

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs:133 String mutation` | survived | accepted | An EF Core mapping line (the table's schema name), accepted as a class by the owner's ruling (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs:136 Statement mutation` | survived | accepted | An EF Core mapping line (the relationship to the subscriber), accepted as a class by the owner's ruling (porting BR-33, roadmap Class rulings) |
