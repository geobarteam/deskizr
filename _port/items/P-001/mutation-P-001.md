# Mutation check: P-001

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 100% (killed 53, survived 0, no coverage 0, timeout 0)
outside the slice: 52 (not scored)

- Base: `2d2035e`
- Threshold: 80%
- Report: `artifacts/mutation/P-001/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Home/Domain/HostingDomain.cs` lines 1-10
- `src/Application/Home/Queries/GetHosting/GetHostingQuery.cs` lines 1-18
- `src/Contracts/Home/HomeContracts.cs` lines 1-13
- `src/Contracts/Localization/CultureHelper.cs` lines 1-16
- `src/Host/TicketDesk/Api/Controllers/HomeController.cs` lines 1-19
- `src/Host/TicketDesk/Api/Hosting/AppServicePlatform.cs` lines 1-14
- `src/Host/TicketDesk/Api/Program.cs` lines 2, 4, 19
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 2-4, 15, 34-43
- `src/Host/TicketDesk/Client/Home/HomeServiceDelegate.cs` lines 1-16
- `src/Host/TicketDesk/Client/Home/HomeViewModel.cs` lines 1-47
- `src/Host/TicketDesk/Client/Home/Pages/HomePage.razor.cs` lines 1-11
- `src/Host/TicketDesk/Client/Layout/MainLayout.razor` lines 2-6, 8-151
- `src/Host/TicketDesk/Client/Shared/LayoutViewModel.cs` lines 1-114
- `src/Host/TicketDesk/Client/Shared/TicketDeskSettings.cs` lines 1-22

## Survivors

None.
