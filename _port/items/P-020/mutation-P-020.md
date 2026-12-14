# Mutation check: P-020

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 97.1% (killed 167, survived 5, no coverage 0, timeout 0)
outside the slice: 277 (not scored)

- Base: `49bcb90`
- Threshold: 80%
- Report: `artifacts/mutation/P-020/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Users/Domain/UserAccountRules.cs` (whole file, new in the slice)
- `src/Application/Users/Domain/UsersDomain.cs` lines 56-66, 336-338
- `src/Application/Users/Handlers/CreateUser/CreateUserHandler.cs` (whole file, new in the slice)
- `src/Application/Users/Handlers/DeleteUser/DeleteUserHandler.cs` (whole file, new in the slice)
- `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs` (whole file, new in the slice)
- `src/Application/Users/Infrastructure/UsersInfrastructure.cs` lines 109-110
- `src/Application/Users/Queries/GetUserEdit/GetUserEditQuery.cs` (whole file, new in the slice)
- `src/Application/Users/Queries/GetUserList/GetUserListQuery.cs` (whole file, new in the slice)
- `src/Contracts/Users/UserAdministrationContracts.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Controllers/UserAdministrationController.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 53-56, 119-121, 160-164
- `src/Host/TicketDesk/Client/Users/Pages/EditUserPage.razor.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/Pages/NewUserPage.razor.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/Pages/UsersPage.razor.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/UserAdministrationServiceDelegate.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/UserAdministrationViewModels.cs` (whole file, new in the slice)

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs:32 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(command)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs:78 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | The roles to give are filtered to the roles that exist (`UserAccountRules.RoleChanges`, its known roles), so the lookup always finds exactly one and `Single` and `SingleOrDefault` give the same role |
| `src/Host/TicketDesk/Api/Controllers/UserAdministrationController.cs:40 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(account)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Host/TicketDesk/Api/Controllers/UserAdministrationController.cs:52 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(user)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Host/TicketDesk/Client/Users/UserAdministrationViewModels.cs:25 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(result)`), accepted as a class (roadmap Class rulings, porting BR-33) |
