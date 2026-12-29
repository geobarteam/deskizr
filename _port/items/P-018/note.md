# Port note: P-018 Project administration

## Item

- **Id**: P-018
- **Name**: Project administration: list, create, edit, delete a project when another exists, moving its tickets to a chosen project
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs`
`TicketDesk/TicketDesk.Web.Client/Views/ProjectSettings/Index.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/ProjectSettings/New.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/ProjectSettings/Edit.cshtml`
`TicketDesk/TicketDesk.Domain/Model/Project.cs`
`TicketDesk/TicketDesk.Domain/TdDomainContext.cs:225-353` (what the save adds to a delete, read on 2026-12-25)
`TicketDesk/TicketDesk.Domain/Model/Ticket.cs:295-309`
`TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Search.cs:35-61`

## Target paths

`src/Contracts/Tickets/` (ProjectSettingsContracts.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Domain/` (ProjectSettingsDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Domain/` (TicketListsDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Infrastructure/` (TicketsInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Handlers/CreateProject/CreateProjectHandler.cs`
`src/Application/Tickets/Handlers/UpdateProject/UpdateProjectHandler.cs`
`src/Application/Tickets/Handlers/DeleteProject/DeleteProjectHandler.cs`
`src/Application/Tickets/Queries/GetProjects/GetProjectsQuery.cs`
`src/Application/Tickets/Queries/GetProjectEdit/GetProjectEditQuery.cs`
`src/Host/TicketDesk/Api/Controllers/ProjectSettingsController.cs`
`src/Host/TicketDesk/Client/ClientRegistration.cs`
`src/Host/TicketDesk/Client/Tickets/` (ProjectSettingsViewModels.cs until it was split one type per file, 2026-12-17)
`src/Host/TicketDesk/Client/Tickets/Pages/ProjectsPage.razor`
`src/Host/TicketDesk/Client/Tickets/Pages/ProjectsPage.razor.cs`
`src/Host/TicketDesk/Client/Tickets/Pages/NewProjectPage.razor`
`src/Host/TicketDesk/Client/Tickets/Pages/NewProjectPage.razor.cs`
`src/Host/TicketDesk/Client/Tickets/Pages/EditProjectPage.razor`
`src/Host/TicketDesk/Client/Tickets/Pages/EditProjectPage.razor.cs`
`src/Test/Integration/Parity/ProjectSettingsParityTests.cs`
`src/Test/Integration/Tickets/TicketDeskProjectSettingsApiTests.cs`
`src/Test/Integration/Tickets/TicketDeskProjectSettingsPageTests.cs`

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| `/admin/projects`, from the administrator menu's "Manage Projects": title "Project Settings", legend "Manage Projects" with its more information shown on the info button, each project by id with its description and number of tickets, its name a link to its edit page, and "New Project" | `TicketDesk/TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs:25-31` | `ProjectSettingsParityTests.The_list_shows_each_project_with_its_description_and_its_tickets` |
| A click anywhere on a row opens the project's edit page (the `clickable` row script); the edit page shows the name and description and offers Delete | `TicketDesk/TicketDesk.Web.Client/Views/ProjectSettings/Index.cshtml:13-15` | `ProjectSettingsParityTests.A_click_on_a_row_opens_the_projects_edit_page` |
| A new project without a name is refused with "The Project Name field is required."; with one it is created and the list shows it | `TicketDesk/TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs:39-53` | `ProjectSettingsParityTests.A_new_project_needs_a_name_and_is_then_listed` |
| A change is saved and the list shows; a save that changes nothing counts no row and shows the edit page again; an emptied description is stored as null | `TicketDesk/TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs:103-117` | `ProjectSettingsParityTests.A_change_is_saved_and_listed_and_a_save_without_change_stays_on_the_page` |
| The delete dialog asks for the project the tickets move to (the other projects); the delete moves the tickets, removes the project and lands on the list (the original's fall-through to the deleted project's edit page, which redirects to the list) | `TicketDesk/TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs:55-89` | `ProjectSettingsParityTests.A_delete_moves_the_tickets_to_the_chosen_project_and_lands_on_the_list` |
| The delete's save marks every ticket it moves: last updated by the administrator at that moment (the server's local time); its owner and its assignee subscribed, each once (no assignee: the owner alone; the same person: one row; already subscribed: no second row); every other subscriber stays. The status and who set it stay; no event, so no notification (repaired 2026-12-25, roadmap Q-12) | `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:319-353` | `ProjectSettingsParityTests.A_delete_marks_the_tickets_it_moves_updated_and_subscribes_their_owner_and_assignee` |
| The same save sets the selected project of every user who had the deleted one selected to 0, all projects (found 2026-12-25) | `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:294-307` | `ProjectSettingsParityTests.A_delete_clears_the_selection_of_the_users_who_had_the_project_selected` |
| After the save the moved tickets are indexed again, so a search in the project they moved to finds them (found 2026-12-25) | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Search.cs:35-61` | `ProjectSettingsParityTests.A_ticket_a_delete_moved_is_found_by_a_search_in_the_project_it_moved_to` |
| A delete without a project chosen is refused with "Please select a project." | `TicketDesk/TicketDesk.Web.Client/Views/ProjectSettings/Edit.cshtml:84-85` | `ProjectSettingsParityTests.A_delete_without_a_project_for_the_tickets_is_refused` |
| The dialog's Cancel closes it and deletes nothing | `TicketDesk/TicketDesk.Web.Client/Views/ProjectSettings/Edit.cshtml:92-93` | `ProjectSettingsParityTests.Cancel_closes_the_delete_dialog_and_deletes_nothing` |
| With one project left its edit page offers no delete; the server refuses a delete with one project or no project to move to and shows the edit page again | `TicketDesk/TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs:66-71` | `ProjectSettingsParityTests.With_one_project_the_edit_page_offers_no_delete` |
| Administrators only: another user is refused every action (the pages' refusal is P-004's, pinned there with `admin/projects`) | `TicketDesk/TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs:12-14` | `TicketDeskProjectSettingsApiTests.A_user_who_is_no_administrator_is_refused` (API only: the original's actions are pages, P-004 pins their refusal) |

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `ProjectSettingsParityTests.The_list_shows_each_project_with_its_description_and_its_tickets` | `TicketDeskProjectSettingsClientTests.Each_call_goes_to_its_route_and_its_answer_is_read` | The list, each call to its route, DEV-7 |
| `ProjectSettingsParityTests.A_click_on_a_row_opens_the_projects_edit_page` | `TicketDeskProjectSettingsPageTests.A_click_on_a_row_opens_the_projects_edit_page` | A row's click opens the edit page |
| `ProjectSettingsParityTests.A_new_project_needs_a_name_and_is_then_listed` | `TicketDeskProjectSettingsPageTests.A_new_project_the_api_refuses_shows_its_messages_and_stays` | A new project, its refusal in the validation summary |
| `ProjectSettingsParityTests.A_change_is_saved_and_listed_and_a_save_without_change_stays_on_the_page` | `TicketDeskProjectSettingsPageTests.A_change_the_api_refuses_shows_its_message_and_stays` | The edit and its outcome |
| `ProjectSettingsParityTests.A_delete_moves_the_tickets_to_the_chosen_project_and_lands_on_the_list` | `TicketDeskProjectSettingsApiTests.A_user_who_is_no_administrator_is_refused` | The delete, administrators only, a JSON request (DEV-7) |
| `ProjectSettingsParityTests.A_delete_marks_the_tickets_it_moves_updated_and_subscribes_their_owner_and_assignee` | `TicketDeskProjectSettingsApiTests.A_delete_marks_the_tickets_it_moves_updated_and_subscribes_their_owner_and_assignee` | The tickets moved: last update and subscribers, with the cases no assignee, owner and assignee the same person, already subscribed, not moved |
| `ProjectSettingsParityTests.A_delete_clears_the_selection_of_the_users_who_had_the_project_selected` | `TicketDeskProjectSettingsApiTests.A_delete_clears_the_selection_of_the_users_who_had_the_project_selected` | The selection of the deleted project cleared, another one kept |
| `ProjectSettingsParityTests.A_ticket_a_delete_moved_is_found_by_a_search_in_the_project_it_moved_to` | `TicketDeskProjectSettingsApiTests.A_ticket_a_delete_moved_is_found_by_a_search_in_the_project_it_moved_to` | The tickets moved indexed again |

The other parity tests, `ProjectSettingsParityTests.A_delete_without_a_project_for_the_tickets_is_refused`, `ProjectSettingsParityTests.Cancel_closes_the_delete_dialog_and_deletes_nothing` and `ProjectSettingsParityTests.With_one_project_the_edit_page_offers_no_delete`, were seen red on the port before its code, each because the page was missing (the first two waiting for `main a.btn-danger`, the third for `#ProjectName`); the rest of the in-process tests of `TicketDeskProjectSettingsApiTests` and `TicketDeskProjectSettingsPageTests` were red in the same run on the missing route (404) or the missing page. `TicketDeskProjectSettingsPageTests.A_delete_reads_the_deleted_project_no_more` was written after the code, for the mutation check's survivor of the `return` after a delete: it was not seen red (T-2), and the mutation check shows that it fails without that line.

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | Signed in as `admin@example.com`, open the administrator menu (the gears) and choose "Manage Projects"; click the info button beside the legend | The "Project Settings" page: Default (Default project, 37) and NullSoft (NullSoft Rocks, 0), each name a link, "New Project"; the info button shows the text on projects |
| W-2 | On the list, click NullSoft's description cell | NullSoft's edit page (`/admin/project/2`): "Edit Project", "Project Details", the name and description, Delete, Save and "Back to projects" |
| W-3 | On the list choose "New Project", click Create with no name; then type `Alpha` and `The alpha project` and click Create | "The Project Name field is required." and the page stays; then the list with Alpha (The alpha project, 0) |
| W-4 | On NullSoft's edit page click Save without a change; then change the name to `NullSoft Two`, empty the description and click Save | The edit page stays as it was; then the list with NullSoft Two, no description, 0 |
| W-5 | On NullSoft's edit page click Delete; in the dialog click Delete with no project chosen; then Cancel | "Please select a project." under the list; Cancel closes the dialog and nothing is deleted |
| W-6 | Move a ticket into NullSoft (or use the one W-4 left), open NullSoft's edit page, click Delete, choose Default, click Delete | The list with Default alone and every ticket in it |
| W-7 | With one project left, open its edit page | No Delete offered |
| W-8 | Signed in as `staff@example.com`, open `/admin/projects` | The access denied page |
| W-9 | Signed in as `admin@example.com`, open "Test Ticket A" (`/ticket/2`): updated by HelpDesk User, no subscribers. Open Default's edit page (`/admin/project/1`), click Delete, choose NullSoft, click Delete; open "Test Ticket A" again | The list with NullSoft alone; the ticket in project NullSoft, "Updated By" Admin User with the moment of the delete as "Updated Date", "Subscribers" Regular User (its owner) and Admin User (its assignee), and no new activity in its history |

## Deviations

DEV-7, DEV-36 (approved by Central for the owner, 2026-12-14), DEV-52 (approved by the owner, 2026-12-29; no test carries it)

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: ProjectSettingsParityTests, SearchManagerParityTests, DatabaseParityTests). Run on 2026-12-25 for the reopened item.
- **Seen red on the port**: `ProjectSettingsParityTests.The_list_shows_each_project_with_its_description_and_its_tickets` red because the page is missing: Expect(page).ToHaveTitleAsync(expected) failed, Expected pattern: /Project Settings/, Received string: "TicketDesk"; `ProjectSettingsParityTests.A_click_on_a_row_opens_the_projects_edit_page` red because the page is missing: Locator.ClickAsync: Timeout 30000ms exceeded, waiting for Locator("main table tr.clickable td").GetByText("NullSoft Rocks", new() { Exact = true }); `ProjectSettingsParityTests.A_new_project_needs_a_name_and_is_then_listed` red because the page is missing: Locator.ClickAsync: Timeout 30000ms exceeded, waiting for Locator("main .panel-footer a"); `ProjectSettingsParityTests.A_change_is_saved_and_listed_and_a_save_without_change_stays_on_the_page` red because the page is missing: Expect(locator).ToHaveValueAsync(expected) failed, Locator("#ProjectName"), Error: element(s) not found; `ProjectSettingsParityTests.A_delete_moves_the_tickets_to_the_chosen_project_and_lands_on_the_list` red because the page is missing: Locator.ClickAsync: Timeout 30000ms exceeded, waiting for Locator("main a.btn-danger"); `TicketDeskProjectSettingsClientTests.Each_call_goes_to_its_route_and_its_answer_is_read` assertion failed: list.Error should be null but was "missing"; `TicketDeskProjectSettingsPageTests.A_click_on_a_row_opens_the_projects_edit_page` assertion failed: cut.FindAll("main table tr.clickable").Count should be 2 but was 0; `TicketDeskProjectSettingsPageTests.A_new_project_the_api_refuses_shows_its_messages_and_stays` assertion failed: No elements were found that matches the selector '#ProjectName'; `TicketDeskProjectSettingsPageTests.A_change_the_api_refuses_shows_its_message_and_stays` assertion failed: No elements were found that matches the selector '#ProjectName'; `TicketDeskProjectSettingsApiTests.A_user_who_is_no_administrator_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.Forbidden but was HttpStatusCode.NotFound; `ProjectSettingsParityTests.A_delete_marks_the_tickets_it_moves_updated_and_subscribes_their_owner_and_assignee` assertion failed: tickets 1, 2 and 3 should be updated by 64165817-9cb5-472f-8bfb-6a35ca54be6a (now) but were by 72bdddfb-805a-4883-94b9-aa494f5f52dc, as seeded; `ProjectSettingsParityTests.A_delete_clears_the_selection_of_the_users_who_had_the_project_selected` assertion failed: should be ["72bdddfb-805a-4883-94b9-aa494f5f52dc|0", "17f78f38-fa68-445f-90de-38896140db28|1"] but was ["17f78f38-fa68-445f-90de-38896140db28|1", "72bdddfb-805a-4883-94b9-aa494f5f52dc|2"]; `ProjectSettingsParityTests.A_ticket_a_delete_moved_is_found_by_a_search_in_the_project_it_moved_to` assertion failed: Expect(locator).ToHaveCountAsync(expected) failed, Locator("main fieldset .panel.clickable"), Expected: 1, Received: 0; `TicketDeskProjectSettingsApiTests.A_delete_marks_the_tickets_it_moves_updated_and_subscribes_their_owner_and_assignee` assertion failed: tickets 1, 2 and 3 should be updated by 64165817-9cb5-472f-8bfb-6a35ca54be6a at 2026-01-02 13:00:00 +01:00 but were by 72bdddfb-805a-4883-94b9-aa494f5f52dc at their seeded dates; `TicketDeskProjectSettingsApiTests.A_delete_clears_the_selection_of_the_users_who_had_the_project_selected` assertion failed: should be ["72bdddfb-805a-4883-94b9-aa494f5f52dc|0", "17f78f38-fa68-445f-90de-38896140db28|1"] but was ["17f78f38-fa68-445f-90de-38896140db28|1", "72bdddfb-805a-4883-94b9-aa494f5f52dc|4"]; `TicketDeskProjectSettingsApiTests.A_ticket_a_delete_moved_is_found_by_a_search_in_the_project_it_moved_to` assertion failed: await NarwhalsAsync(client) should be [5] but was []
- **Item gate**: Verification green: roadmap item gate (integration tests: ProjectSettingsParityTests, TicketDeskProjectSettingsApiTests, TicketDeskProjectSettingsPageTests, TicketDeskProjectSettingsClientTests).
- **Mutation**: mutation: score 87.5% (killed 7, survived 1, no coverage 0, timeout 0), the reopened item's changed lines, base `75223f8`, 2026-12-25; the first port's, base `b1a7076`, was 93.8% (killed 60, survived 4), its evidence in commit `78e5bc5`
- **Feature gate**: Verification green: feature gate (every Verification Command, every integration test).

DEV-36 was approved by Central for the owner on 2026-12-14; no code or test changed since the runs above, so every proof stands (BR-31) and the item is `ported` on it, 2026-12-14, then handed to the parity reviewer for the full walk of W-1 to W-8.

## Review

The item was reopened on 2026-12-25 on the owner's answer to roadmap Q-12; the lines "First port" below are the review of 2026-12-14, before the repair.

- **Verdict**: DIFFERENCES (1), 2026-12-25, artifacts/P-018-parity-report.md (second review of the day, job 01MAPYP7EVYVBA038TGJND9NDR; every flow walked in the browser on both applications; reference gate 60 of 60 green in it, the item gate's green record of the same tree reused, not run again)
- **Difference 1**: the information text of "Manage Projects" stays open on the port when the administrator opens it with the info button, goes to a project's edit page and comes back with "Back to projects"; on the original it is closed again, since every link loads the page anew. A fresh load of the page shows it closed on both. Cause: `ProjectListViewModel.ShowMoreInfo` lives as long as the client runs and nothing resets it (`src/Host/TicketDesk/Client/Tickets/ProjectListViewModel.cs:10-14`). No data, rule or message differs. Behaviour of W-1; no approved deviation covers it and no parity test pins it. The reviewer saw the port's side only; the session that started the reviewer then took the same steps in the browser on both applications and saw both sides

The walk record of 2026-12-25, both applications on the demo data, the browser in en-US on both. The walk was the reviewer's; the owner did not walk the flows. A first reviewer of the same day walked the flows too and found no difference, but gave no verdict, moved no ticket in W-6 and could not see the user's selected project in W-9, so the review was done again in full.

| Flow | Original | Port | Equivalent |
|---|---|---|---|
| W-1 | Settings menu, "Manage Projects": "Project Settings", Default (Default project, 37), NullSoft (NullSoft Rocks, 0), "New Project"; the info button shows its two paragraphs; after a project's page and "Back to projects" the text is closed | The same menu, list, counts and text; after a project's page and "Back to projects" the text is still open | yes for the flow's own steps; no after leaving the page and coming back: Difference 1 |
| W-2 | A click on NullSoft's description cell opens `/admin/project/2`: "Edit Project", the name and description, Delete, Save, "Back to projects" | The same | yes |
| W-3 | Create without a name: "The Project Name field is required.", the page stays; then the list with Alpha (The alpha project, 0). The page opened by its address | The same; the page opened by its link | yes |
| W-4 | A save without a change stays on the page; then the list with NullSoft Two, no description, 0 (name and description changed in two saves) | The same (changed in one save) | yes |
| W-5 | Delete without a project: "Please select a project."; Cancel closes the dialog, the project is still there | The same | yes |
| W-6 | "Test Ticket B" (ticket 3) moved into NullSoft Two with the ticket's Edit: Default 36, NullSoft Two 1; after the delete into Default: Default 37, NullSoft Two gone (Alpha, 0, of W-3 still listed) | The same counts before and after | yes |
| W-7 | With one project left (Alpha), its edit page offers no Delete | The same | yes |
| W-8 | `staff@example.com` on `/admin/projects` lands on `/access-denied`: "Your user account does not have access to the requested resource." | The same page and text | yes |
| W-9 | "Test Ticket A" before: Default, updated by HelpDesk User, no subscribers, one history entry; `user@example.com` has Default selected. Default deleted into Alpha, a third project (Beta) present so that the project menu still shows. After: project Alpha, updated by Admin User at 5:17 PM, the moment of the delete, subscribers Regular User (owner) and Admin User (assignee), still one history entry; `user@example.com` signed in again has "All Projects" selected; with Alpha selected the search finds the ticket | The same before; after: the same, updated by Admin User at 5:20 PM, the moment of the delete there; "All Projects" selected; the search in Alpha finds the ticket | yes |

- **First port, verdict**: PARITY, 2026-12-14, artifacts/P-018-parity-report.md (second review; reference gate 8 of 8 and item gate 51 of 51 green in it)
- **First port, walk-through**: 8 flows EQUIVALENT, 2026-12-14
- **First port, walk details**: by the parity reviewer: every flow walked on the original and then on the port, each from a reset demo state, browser en-US on both (navigator.language en-US, date 12/24/2026, number 2.5): W-1 walked, equivalent (list and info button; the page reached by its address after sign-in, the administrator menu's link not clicked); W-2 walked, equivalent; W-3 walked, equivalent; W-4 walked, equivalent; W-5 walked, equivalent; W-6 walked, equivalent (Default deleted with its 37 tickets moved to Alpha, in place of a ticket moved into NullSoft); W-7 walked, equivalent; W-8 walked, equivalent. DEV-36 approved, not a difference; no walk findings
- **First port, earlier review**: DIFFERENCES (1), 2026-12-14: after "Please select a project." and a project chosen, the original's first click on Delete deletes nothing and a second click deletes; the port deletes on the first click, W-5 and W-6 (proposed as DEV-36, open; the reviewer also left W-2, W-4, W-7, W-8 and the info button unwalked, for lack of time, and did not check the browser's culture)

## Questions

- Q-1 (now DEV-36, approved 2026-12-14): The original's delete dialog, after its "Please select a project." message, swallows the next click on Delete (jQuery validation moves the focus first; a second click submits); the port deletes on the first click once a project is chosen. Recommended: keep the port as it is, since this is the client script's quirk and not a behaviour of the original's code; the parity tests leave it out by testing the refusal and the delete apart. Alternative: the owner records it as a Change deviation.

## Cost

- **Start**: 2026-12-14 06:07
- **End**: 2026-12-14 07:20
- **Elapsed**: 1h 13m
- **Reopened**: 2026-12-25 13:50 to 14:40, 0h 50m (job 01MAPKVNY9X4MCEDZ7HE52G1AF, 7.00 USD); its parity review 2026-12-25 16:57 to 17:23, 0h 27m (job 01MAPYP7EVYVBA038TGJND9NDR, 8.09 USD)
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A parity test that drives an original form with jQuery unobtrusive validation should not submit again right after a refused submit in the same test: the original's script takes the next click to move the focus, so the second submit may not reach the server; test the refusal and the success apart.
