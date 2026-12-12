# Port note: P-009 Project selection: the project menu when more than one project, select one project or all, back to the referring page

## Item

- **Id**: P-009
- **Name**: Project selection: the project menu when more than one project, select one project or all, back to the referring page
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/NavigationController.cs:21-59` (the child action `ProjectMenu` and `ChangeProject`), `TicketDesk/TicketDesk.Web.Client/Views/Shared/_ProjectMenu.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_Layout.cshtml:123-136` (the signed-in bar that renders it), `TicketDesk/TicketDesk.Web.Client/Models/Extensions/ProjectExtensions.cs:10-36` (the selected project, reset to all when it no longer exists)

The original as it runs: the reference run's Reset with demo data and its Start, the bar read in a browser signed in as the demo help desk user on 2026-12-12 through the parity tests.

## Target paths

API: `src/Host/TicketDesk/Api/Controllers/NavigationController.cs` (`GET /api/navigation/project-menu`, `POST /api/navigation/change-project`, every signed-in user)

Application: `src/Application/Tickets/Queries/GetProjectMenu/GetProjectMenuQuery.cs`, `src/Application/Tickets/Handlers/ChangeSelectedProject/ChangeSelectedProjectHandler.cs`, `src/Application/Tickets/Domain/TicketListsDomain.cs` (`IProjectRepository`), `src/Application/Tickets/Infrastructure/TicketsInfrastructure.cs` (`ProjectRepository`)

Contracts: `src/Contracts/Tickets/TicketsContracts.cs` (`GetProjectMenu`, `ProjectMenuDto`, `ChangeProject`, `ChangeSelectedProject`, the Refit interface `INavigationApi`)

Client: `src/Host/TicketDesk/Client/Layout/MainLayout.razor` (the menu in the signed-in bar), `src/Host/TicketDesk/Client/Tickets/ProjectMenuViewModel.cs`, `src/Host/TicketDesk/Client/Tickets/NavigationServiceDelegate.cs`, `src/Host/TicketDesk/Client/ClientRegistration.cs`

Tests: `src/Test/Integration/Parity/ProjectSelectionParityTests.cs`, `src/Test/Integration/Parity/ParitySelectors.cs`, `src/Test/Integration/Tickets/TicketDeskProjectSelectionApiTests.cs`, `src/Test/Integration/Tickets/TicketDeskProjectMenuTests.cs` (with `TicketDeskProjectMenuClientTests`); the mutation evidence `_port/items/P-009/mutation-P-009.md`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| A signed-in user with two projects or more has the project menu in the bar under the menu: a button naming the selected project ("All Projects" when none), and on its click the list "All Projects", then each project by name | `TicketDesk/TicketDesk.Web.Client/Controllers/NavigationController.cs:23-41`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_ProjectMenu.cshtml` | `ProjectSelectionParityTests.The_menu_offers_all_projects_then_each_project_by_name_and_names_the_selected_one` |
| With fewer than two projects there is no menu | `TicketDesk/TicketDesk.Web.Client/Controllers/NavigationController.cs:26-30` | `ProjectSelectionParityTests.With_one_project_the_bar_has_no_project_menu` |
| A project chosen, or All Projects, is kept in the user's settings and the page it was chosen on shows again, its lists restricted to that project; it stays selected on the next pages | `TicketDesk/TicketDesk.Web.Client/Controllers/NavigationController.cs:44-59` | `ProjectSelectionParityTests.A_project_chosen_is_kept_and_the_page_it_was_chosen_on_shows_again` |
| A project that does not exist changes nothing; a selected project that no longer exists shows All Projects selected | `TicketDesk/TicketDesk.Web.Client/Controllers/NavigationController.cs:47-52`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/ProjectExtensions.cs:20-27` | none at the parity level: the menu offers no such project; in process, `TicketDeskProjectSelectionApiTests` |
| An anonymous visitor has no bar and cannot change a project | `TicketDesk/TicketDesk.Web.Client/Views/Shared/_Layout.cshtml:123`; DEV-10 | none: the bar is P-004's, pinned there; the API's refusal is its fallback policy |

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `ProjectSelectionParityTests.The_menu_offers_all_projects_then_each_project_by_name_and_names_the_selected_one` | `TicketDeskProjectSelectionApiTests.The_menu_lists_the_projects_by_name_and_all_projects_selected_at_first` | The projects by name, none selected |
| `ProjectSelectionParityTests.The_menu_offers_all_projects_then_each_project_by_name_and_names_the_selected_one` | `TicketDeskProjectMenuTests.The_menu_names_the_selected_project_and_offers_all_projects_then_each_project` | The button, the list, the menu opened |
| `ProjectSelectionParityTests.The_menu_offers_all_projects_then_each_project_by_name_and_names_the_selected_one` | `TicketDeskProjectMenuTests.All_projects_is_named_when_no_project_is_selected` | All Projects on the button |
| `ProjectSelectionParityTests.With_one_project_the_bar_has_no_project_menu` | `TicketDeskProjectSelectionApiTests.With_one_project_the_menu_has_no_project` | No menu with one project |
| `ProjectSelectionParityTests.With_one_project_the_bar_has_no_project_menu` | `TicketDeskProjectMenuTests.Without_projects_to_choose_from_or_when_the_api_fails_there_is_no_menu` | No menu without projects or on a failure |
| `ProjectSelectionParityTests.A_project_chosen_is_kept_and_the_page_it_was_chosen_on_shows_again` | `TicketDeskProjectSelectionApiTests.A_project_chosen_is_kept_and_all_projects_again` | Kept, the lists restricted (DEV-10) |
| `ProjectSelectionParityTests.A_project_chosen_is_kept_and_the_page_it_was_chosen_on_shows_again` | `TicketDeskProjectSelectionApiTests.A_project_that_does_not_exist_changes_nothing` | An unknown project changes nothing |
| `ProjectSelectionParityTests.A_project_chosen_is_kept_and_the_page_it_was_chosen_on_shows_again` | `TicketDeskProjectSelectionApiTests.A_selected_project_that_no_longer_exists_shows_all_projects_selected` | A project gone selects all |
| `ProjectSelectionParityTests.A_project_chosen_is_kept_and_the_page_it_was_chosen_on_shows_again` | `TicketDeskProjectMenuTests.A_project_chosen_is_sent_and_the_page_it_was_chosen_on_loads_again` | The choice sent, the same page loaded again (DEV-7, DEV-10) |
| `ProjectSelectionParityTests.A_project_chosen_is_kept_and_the_page_it_was_chosen_on_shows_again` | `TicketDeskProjectMenuTests.A_choice_the_api_refuses_shows_the_error_page` | A failure shows the error page |
| `ProjectSelectionParityTests.A_project_chosen_is_kept_and_the_page_it_was_chosen_on_shows_again` | `TicketDeskProjectMenuClientTests.The_project_selection_calls_take_their_routes_and_read_the_answers` | The client's routes and JSON |

## Flows

Both applications started on their demo data in their first state: the original by `node _port/reference/reset.mjs --demo` and `node _port/reference/start.mjs`; the port by the Project settings' Human check in demo mode (`node _tools/port.mjs reset`, `node _tools/port.mjs start --demo`). Each flow signs in with the demo password 123456. The demo data has two projects, Default and NullSoft, and no ticket in NullSoft.

| # | Flow | Outcome |
|---|---|---|
| W-1 | Sign in as `staff@example.com`, open Ticket Center; click the project button in the bar under the menu | The button reads "All Projects"; its list shows All Projects, Default, NullSoft |
| W-2 | On Open Tickets ("of 36") choose NullSoft in the project menu; open About; choose All Projects there; open Open Tickets | Open Tickets shows again at its address with the button "NullSoft" and "of 0"; About still shows "NullSoft"; choosing All Projects shows About again with "All Projects"; Open Tickets "of 36" |
| W-3 | Sign in as `user@example.com`, choose Default in the project menu on the home page | The home page shows again with the button "Default"; My Tickets then lists the user's tickets of Default |

## Deviations

DEV-7 (approved): a project's link of the original is a JSON request to the API, a link with the same label and outcome. DEV-10 (approved): the API's calls require a signed-in user, and the client goes back only to a page of its own, the page the menu was on, loaded again; the original redirects to the request's Referer, whatever it names. The parity tests compare what the user sees and the state left behind, the same on both.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: ProjectSelectionParityTests, DatabaseParityTests).
- **Seen red on the port**: `ProjectSelectionParityTests.The_menu_offers_all_projects_then_each_project_by_name_and_names_the_selected_one` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed Locator: Locator("#mainNav > .container-fluid #dropdownMenu1") Expected: "All Projects" Error: element(s) not found; `ProjectSelectionParityTests.With_one_project_the_bar_has_no_project_menu` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed Locator: Locator("#mainNav > .container-fluid #dropdownMenu1") Expected: "All Projects" Error: element(s) not found; `ProjectSelectionParityTests.A_project_chosen_is_kept_and_the_page_it_was_chosen_on_shows_again` red because the page is missing: Locator.ClickAsync: Timeout 30000ms exceeded waiting for Locator("#mainNav > .container-fluid #dropdownMenu1"); `TicketDeskProjectSelectionApiTests.The_menu_lists_the_projects_by_name_and_all_projects_selected_at_first` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskProjectMenuTests.The_menu_names_the_selected_project_and_offers_all_projects_then_each_project` assertion failed: No elements were found that matches the selector '#dropdownMenu1'; `TicketDeskProjectMenuTests.All_projects_is_named_when_no_project_is_selected` assertion failed: No elements were found that matches the selector '#dropdownMenu1'; `TicketDeskProjectSelectionApiTests.With_one_project_the_menu_has_no_project` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskProjectMenuTests.Without_projects_to_choose_from_or_when_the_api_fails_there_is_no_menu` assertion failed: Expected to receive a call matching: GetProjectMenuAsync(any CancellationToken), received none; `TicketDeskProjectSelectionApiTests.A_project_chosen_is_kept_and_all_projects_again` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskProjectSelectionApiTests.A_project_that_does_not_exist_changes_nothing` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskProjectSelectionApiTests.A_selected_project_that_no_longer_exists_shows_all_projects_selected` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskProjectMenuTests.A_project_chosen_is_sent_and_the_page_it_was_chosen_on_loads_again` assertion failed: the menu's links should be 3 but were none within the wait's timeout; `TicketDeskProjectMenuTests.A_choice_the_api_refuses_shows_the_error_page` assertion failed: the menu's links should be 3 but were none within the wait's timeout; `TicketDeskProjectMenuClientTests.The_project_selection_calls_take_their_routes_and_read_the_answers` assertion failed: menu.Error should be null but was "Not ported yet."
- **Item gate**: Verification green: roadmap item gate (integration tests: ProjectSelectionParityTests, TicketDeskProjectSelectionApiTests, TicketDeskProjectMenuTests, TicketDeskProjectMenuClientTests).
- **Mutation**: mutation: score 91.7% (killed 33, survived 3, no coverage 0, timeout 0)

The run, 2026-12-12, from the item's base `eb9c322`. The reference gate was green on its first run (3 of 3). On the port, with the contracts and a client service delegate stub answering "Not ported yet." in place: the twins 11 of 13 red on assertions. The two green ones, an anonymous call refused on each route, passed because the API's fallback policy refuses an anonymous call to any route, the missing ones too, and were removed (R-2). The parity tests: two of three red on the missing menu; the one-project test passed, since a port without a menu shows none, so it was changed to see the menu with two projects first and then none with one, run again on the original (green, 3 of 3) and seen red on the port. The item gate then ran green (14 of 14; Unit 207, Architecture 20).

The first mutation check (86.1%) had a filter that also took in the parity tests; it was run again with them left out. Its survivor on the view model's reset of a failed choice got a page test written after the code, and so not seen red (T-2; the mutation check shows it can fail): `TicketDeskProjectMenuTests.After_a_failed_choice_the_next_page_shows_again`. The item gate ran green again (15 of 15), then the mutation check (above); its three survivors are classified in `_port/items/P-009/mutation-P-009.md`: the body's null guard accepted, two first values no page can show equivalent.

The first feature gate was red on `DatabaseParityTests.A_new_database_gets_the_Default_project_and_the_demo_project`: the one-project tests put NullSoft back under a new id, and that test reads the projects by id. Both now put it back under its own id; the reference gate ran again with `DatabaseParityTests` (50 of 50), the item gate again (15 of 15), then the feature gate.

What the port does not carry over, none of which a user sees: the original's menu writes 0 into the user's settings when the selected project no longer exists; the port reads it as 0 without writing, as the ticket center does (P-008). The original's change-project is a GET any visitor can send, which then fails for an anonymous one on a user without settings; the port refuses it (DEV-10). A failing choice shows the error page in the page's place, as the original's failing request shows its error page.

## Review

- **Verdict**: <PARITY, DIFFERENCES (n) or NOT WALKED>, <YYYY-MM-DD>, <report path>
- **Walk-through**: <n> flows EQUIVALENT, <YYYY-MM-DD> <!-- only for an item with flows; after the owner's manual validation it ends with ", by the owner", and the next port-item run on the item sets it reviewed -->

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

None.

## Cost

- **Start**: 2026-12-12 04:42
- **End**: pending
- **Elapsed**: pending
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A parity test that pins the absence of something (no menu with one project) is green on a port that has not built the thing yet: it is seen red only when it first shows the thing present, then changes the data and sees it gone.
- A mutation check's `--test-filter` that names a feature by a word its parity test class also holds (`ProjectSelection`) brings the browser-driven parity tests back in; the filter needs `FullyQualifiedName!~Parity` beside it.
