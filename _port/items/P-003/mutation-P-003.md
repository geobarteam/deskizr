# Mutation check: P-003

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 98.1% (killed 203, survived 4, no coverage 0, timeout 2)
outside the slice: 42 (not scored)

- Base: `a2140e5`
- Threshold: 80%
- Report: `artifacts/mutation/P-003/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Shared/Domain/SharedDomain.cs` lines 30-37
- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 1-275
- `src/Application/Tickets/Handlers/SeedTicketData/SeedTicketDataHandler.cs` lines 1-58
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 1-103
- `src/Application/Users/Domain/UsersDomain.cs` lines 1-114
- `src/Application/Users/Handlers/SeedUsers/SeedUsersHandler.cs` lines 1-74
- `src/Application/Users/Infrastructure/UsersInfrastructure.cs` lines 1-68
- `src/Contracts/Tickets/TicketsContracts.cs` lines 1-8
- `src/Contracts/Users/UsersContracts.cs` lines 1-8
- `src/Host/TicketDesk/Api/Hosting/DatabaseSeeding.cs` lines 1-35
- `src/Host/TicketDesk/Api/Program.cs` lines 12, 32-33

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs:16 Statement mutation` | survived | accepted | Without `IsRowVersion` the projects' `Version` column would be written on insert and SQL Server refuses that, so every start fails; but EF Core builds a context's model once per process and caches it, and in Stryker's long-lived test host the model is built before this mutant is active, so no in-process test sees the mapping change (the parity tests, out of process, do). Mapping survivors moved from run to run for that reason |
| `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs:27 Statement mutation` | survived | equivalent | `HasKey(ticket => ticket.TicketId)` repeats EF Core's key convention (`<Type>Id`): without it the key is the same |
| `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs:56 Statement mutation` | survived | equivalent | The argument guard of `IEntityTypeConfiguration.Configure` (CA1062): EF Core never passes a null builder |
| `src/Application/Users/Infrastructure/UsersInfrastructure.cs:41 Statement mutation` | survived | accepted | Without the relationship EF Core no longer orders a new role's insert before its user role's, which a new database's first save can break; as above, the model is cached per process, so the mutant is not active when a test builds it |
