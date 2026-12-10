# Mutation check: P-004

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 95.9% (killed 208, survived 9, no coverage 0, timeout 0)
outside the slice: 139 (not scored)

- Base: `50efebd`
- Threshold: 80%
- Report: `artifacts/mutation/P-004/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Users/Domain/UsersDomain.cs` lines 34-58, 121-194, 201-209, 217-235, 239-248
- `src/Application/Users/Handlers/AuthenticateSession/AuthenticateSessionHandler.cs` lines 1-45
- `src/Application/Users/Handlers/SignIn/SignInHandler.cs` lines 1-100
- `src/Application/Users/Handlers/SignOutSession/SignOutSessionHandler.cs` lines 1-29
- `src/Application/Users/Infrastructure/UsersInfrastructure.cs` lines 1-3, 57-68, 77-80, 86-124
- `src/Contracts/Users/AuthContracts.cs` lines 1-99
- `src/Host/TicketDesk/Api/Controllers/AuthController.cs` lines 1-49
- `src/Host/TicketDesk/Api/Controllers/HomeController.cs` lines 8, 11
- `src/Host/TicketDesk/Api/Identity/ApiIdentitySetup.cs` lines 1-116
- `src/Host/TicketDesk/Api/Program.cs` lines 5, 17, 33
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 3, 7, 18-21, 54-60, 62, 65
- `src/Host/TicketDesk/Client/Layout/MainLayout.razor` lines 52, 57, 59-69, 109-144, 148, 163-185, 211
- `src/Host/TicketDesk/Client/Shared/LayoutViewModel.cs` lines 3-5, 43-60, 63, 68, 134-161
- `src/Host/TicketDesk/Client/Shared/Services/CookieHandler.cs` lines 1-2, 12, 16-17, 21-24
- `src/Host/TicketDesk/Client/Users/AuthServiceDelegate.cs` lines 1-74
- `src/Host/TicketDesk/Client/Users/CurrentUserService.cs` lines 1-56
- `src/Host/TicketDesk/Client/Users/PageAuthorization.cs` lines 1-66
- `src/Host/TicketDesk/Client/Users/Pages/SignInPage.razor.cs` lines 1-18
- `src/Host/TicketDesk/Client/Users/SessionTokenStore.cs` lines 1-68
- `src/Host/TicketDesk/Client/Users/SignInViewModel.cs` lines 1-75

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Users/Handlers/SignIn/SignInHandler.cs:41 String mutation` | survived | equivalent | A missing user name becomes "Stryker was here!" in place of the empty text: neither names a user (the API refuses a missing field before the handler), so the outcome is the same invalid attempt |
| `src/Application/Users/Handlers/SignIn/SignInHandler.cs:42 String mutation` | survived | equivalent | A missing password becomes another text in place of the empty one: neither verifies against a hash, so the outcome is the same failure |
| `src/Host/TicketDesk/Api/Identity/ApiIdentitySetup.cs:44 Statement mutation` | survived | equivalent | The null guard of the response: its only callers pass the request's own response, never null, and a null would fail on the next line either way |
| `src/Host/TicketDesk/Api/Identity/ApiIdentitySetup.cs:72 Boolean mutation` | survived | equivalent | `IsEssential` matters only under a cookie consent policy (`CookiePolicyOptions.CheckConsentNeeded`); the API configures none, so the cookie is written the same with `false` |
| `src/Host/TicketDesk/Client/Shared/LayoutViewModel.cs:141 SubtractAssignmentExpression to AddAssignmentExpression mutation` | survived | accepted | The layout's unsubscription at its disposal: the layout lives as long as the client in the browser, so only a disposed layout told of a later sign-in could show it; nothing a user sees |
| `src/Host/TicketDesk/Client/Shared/Services/CookieHandler.cs:16 Statement mutation` | survived | equivalent | The null guard of the request: the HTTP client never passes a null request, and a null would fail on the next line either way |
| `src/Host/TicketDesk/Client/Users/AuthServiceDelegate.cs:64 Conditional (true) mutation` | survived | equivalent | Refit's answer of a failed status has no content, so taking the content whatever the status gives the same null |
| `src/Host/TicketDesk/Client/Users/AuthServiceDelegate.cs:67 Block removal mutation` | survived | equivalent | The catch's block returns null; removed, the method returns its default, null, the same |
| `src/Host/TicketDesk/Client/Users/SessionTokenStore.cs:44 Statement mutation` | survived | equivalent | The null guard of the session: the only caller passes the session of a successful sign-in, and a null would fail on the next line either way |
