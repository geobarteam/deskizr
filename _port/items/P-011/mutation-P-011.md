# Mutation check: P-011

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 95.5% (killed 169, survived 8, no coverage 0, timeout 0)
outside the slice: 396 (not scored)

- Base: `858f619`
- Threshold: 80%
- Report: `artifacts/mutation/P-011/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Shared/Domain/SharedDomain.cs` lines 18-22, 28-30
- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 315-317, 319-328, 335-457
- `src/Application/Tickets/Handlers/CreateTicket/CreateTicketHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 164-169
- `src/Application/Tickets/Queries/GetNewTicketForm/GetNewTicketFormQuery.cs` (whole file, new in the slice)
- `src/Contracts/Tickets/TicketsContracts.cs` lines 1-2, 4-5, 185-301, 305-312
- `src/Host/TicketDesk/Api/ApiErrorMapping.cs` lines 20-21, 36
- `src/Host/TicketDesk/Api/Controllers/TicketController.cs` lines 3-4, 21, 25-42
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 36-38, 108-109
- `src/Host/TicketDesk/Client/Shared/Services/ServiceResult.cs` lines 8-13, 71-96
- `src/Host/TicketDesk/Client/Tickets/NewTicketViewModel.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/Pages/NewTicketPage.razor` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/TicketEditor.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/TicketServiceDelegate.cs` lines 16-21, 26-35

## Survivors

| Mutant | Status | Classification | Why |
|---|---|---|---|
| `src/Application/Tickets/Queries/GetNewTicketForm/GetNewTicketFormQuery.cs:28 Statement mutation` | survived | accepted | The guard `ArgumentNullException.ThrowIfNull(query)`: the controller always passes a query; without it a null query fails one line later, a 500 either way |
| `src/Host/TicketDesk/Api/ApiErrorMapping.cs:36 String mutation` | survived | equivalent | The key of a message of the whole form (an invalid error without a field): no caller reads it, the account pages' `RefusalAsync` flattens every key, and no error of P-011 lacks its field |
| `src/Host/TicketDesk/Client/Shared/Services/ServiceResult.cs:77 Statement mutation` | survived | accepted | The guard `ArgumentNullException.ThrowIfNull(call)`: every caller passes a call; without it a null call fails at once |
| `src/Host/TicketDesk/Client/Tickets/NewTicketViewModel.cs:76 Conditional (true) mutation` | survived | equivalent | A stop of editors never started: `TicketEditor.StopAsync` does nothing while no module was imported, so stopping always is the same as stopping only after a start |
| `src/Host/TicketDesk/Client/Tickets/NewTicketViewModel.cs:80 Statement mutation` | survived | accepted | The guard `ArgumentNullException.ThrowIfNull(context)`: the page always passes its form's context |
| `src/Host/TicketDesk/Client/Tickets/NewTicketViewModel.cs:104 Equality mutation` | survived | equivalent | `> 0` to `>= 0`: a message of the whole form then also goes into the store under a field named by nothing, which no `ValidationMessage` of the page shows; the form's own list is built apart |
| `src/Host/TicketDesk/Client/Tickets/NewTicketViewModel.cs:111 Statement mutation` | survived | equivalent | `NotifyValidationStateChanged`: the submit handler's end re-renders the form, and each `ValidationMessage` re-renders with it (its `For` expression is a new parameter on every render), so the API's messages show either way |
| `src/Host/TicketDesk/Client/Tickets/TicketEditor.cs:60 Statement mutation` | survived | accepted | `module.DisposeAsync()` when the editor is disposed: bUnit's fake module observes nothing of it; in the browser it only frees the handle of a module the client keeps for its life |
