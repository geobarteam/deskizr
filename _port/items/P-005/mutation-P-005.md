# Mutation check: P-005

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 96.8% (killed 92, survived 3, no coverage 0, timeout 0)
outside the slice: 192 (not scored)

- Base: `4ac1f96`
- Threshold: 80%
- Report: `artifacts/mutation/P-005/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Users/Domain/UsersDomain.cs` lines 59-71, 205-262, 283-285
- `src/Application/Users/Handlers/ChangeOwnPassword/ChangeOwnPasswordHandler.cs` (whole file, new in the slice)
- `src/Application/Users/Handlers/EditOwnProfile/EditOwnProfileHandler.cs` (whole file, new in the slice)
- `src/Application/Users/Infrastructure/UsersInfrastructure.cs` lines 48-70, 95-98
- `src/Application/Users/Queries/GetOwnProfile/GetOwnProfileQuery.cs` (whole file, new in the slice)
- `src/Contracts/Users/AccountContracts.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Controllers/AccountController.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 22-24, 60-62, 69, 75-77
- `src/Host/TicketDesk/Client/Shared/Services/ServiceResult.cs` lines 40-64
- `src/Host/TicketDesk/Client/Users/AccountServiceDelegate.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/AccountValidationSummary.razor` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/AccountViewModels.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/CurrentUserService.cs` lines 24-26, 54-59
- `src/Host/TicketDesk/Client/Users/Pages/ChangePasswordPage.razor.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/Pages/EditProfilePage.razor.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Users/Pages/ManagePage.razor.cs` (whole file, new in the slice)

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Users/Infrastructure/UsersInfrastructure.cs:55 Statement mutation` | survived | accepted | An EF Core mapping runs once per test process, when the model is first built and cached, so Stryker's per-test coverage gives its mutants only the test that happened to build the model; without the settings' key (`SubscriberId`, not a name EF Core's convention finds) the model does not build, which every API test shows when run |
| `src/Host/TicketDesk/Api/Controllers/AccountController.cs:47 Statement mutation` | survived | equivalent | The null guard of the posted form: `[ApiController]` answers 400 to a request without a body before the action, so the form is never null there |
| `src/Host/TicketDesk/Client/Shared/Services/ServiceResult.cs:46 Statement mutation` | survived | equivalent | The null guard of the call: its only callers pass a lambda, never null, and a null would fail on the next line either way |
