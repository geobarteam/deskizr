# Mutation check: P-015

<!-- Written by scripts/mutation-check.mjs and committed with the slice. For each survivor the build writes the classification
     ('equivalent' only when no test could ever observe the change; else 'accepted', for the reviewer to approve) and one line why;
     the classifications are kept when the check runs again. -->

mutation: score 100% (killed 136, survived 0, no coverage 0, timeout 0)
outside the slice: 886 (not scored)

- Base: `8631ba4`
- Threshold: 80%
- Report: `artifacts/mutation/P-015/` (not committed)

## Files mutated

<!-- Only the lines the slice added or modified are mutated and scored; a survivor outside them is never a reason to add a test. -->

- `src/Application/Tickets/Domain/TicketsDomain.cs` lines 144, 154, 519-523, 528-548, 554-615
- `src/Application/Tickets/Handlers/CreateTicket/CreateTicketHandler.cs` lines 24-25, 31-32, 80-84
- `src/Application/Tickets/Handlers/DeletePendingAttachment/DeletePendingAttachmentHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs` lines 7, 30-31, 55-79, 83
- `src/Application/Tickets/Handlers/UploadPendingAttachment/UploadPendingAttachmentHandler.cs` (whole file, new in the slice)
- `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` lines 95-97, 101-103, 105, 107-131, 133-141, 143-150
- `src/Application/Tickets/Queries/GetAttachedFile/GetAttachedFileQuery.cs` (whole file, new in the slice)
- `src/Application/Tickets/Queries/GetAttachmentsInfo/GetAttachmentsInfoQuery.cs` (whole file, new in the slice)
- `src/Application/Tickets/Queries/GetTicketActivityForm/GetTicketActivityFormQuery.cs` lines 52-53
- `src/Contracts/Tickets/TicketsContracts.cs` lines 276-279, 309, 314-316, 326-327, 379-381, 388-412, 414-437
- `src/Host/TicketDesk/Api/Controllers/FileController.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Api/Controllers/TicketController.cs` lines 27-29, 40, 58, 69
- `src/Host/TicketDesk/Client/ClientRegistration.cs` lines 41-43, 91-93, 104, 119
- `src/Host/TicketDesk/Client/Tickets/AttachmentUploader.cs` (whole file, new in the slice)
- `src/Host/TicketDesk/Client/Tickets/NewTicketViewModel.cs` lines 38, 42-43, 62-63, 68, 78-82, 86-97
- `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor` lines 344-366, 427
- `src/Host/TicketDesk/Client/Tickets/TicketViewModel.cs` lines 49, 52-54, 88-94, 100-104, 144, 149-150, 163-167, 190-198, 259-265

## Survivors

None.
