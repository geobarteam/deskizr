# Port note: P-015 Attachments: upload pending files, remove them, attach them on save or by the modify-attachments activity, download, the attachment info; uploads refused in demo mode; the local file store in the API's data folder (Q-5)

## Item

- **Id**: P-015
- **Name**: Attachments: upload pending files, remove them, attach them on save or by the modify-attachments activity, download, the attachment info; uploads refused in demo mode; the local file store in the API's data folder (Q-5)
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/FileController.cs`, `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:154-208`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:61-125`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:185-193`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:178-197`, `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:259-270`, `TicketDesk/TicketDesk.Domain/TicketActionManager.cs:395-402`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ModifyAttachments.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/Ticket/New.cshtml:40-50`, `TicketDesk/TicketDesk.Web.Client/Views/Ticket/New.cshtml:228-248`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/ticket-file-uploader.js`

The original as it runs: through the parity tests (8 of 8 green on the original, the reference gate run twice in a row, 2026-12-13), and by hand in the browser before the tests were written (2026-12-13): the attachment info with a pending file of its temporary id answers 500, "A route named 'GetPendingFile' could not be found in the route collection" (roadmap Q-2, DEV-34); a file name with `..\` serves another ticket's file (DEV-35); a name with no file answers 500; Edit Attachments needs no comment; in demo mode its button closes the form and records nothing.

What the original shows that its code does not say at first sight, and that the port follows:

- The new ticket's event says nothing of its files; Edit Attachments' event "modified ticket attachments" carries the comment, then a list of the removed files and one of the new files, each only when it names a file, its lines ended by `\r\n` (the original's `StringBuilder.AppendLine` on Windows), the event's `IsHtml` false.
- A file uploaded under the name of an attached one is attached as name(1).ext (the first free number); the event lists it under the name it was uploaded with.
- A removed attached file is deleted only when the form is sent; a removed pending file is deleted at once.
- The default thumbnail content/images/general-file.png the dropzone asks for is not in the original either (404 on both).

The reference run's Start takes `--no-demo` (this item): after Reset `--demo` seeded the demo data, the copy's Web.config gets `ticketdesk:DemoModeEnabled=false`, so the original accepts uploads; the parity fixture's `UploadParityFixture` starts both applications that way (the port: a start in demo mode to seed, a stop, a start without it).

## Target paths

Contracts: `src/Contracts/Tickets/` (TicketsContracts.cs until it was split one type per file, 2026-12-17) (`AttachmentUpload`, `UploadPendingAttachment`, `DeletePendingAttachment`, `GetAttachmentsInfo`, `AttachmentFileDto`, `AttachmentInfoDto`, `GetAttachedFile`, `IFileApi`; `NewTicket.TempId`, `TicketActivityValues.TempId` and `DeleteFiles`, `PerformTicketActivity.DemoMode`, `GetTicketActivityForm.DemoMode`, `TicketActivityFormDto.DemoMode`)

Application: `src/Application/Tickets/Domain/` (TicketsDomain.cs until it was split one type per file, 2026-12-17) (`TicketAttachments`, `IAttachmentStoreGateway`, Edit Attachments in `TicketWorkflow.Activities`), `src/Application/Tickets/Infrastructure/` (TicketsInfrastructure.cs until it was split one type per file, 2026-12-17) (`AttachmentStoreGateway`), `src/Application/Tickets/Handlers/UploadPendingAttachment/UploadPendingAttachmentHandler.cs`, `src/Application/Tickets/Handlers/DeletePendingAttachment/DeletePendingAttachmentHandler.cs`, `src/Application/Tickets/Queries/GetAttachmentsInfo/GetAttachmentsInfoQuery.cs`, `src/Application/Tickets/Queries/GetAttachedFile/GetAttachedFileQuery.cs`, `src/Application/Tickets/Handlers/CreateTicket/CreateTicketHandler.cs`, `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs`, `src/Application/Tickets/Queries/GetTicketActivityForm/GetTicketActivityFormQuery.cs`

API: `src/Host/TicketDesk/Api/Controllers/FileController.cs`, `src/Host/TicketDesk/Api/Controllers/TicketController.cs`

Client: `src/Host/TicketDesk/Client/Tickets/AttachmentUploader.cs`, `src/Host/TicketDesk/Client/Tickets/TicketViewModel.cs`, `src/Host/TicketDesk/Client/Tickets/NewTicketViewModel.cs`, `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor`, `src/Host/TicketDesk/Client/ClientRegistration.cs`, `src/Host/TicketDesk/Client/Shared/Design/FileDrop.razor`, `src/Host/TicketDesk/Client/Shared/Design/FileDrop.razor.cs` and `src/Host/TicketDesk/Client/Shared/Design/FileDrop.razor.css`

2027-01-02: paths corrected by slice 11 of the spec DesignSystem, which removed the client's script ticket-file-uploader.js under wwwroot/js and the two files of dropzone 6.3.5 under wwwroot/lib; the behaviour now stands in the upload component named above. Nothing else in this note was changed.

Reference run: `_port/reference/start.mjs` (`--no-demo`)

Tests: `src/Test/Integration/Parity/AttachmentParityTests.cs`, `src/Test/Integration/Parity/ParityFixture.cs` (`UploadParityFixture`, `PendingFolder`, `FileEndpoint`), `src/Test/Integration/Parity/ParitySelectors.cs`, `src/Test/Integration/Tickets/TicketDeskAttachmentApiTests.cs`, `src/Test/Integration/Tickets/TicketDeskAttachmentPageTests.cs`, `src/Test/Unit/Tickets/TicketAttachmentsTests.cs`, `src/Test/Unit/Tickets/AttachmentUploaderTests.cs`; changed: `src/Test/Integration/Tickets/TicketDeskTicketActivityApiTests.cs` (the row that pinned Edit Attachments as not found under DEV-32 removed: it is this item's now), `src/Test/Integration/Tickets/TicketDeskTicketPageTests.cs` (a file's link, which pointed at a client address no page answers, now the API's download), `src/Test/Unit/Tickets/TicketWorkflowTests.cs` (14 activities, Edit Attachments added); the mutation evidence `_port/items/P-015/mutation-P-015.md`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| A file of the ticket's list downloads under its name with its bytes, as `application/octet-stream` | `TicketDesk/TicketDesk.Web.Client/Controllers/FileController.cs:59-64`, `TicketDesk/TicketDesk.Web.Client/Controllers/FileController.cs:104-108` | `AttachmentParityTests.An_attached_file_downloads_with_its_name_and_content` |
| The attachment info of a ticket: each file's name, size, attached, content type and download address | `TicketDesk/TicketDesk.Web.Client/Controllers/FileController.cs:66-96` | `AttachmentParityTests.The_attachment_info_lists_a_tickets_files` |
| A file name that climbs out of the ticket's folder: the original serves the other file, the port nothing (DEV-35) | `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs:75-79`, `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs:123-131` | `AttachmentParityTests.DEV35_a_file_path_out_of_the_tickets_folder` |
| Edit Attachments in demo mode: the notice in place of the upload area; its button closes the form, nothing recorded | `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:159-163`, `TicketDesk/TicketDesk.Web.Client/Views/TicketActivity/_ModifyAttachments.cshtml` | `AttachmentParityTests.Edit_Attachments_in_demo_mode_shows_the_notice_and_records_nothing` |
| An upload in demo mode is answered and stores nothing | `TicketDesk/TicketDesk.Web.Client/Controllers/FileController.cs:30-38` | `AttachmentParityTests.An_upload_in_demo_mode_stores_nothing` |
| The new ticket form's uploads: previews with name and size, a removed one deleted at once, the rest attached when the ticket is created | `TicketDesk/TicketDesk.Web.Client/Controllers/FileController.cs:30-57`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:185-193`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:184-197` | `AttachmentUploadParityTests.A_new_ticket_takes_the_files_uploaded_and_not_removed` |
| Edit Attachments: the attached files shown, the removed ones deleted and the uploaded ones attached on its button, the event with both lists | `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:164-207` | `AttachmentUploadParityTests.Edit_Attachments_removes_and_adds_files_and_records_both` |
| A file attached under a name the ticket has is numbered `name(1).ext` | `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs:47-73` | `AttachmentUploadParityTests.A_file_attached_under_a_name_the_ticket_has_is_numbered` |

BR-12 (the item is ⚠️): the file endpoints are the ticket users' (`TdAuthorize` with the internal, help desk and administrator roles), each refused to the pending user (`TicketDeskAttachmentApiTests.A_pending_user_is_refused_every_file_endpoint`); the anonymous caller is P-004's fallback policy's (Class rulings); Edit Attachments where the ticket does not allow it is refused, before any file is touched (`TicketDeskAttachmentApiTests.Edit_Attachments_on_a_closed_ticket_is_refused_and_touches_no_file`, DEV-35); a name that is no plain file name is refused on the upload, the removal and the download (`TicketDeskAttachmentApiTests.DEV35_a_name_that_is_no_plain_file_name_is_refused`, `TicketAttachmentsTests.Only_a_plain_file_name_is_taken`).

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `AttachmentParityTests.An_attached_file_downloads_with_its_name_and_content` | `TicketDeskAttachmentPageTests.The_files_link_to_their_download_from_the_api` | The download of an attached file |
| `AttachmentParityTests.The_attachment_info_lists_a_tickets_files` | `TicketDeskFileClientTests.The_file_calls_take_their_routes_and_read_the_answers` | The attachment info |
| `AttachmentParityTests.DEV35_a_file_path_out_of_the_tickets_folder` | `TicketDeskAttachmentApiTests.DEV35_a_name_that_is_no_plain_file_name_is_refused` | A name out of the ticket's folder refused, DEV-35 |
| `AttachmentParityTests.Edit_Attachments_in_demo_mode_shows_the_notice_and_records_nothing` | `TicketDeskAttachmentPageTests.Edit_Attachments_in_demo_mode_shows_the_notice_and_sends_no_files` | Edit Attachments in demo mode |
| `AttachmentParityTests.An_upload_in_demo_mode_stores_nothing` | `TicketDeskAttachmentApiTests.An_upload_in_demo_mode_stores_nothing` | No upload in demo mode, DEV-7 |
| `AttachmentUploadParityTests.A_new_ticket_takes_the_files_uploaded_and_not_removed` | `TicketDeskAttachmentApiTests.A_new_ticket_takes_the_forms_pending_files` | The new ticket's files |
| `AttachmentUploadParityTests.Edit_Attachments_removes_and_adds_files_and_records_both` | `TicketDeskAttachmentApiTests.Edit_Attachments_deletes_the_removed_files_attaches_the_pending_ones_and_records_both` | Edit Attachments and its event |
| `AttachmentUploadParityTests.A_file_attached_under_a_name_the_ticket_has_is_numbered` | `TicketAttachmentsTests.A_taken_name_is_numbered` | A taken name numbered |

The other in-process tests of the item, each seen red before the code: `TicketDeskAttachmentApiTests` (the upload kept pending and its removal, the download and the info, Edit Attachments without files, in demo mode, on a closed ticket, the pending user), `TicketDeskAttachmentPageTests` (Edit Attachments' upload area and what it sends, a refused upload or removal, the new ticket form's temporary id, leaving the page), `TicketAttachmentsTests` (the plain file name, the removed files, the event's comment).

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | Signed in as a help desk user, on a ticket whose file list shows a file (one placed in the ticket's folder of the store), click the file's link in Files | The browser downloads the file under its name, with its content |
| W-2 | In demo mode (the parity tests' first state), signed in as the administrator, open an open ticket and click Edit Attachments, then click the form's Edit Attachments button | The form shows Files with the notice "TicketDesk is running demo mode. Attachment Uploads are disabled. To turn off demo mode, please change the setting in application configuration." and Comment; the button closes the form, no event is added |
| W-3 | In demo mode, open New Ticket | Files shows the same demo notice in place of the upload area (P-011's form) |
| W-4 | Out of demo mode (the reference run's Start `--no-demo`; the port started without `--demo` after a start with it), signed in as a help desk user, open New Ticket, click the upload area and choose two text files | Both previews show their names and sizes ("11 b"), each with a check and "Remove file"; the files stand pending in the store |
| W-5 | On the same form, click "Remove file" on the second preview, fill in Project, Title, Type, Category and Details, click Create | The preview goes; the ticket's page opens with only the first file under Files; its event is "created the ticket" alone |
| W-6 | Out of demo mode, signed in as the administrator, on an open ticket with one attached file, click Edit Attachments | The form shows Files with the upload area holding the attached file's preview (name, size, "Remove file") and Comment |
| W-7 | On that form, click "Remove file" on the attached file, upload another file, click the form's Edit Attachments button | The form closes; Files lists only the new file; the newest event is "Admin User modified ticket attachments" with "Removed Files:" and the removed file's name, then "New files:" and the new file's name |
| W-8 | On a ticket with an attached `notes.txt`, Edit Attachments, upload another `notes.txt`, write a comment, send | Files lists `notes(1).txt` and `notes.txt`; the event shows the comment, then "New files:" `notes.txt` |

## Deviations

DEV-7 (approved): the upload and the removal are JSON requests of the client to the API (`AttachmentParityTests.An_upload_in_demo_mode_stores_nothing` sends each application's own request). DEV-27 (approved, port-wide): dropzone kept through JavaScript interop, the download from the API with the session. DEV-34 (approved by Central for the owner as proposed, 2026-12-13, decision 01M9RHRS): the attachment info asks for no pending file; the client's upload area keeps its own previews. DEV-35 (approved by Central for the owner as proposed, 2026-12-13, decision 01M9RHRS): plain file names only, Edit Attachments refused before any file is touched, 404 for a missing file (`AttachmentParityTests.DEV35_a_file_path_out_of_the_tickets_folder`, `TicketDeskAttachmentApiTests.DEV35_a_name_that_is_no_plain_file_name_is_refused`).

The port implemented DEV-35's refusal while the deviation was still open: the original's behaviour, serving files outside the ticket's folder, is a security fault of a ⚠️ item that no port may carry over. Both deviations are now approved, so the port's behaviour is the approved one. DEV-34 needs nothing of the port: the port's client never asks for pending files.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: AttachmentParityTests, AttachmentUploadParityTests).
- **Seen red on the port**: `AttachmentParityTests.An_attached_file_downloads_with_its_name_and_content` red because the page is missing: Page.RunAndWaitForDownloadAsync: Timeout 30000ms exceeded while waiting for event "Download"; `TicketDeskAttachmentPageTests.The_files_link_to_their_download_from_the_api` assertion failed: the links' href should be ["https://localhost:7028/api/file/4/my%20notes.txt", "https://localhost:7028/api/file/4/plan.txt"] but was ["/file/4/my%20notes.txt", "/file/4/plan.txt"]; `AttachmentParityTests.The_attachment_info_lists_a_tickets_files` red because the route is missing: response.Status should be 200 but was 404; `TicketDeskFileClientTests.The_file_calls_take_their_routes_and_read_the_answers` assertion failed: uploaded.Error, uploaded.Value, deleted.Value should be (, True, True) but was (, False, False); `AttachmentParityTests.Edit_Attachments_in_demo_mode_shows_the_notice_and_records_nothing` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed, Locator("#activityPanel label.control-label") Expected: ["Files", "Comment"] Received: []; `TicketDeskAttachmentPageTests.Edit_Attachments_in_demo_mode_shows_the_notice_and_sends_no_files` assertion failed: Texts(cut, "#activityPanel label.control-label") should be ["Files", "Comment"] but was ["Comment"]; `AttachmentParityTests.An_upload_in_demo_mode_stores_nothing` red because the route is missing: response.Ok should be True but was False; `TicketDeskAttachmentApiTests.An_upload_in_demo_mode_stores_nothing` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `AttachmentUploadParityTests.A_new_ticket_takes_the_files_uploaded_and_not_removed` red because the page is missing: Locator.SetInputFilesAsync: Timeout 30000ms exceeded, waiting for Locator("input.dz-hidden-input"); `TicketDeskAttachmentApiTests.A_new_ticket_takes_the_forms_pending_files` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `AttachmentUploadParityTests.Edit_Attachments_removes_and_adds_files_and_records_both` red because the page is missing: Expect(locator).ToBeVisibleAsync() failed, Locator("#activityPanel .note-editable") element(s) not found; `TicketDeskAttachmentApiTests.Edit_Attachments_deletes_the_removed_files_attaches_the_pending_ones_and_records_both` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `AttachmentUploadParityTests.A_file_attached_under_a_name_the_ticket_has_is_numbered` red because the page is missing: Expect(locator).ToBeVisibleAsync() failed, Locator("#activityPanel .note-editable") element(s) not found; `TicketAttachmentsTests.A_taken_name_is_numbered` assertion failed: TicketAttachments.FreeName(name, Files(taken).ToHashSet(StringComparer.OrdinalIgnoreCase).Contains) should be "notes(1).txt" but was "notes.txt"; not seen red: DEV-35 keeps behaviour the port already has (`AttachmentParityTests.DEV35_a_file_path_out_of_the_tickets_folder`, `TicketDeskAttachmentApiTests.DEV35_a_name_that_is_no_plain_file_name_is_refused`)
- **Item gate**: Verification green: roadmap item gate (integration tests: AttachmentParityTests, AttachmentUploadParityTests, TicketDeskAttachmentApiTests, TicketDeskAttachmentPageTests, TicketDeskAttachmentUploaderTests, TicketDeskFileClientTests, TicketDeskTicketPageTests, TicketDeskTicketActivityApiTests).
- **Mutation**: mutation: score 100% (killed 136, survived 0, no coverage 0, timeout 0)
- **Flaky**: feature gate failed and passed on an immediate re-run: `NewTicketParityTests.The_markdown_editors_preview_and_edit_tabs_stay_on_the_page`
- **Flaky fixed**: `NewTicketParityTests.The_markdown_editors_preview_and_edit_tabs_stay_on_the_page` fixed in 7e101f6

The run, 2026-12-13, from the item's base `8631ba4`. Before the code the port had compile-only skeletons (the contracts, a `TicketAttachments` and a client delegate answering defaults), so every in-process twin failed on its assertion; the API answered 404 on the routes it did not have yet. The two DEV-35 tests were green from their first run: before the code the port had no file route at all, so the crafted address was not found there either; DEV-35 is open, so that line holds only once it is approved. First item gate: Unit 359, Architecture 20, Integration 148. The first mutation run scored 91.1% (5 mutants without coverage, 7 survivors, all in the client's upload area's life, a 404 message and two reset flags); tests written after the code for them (`TicketDeskAttachmentUploaderTests`, `AttachmentUploaderTests`, two page tests, stronger assertions in `TicketDeskAttachmentApiTests`), each green on its first run, are not seen red (T-2): the mutation check shows they can fail. Stryker recorded no coverage for the guard's message of `AttachmentUploader.ReadRemovedAsync` although a test pins it; the message now stands in a constant, and the JS function's name there is pinned by a unit test through a substitute module. Last run: 100% (killed 136). The item gate ran again after them: Unit 363, Architecture 20, Integration 153. The feature gate then ran once: green (Unit 363, Architecture 20, Integration 780, the format check).

The item stayed `in progress` while DEV-34 and DEV-35 were open. Central approved both for the owner on 2026-12-13 (decision 01M9RHRS); no code or test changed since the runs above, so every proof stands (BR-31) and the item is `ported` on it, 2026-12-13, then handed to the parity reviewer, which walks W-1 to W-8 (none was walked by the session that ported it, BR-6).

## Review

- **Verdict**: PARITY, 2026-12-13, artifacts/P-015-parity-report.md
- **Walk-through**: 8 flows EQUIVALENT, 2026-12-13

The parity reviewer walked W-1 to W-8 on the original first and then on the port, in en-US; W-6 and W-7 as one pass on one ticket, W-8 with a `global.json` uploaded twice in place of `notes.txt` (numbered `global(1).json` on both). DEV-34 and DEV-35 held as approved. Cosmetic only: the port's preview check mark is shown on hover by the newer dropzone's CSS. On PARITY the item is `reviewed`. The feature gate after the review, 2026-12-13: the first run red on one P-011 test (above, Flaky; it passed alone in 4 s), the immediate re-run green (Unit 363, Architecture 20, Integration 780, format).

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

None. DEV-34 and DEV-35, which the item waited for, are approved (2026-12-13).

## Cost

- **Start**: 2026-12-13 19:35
- **End**: 2026-12-13 21:28
- **Elapsed**: 1h 53m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A path from the request reaches the store as it comes in the original (`Path.Combine` of the name): a parity test with `..\` in the name, written before the reading is trusted, found the original serving another ticket's file. The porting guideline could name it among the checks of a "path handling" row of the inventory.
- A WebAssembly client cannot let dropzone post a form: the architecture refuses form posts (415). Dropzone with `autoProcessQueue: false`, each added file read as bytes and handed to .NET, which sends it as JSON through the Refit client with the session, keeps the original's previews, remove links and success marks with no change to the library.
- A setting the reference run's Reset fixes (demo mode) but an item needs off: a Start flag that rewrites only that key in the copy's `Web.config` after the seeding, and a fixture of its own that runs alone, kept both applications on the same demo data.
