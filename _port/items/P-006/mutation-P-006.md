# Mutation check: P-006

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 98.2% (killed 55, survived 1, no coverage 0, timeout 0)
outside the slice: 279 (not scored)

- Base: `6953888`
- Threshold: 80%
- Report: `artifacts/mutation/P-006/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Users/Domain/UsersDomain.cs` lines 265-295, 317-319, 323-324
- `src/Application/Users/Handlers/RegisterUser/RegisterUserHandler.cs` (whole file, new in the slice)
- `src/Application/Users/Infrastructure/UsersInfrastructure.cs` lines 99-103, 107-108
- `src/Contracts/Users/AuthContracts.cs` lines 39-83, 98-105
- `src/Host/TicketDesk/Api/ApiErrorMapping.cs` lines 18-41
- `src/Host/TicketDesk/Api/Controllers/AuthController.cs` lines 2, 31-53, 57-59
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 25, 79
- `src/Host/TicketDesk/Client/Shared/LayoutViewModel.cs` lines 12, 63-68, 70-72, 87, 155
- `src/Host/TicketDesk/Client/Shared/TicketDeskSettings.cs` lines 7-9, 11, 19
- `src/Host/TicketDesk/Client/Users/AuthServiceDelegate.cs` lines 33-38, 80-89
- `src/Host/TicketDesk/Client/Users/Pages/RegisterPage.razor.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/RegisterViewModel.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/SignInViewModel.cs` lines 42, 48, 57

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Users/Handlers/RegisterUser/RegisterUserHandler.cs:67 String mutation` | survived | accepted | The text of the exception for a default role that does not exist reaches only the API's log: the answer is 500 without detail (BR-9), which `TicketDeskRegisterApiTests.A_default_role_that_does_not_exist_is_an_error_and_nobody_is_added` pins; no test reads the log |

Owner decision 2026-12-12 (porting BR-32): survivors of an argument null guard and of an EF Core mapping line are accepted as a class, with no test and no per-line approval; every other survivor keeps its classification above.
