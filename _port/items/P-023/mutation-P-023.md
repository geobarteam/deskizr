# Mutation check: P-023

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 92.5% (killed 260, survived 21, no coverage 0, timeout 0)
outside the slice: 711 (not scored)

- Base: `f67400a`
- Threshold: 80%
- Report: `artifacts/mutation/P-023/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/ApplicationRegistration.cs` lines 31-33
- `src/Application/Tickets/Domain/NotificationSettingsDomain.cs` (whole file, new in the slice)
- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 834-844
- `src/Application/Tickets/Handlers/UpdateDeliveryProviderConfiguration/UpdateDeliveryProviderConfigurationHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Handlers/UpdateNotificationSettings/UpdateNotificationSettingsHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Infrastructure/NotificationQueueInfrastructure.cs` lines 101-127
- `src/Application/Tickets/Queries/GetDeliveryProviderConfiguration/GetDeliveryProviderConfigurationQuery.cs` (whole file, new in the slice)
- `src/Application/Tickets/Queries/GetNotificationSettings/GetNotificationSettingsQuery.cs` (whole file, new in the slice)
- `src/Contracts/Tickets/NotificationSettingsContracts.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Controllers/NotificationSettingsController.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs` lines 3, 14-15, 18-19, 28-45, 56, 62, 68
- `src/Host/TicketDesk/Api/Hosting/NotificationQueueService.cs` lines 15-16, 19-20, 24-26, 31-36
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 57-60, 126-128, 172-174
- `src/Host/TicketDesk/Client/Tickets/NotificationSettingsViewModels.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/Pages/ConfigureDeliveryProviderPage.razor.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/Pages/NotificationSettingsPage.razor` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/Pages/NotificationSettingsPage.razor.cs` (whole file, new in the slice)

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:31 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(field)`), accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:50 Boolean mutation` | survived | equivalent | A checkbox marked required: a checkbox's value is always true or false, never null, so the required check (`Required && value is null`) can never refuse it |
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:51 Boolean mutation` | survived | equivalent | As line 50: a checkbox is never null, so required or not it is never refused |
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:52 Boolean mutation` | survived | equivalent | As line 50: a checkbox is never null, so required or not it is never refused |
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:53 Boolean mutation` | survived | equivalent | As line 50: a checkbox is never null, so required or not it is never refused |
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:64 Boolean mutation` | survived | equivalent | As line 50, for SMTP's Enable SSL checkbox |
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:127 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(values)`), accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:174 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(type)`), accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:175 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(posted)`), accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Domain/NotificationSettingsDomain.cs:223 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(type)`), accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Handlers/UpdateDeliveryProviderConfiguration/UpdateDeliveryProviderConfigurationHandler.cs:30 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(command)`), accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Handlers/UpdateDeliveryProviderConfiguration/UpdateDeliveryProviderConfigurationHandler.cs:37 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | `NotificationSettingsRules.Providers` answers exactly one state per provider type, so `Single` and `SingleOrDefault` always find the same one |
| `src/Application/Tickets/Handlers/UpdateNotificationSettings/UpdateNotificationSettingsHandler.cs:30 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(command)`), accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Queries/GetDeliveryProviderConfiguration/GetDeliveryProviderConfigurationQuery.cs:27 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(query)`), accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Queries/GetDeliveryProviderConfiguration/GetDeliveryProviderConfigurationQuery.cs:35 Linq method mutation (Single() to SingleOrDefault())` | survived | equivalent | As the handler's line 37: exactly one state per provider type |
| `src/Application/Tickets/Queries/GetNotificationSettings/GetNotificationSettingsQuery.cs:26 Statement mutation` | survived | accepted | Argument null guard (`ArgumentNullException.ThrowIfNull(query)`), accepted as a class (porting BR-33, roadmap Class rulings) |
| `src/Application/Tickets/Queries/GetNotificationSettings/GetNotificationSettingsQuery.cs:55 Conditional (false) mutation` | survived | equivalent | `Text` is called here only with a provider's name key, never null, so reading the resource without the null check gives the same text |
| `src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs:36 Logical mutation` | survived | equivalent | `&&` to `||` in the filter of the restart's cancellation: it differs only when the settings changed and the API is stopping at once, where both end the service (the loop's condition stops it) |
| `src/Host/TicketDesk/Client/Tickets/NotificationSettingsViewModels.cs:149 String mutation` | survived | equivalent | The provider's key before the page loaded: `LoadAsync` sets it before anything reads it, and a page that fails to load sends nothing |
| `src/Host/TicketDesk/Client/Tickets/NotificationSettingsViewModels.cs:183 Statement mutation` | survived | equivalent | The `return` after the navigation to the settings: without it the refusals are read from an empty list, the page has gone already |
| `src/Host/TicketDesk/Client/Tickets/NotificationSettingsViewModels.cs:186 Linq method mutation (First() to FirstOrDefault())` | survived | equivalent | Each group of refusals holds at least one message, so `First` and `FirstOrDefault` give the same one |
