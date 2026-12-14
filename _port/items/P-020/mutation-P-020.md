# Mutation check: P-020

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 91.3% (killed 157, survived 15, no coverage 0, timeout 0)
outside the slice: 277 (not scored)

- Base: `49bcb90`
- Threshold: 80%
- Report: `artifacts/mutation/P-020/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Users/Domain/UserAccountRules.cs` lines 1-99
- `src/Application/Users/Domain/UsersDomain.cs` lines 56-66, 336-338
- `src/Application/Users/Handlers/CreateUser/CreateUserHandler.cs` lines 1-51
- `src/Application/Users/Handlers/DeleteUser/DeleteUserHandler.cs` lines 1-41
- `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs` lines 1-84
- `src/Application/Users/Infrastructure/UsersInfrastructure.cs` lines 109-110
- `src/Application/Users/Queries/GetUserEdit/GetUserEditQuery.cs` lines 1-48
- `src/Application/Users/Queries/GetUserList/GetUserListQuery.cs` lines 1-51
- `src/Contracts/Users/UserAdministrationContracts.cs` lines 1-88
- `src/Host/TicketDesk/Api/Controllers/UserAdministrationController.cs` lines 1-56
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 53-56, 119-121, 160-164
- `src/Host/TicketDesk/Client/Users/Pages/EditUserPage.razor.cs` lines 1-18
- `src/Host/TicketDesk/Client/Users/Pages/NewUserPage.razor.cs` lines 1-9
- `src/Host/TicketDesk/Client/Users/Pages/UsersPage.razor.cs` lines 1-14
- `src/Host/TicketDesk/Client/Users/UserAdministrationServiceDelegate.cs` lines 1-38
- `src/Host/TicketDesk/Client/Users/UserAdministrationViewModels.cs` lines 1-261

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Users/Domain/UserAccountRules.cs:60 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(local)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Application/Users/Domain/UserAccountRules.cs:77 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(current)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Application/Users/Domain/UserAccountRules.cs:78 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(chosen)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Application/Users/Handlers/CreateUser/CreateUserHandler.cs:24 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(command)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Application/Users/Handlers/CreateUser/CreateUserHandler.cs:41 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | Role names are unique (the roles table's unique name index), so the lookup finds one role or none: with one, `Single` and `SingleOrDefault` give the same role; with none (`A_new_user_whose_default_role_does_not_exist_fails_and_is_not_stored`), `Single` throws and `SingleOrDefault` gives null, whose `.Id` throws on the same line before anything is saved: the same 500 and nothing stored |
| `src/Application/Users/Handlers/DeleteUser/DeleteUserHandler.cs:25 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(command)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs:32 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(command)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs:73 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | A user's role rows reference the roles table by a foreign key, and role ids are its key, so the lookup by id always finds exactly one role: `Single` and `SingleOrDefault` give the same role |
| `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs:75 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | As at line 73: the lookup by id of a role a user's role row references always finds exactly one role |
| `src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs:78 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | The roles to give are filtered to the roles that exist (`UserAccountRules.RoleChanges`, its known roles) and role names are unique, so the lookup always finds exactly one and `Single` and `SingleOrDefault` give the same role |
| `src/Application/Users/Queries/GetUserEdit/GetUserEditQuery.cs:26 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(query)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Application/Users/Queries/GetUserList/GetUserListQuery.cs:26 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(query)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Host/TicketDesk/Api/Controllers/UserAdministrationController.cs:40 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(account)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Host/TicketDesk/Api/Controllers/UserAdministrationController.cs:52 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(user)`), accepted as a class (roadmap Class rulings, porting BR-33) |
| `src/Host/TicketDesk/Client/Users/UserAdministrationViewModels.cs:25 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(result)`), accepted as a class (roadmap Class rulings, porting BR-33) |
