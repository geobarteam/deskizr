# Port note: P-025 Demo data management and demo mode

## Item

- **Id**: P-025
- **Name**: Demo data management and demo mode: remove all data or create the demo data from the administrator pages
- **Class**: Redesign

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/DataManagementController.cs`
`TicketDesk/TicketDesk.Web.Client/Views/DataManagement/Demo.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/Shared/_AdminMenuItems.cshtml`
`TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs`
`TicketDesk/TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs`
`TicketDesk/TicketDesk.Web.Identity/Migrations/Configuration.cs`
`TicketDesk/TicketDesk.PushNotifications/Migrations/DemoPushNotificationDataManager.cs`
`TicketDesk/TicketDesk.PushNotifications/Migrations/Configuration.cs`
`TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Database.cs`
`TicketDesk/TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:47-75`

## Target paths

`src/Contracts/Tickets/RemoveAllData.cs`
`src/Contracts/Tickets/IDataManagementApi.cs`
`src/Contracts/Users/SeedUsers.cs`
`src/Contracts/Users/RemoveUsers.cs`
`src/Contracts/Users/SetUpDemoNotificationSettings.cs`
`src/Contracts/Users/ResetCaches.cs`
`src/Application/Tickets/Domain/ITicketDataRepository.cs`
`src/Application/Tickets/Handlers/RemoveAllData/IRemoveAllDataHandler.cs`
`src/Application/Tickets/Handlers/RemoveAllData/RemoveAllDataHandler.cs`
`src/Application/Tickets/Infrastructure/TicketDataRepository.cs`
`src/Application/Users/Domain/IUserRepository.cs`
`src/Application/Users/Domain/IMemoryCacheGateway.cs`
`src/Application/Users/Handlers/RemoveUsers/IRemoveUsersHandler.cs`
`src/Application/Users/Handlers/RemoveUsers/RemoveUsersHandler.cs`
`src/Application/Users/Handlers/ResetCaches/IResetCachesHandler.cs`
`src/Application/Users/Handlers/ResetCaches/ResetCachesHandler.cs`
`src/Application/Users/Handlers/SeedUsers/SeedUsersHandler.cs`
`src/Application/Users/Handlers/SetUpDemoNotificationSettings/ISetUpDemoNotificationSettingsHandler.cs`
`src/Application/Users/Handlers/SetUpDemoNotificationSettings/SetUpDemoNotificationSettingsHandler.cs`
`src/Application/Users/Infrastructure/UserRepository.cs`
`src/Application/Users/Infrastructure/MemoryCacheGateway.cs`
`src/Host/TicketDesk/Api/Controllers/DataManagementController.cs`
`src/Host/TicketDesk/Api/Hosting/TicketDeskOptions.cs`
`src/Host/TicketDesk/Client/ClientRegistration.cs`
`src/Host/TicketDesk/Client/Tickets/IDataManagementServiceDelegate.cs`
`src/Host/TicketDesk/Client/Tickets/DataManagementServiceDelegate.cs`
`src/Host/TicketDesk/Client/Tickets/IDataManagementViewModel.cs`
`src/Host/TicketDesk/Client/Tickets/DataManagementViewModel.cs`
`src/Host/TicketDesk/Client/Tickets/Pages/DataManagementPage.razor`
`src/Host/TicketDesk/Client/Tickets/Pages/DataManagementPage.razor.cs`
`src/Test/Integration/Parity/DemoDataParityTests.cs`
`src/Test/Integration/Parity/DemoDataParityFixture.cs`
`src/Test/Integration/Parity/DemoDataParityGroup.cs`
`src/Test/Integration/Parity/ParitySelectors.cs`
`src/Test/Integration/Tickets/TicketDeskDataManagementApiTests.cs`
`src/Test/Integration/Tickets/TicketDeskDataManagementPageTests.cs`
`src/Test/Integration/Tickets/TicketDeskDataManagementClientTests.cs`
`src/Test/Unit/Tickets/DataManagementViewModelTests.cs`
`src/Test/Unit/Users/RemoveUsersHandlerTests.cs`

The paths above are the files after the merge of the kit conventions clean-up (2026-12-17), one type per file. The grouped files P-025 first edited are gone: TicketsContracts.cs, UsersContracts.cs, TicketsDomain.cs, TicketsInfrastructure.cs, UsersDomain.cs and UsersInfrastructure.cs, and the group classes of ParityFixture.cs. The controller reads its settings through TicketDeskOptions, which gained ResetDemoDataOnStartup, and the page tests file was split in two. The mutation evidence, mutation-P-025.md, was written before the clean-up and names the files as they were then; it is left as committed.

How the port differs inside, with nothing a user sees: the original removes every role and makes the four stock roles again, then puts the administrator back in TdAdministrators; the port keeps the stock roles and that membership and removes the rest, which leaves the same names and memberships (a role's id is seen nowhere). Each use case of an action runs in a scope of its own, one unit of work each, as the API's start runs its seeds. The in-place restart (DEV-21) runs the start's two seeds, empties the memory cache, rebuilds the search index and signals the push notification settings as changed, inside the request, before the answer (Q-2).

## Preflight (2026-12-17)

`node scripts/port.mjs preflight 1` on P-025: "nothing to decide before the build" (no open deviation, no undecided question, no Covers claimed by a later row; DEV-7 and DEV-21 approved). The scope read against the original, with the original running (reference Reset `--demo`, Start, admin@example.com, then Stop):

- **F-25, EP-19** (`DataManagementController.cs`): `/admin/data-management/demo` (title and header "Manage Demo Data", the links "Remove Demo Data" and "Create Demo Data"), `remove-demo-data` and `create-demo-data`, each rendering the same view with "Removed" or "Created", administrators only (`TdAuthorize(Roles = "TdAdministrators")`). `Views/DataManagement/Index.cshtml` has no action and is not reachable: not ported (inventory EP-19 says so).
- **Remove, observed**: right after "Removed": no ticket, the Default project only, the four stock roles made again, only the signed-in administrator left, in TdAdministrators alone, no subscriber notification setting, one application settings row and one push notification settings row (both at their defaults). The administrator stays signed in, the administrator menu shown. Then the application domain restarts (`HttpRuntime.UnloadAppDomain` after 500 ms); at the next request the identity seed, which runs at every start (`TicketDesk.Web.Identity/Migrations/Configuration.cs`), in demo mode sets up staff@example.com and user@example.com again, each with its one role. Observed: after a visit to the ticket center, the three users are back.
- **Create, observed**: "Created"; the domain demo data set up again (all data removed first, the NullSoft project added, the 37 demo tickets in the Default project, ids going on: the first is 38); staff and regular demo users deleted and created again with the demo password (the administrator not, since a user is signed in); a subscriber notification setting with an e-mail destination for each of the three demo users when none exists.
- **The restart (DEV-21)**: the port runs in place, inside the same request, what the restart made happen: the start's seeds (the domain seed with ResetDemoDataOnStartup, the users' seed in demo mode), the memory cache cleared (the user display names, the only in-memory cache), the push notification settings signalled as changed, and the search index rebuilt from every ticket. The original's own search index is not rebuilt by its restart (only with ResetDemoDataOnStartup), so a search between the action and the next ticket save differs: that difference is DEV-21's, and no parity test searches after the actions.
- **F-26, demo mode**: the original's data management actions have no demo mode check: in demo mode an administrator may remove all data. Every refusal of demo mode was ported with its own item and is pinned there: the demo users on the sign-in page (P-004), the own profile and password (P-005), the administrator's edits of demo users (P-020), uploads (P-015), notifications (P-021, P-023), ResetDemoDataOnStartup and the demo seed at start (P-003). This item adds no refusal; its API test pins that demo mode does not refuse the actions, as on the original.
- **The signed-in administrator after "Remove"**: kept, with TdAdministrators only (any other role is lost with the roles), and still signed in: the port's session row is the user's and stays (the cascade removes only the other users' sessions).
- **Security (⚠️)**: both actions are POSTs under the origin check (DEV-7); a non-administrator is refused (403) by the API, and the page's refusal is P-004's `PageAuthorization`; an anonymous caller is P-004's fallback policy's (roadmap Class rulings).

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| `/admin/data-management/demo`, from the administrator menu's "Demo Data Management": title and header "Manage Demo Data", the actions "Remove Demo Data" and "Create Demo Data", no outcome | `TicketDesk/TicketDesk.Web.Client/Views/DataManagement/Demo.cshtml` | `DemoDataParityTests.The_demo_data_page_shows_its_header_and_its_two_actions` |
| Remove: "Removed"; no ticket, the Default project only, the four stock roles, the signed-in administrator alone and in TdAdministrators, no notification settings; the administrator stays signed in; the restart's demo seed then sets up the staff and regular users again | `TicketDesk/TicketDesk.Web.Client/Controllers/DataManagementController.cs`, `TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs:24-36`, `TicketDesk/TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs:25-50`, `TicketDesk/TicketDesk.PushNotifications/Migrations/DemoPushNotificationDataManager.cs:20-32` | `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` |
| Create: "Created" alone; the 37 demo tickets and the NullSoft project, the three demo users with their roles, a notification setting for each demo user | `TicketDesk/TicketDesk.Domain/Migrations/DemoDataManager.cs:38-121`, `TicketDesk/TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs:52-101`, `TicketDesk/TicketDesk.PushNotifications/Migrations/DemoPushNotificationDataManager.cs:33-101` | `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` |
| Administrators only: another user is refused both actions (the page's refusal is P-004's) | `TicketDesk/TicketDesk.Web.Client/Controllers/DataManagementController.cs` | `TicketDeskDataManagementApiTests.A_user_who_is_no_administrator_is_refused` (API only: the original's actions are pages, P-004 pins their refusal) |
| The restart, in place (DEV-21): the search index rebuilt from the tickets left, the user display names read again | `TicketDesk/TicketDesk.Web.Client/Controllers/DataManagementController.cs` | port only, DEV-21: `TicketDeskDataManagementApiTests.After_each_action_the_search_finds_only_the_tickets_left`, `TicketDeskDataManagementApiTests.Remove_forgets_the_display_names_of_the_users_removed` |

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `DemoDataParityTests.The_demo_data_page_shows_its_header_and_its_two_actions` | `TicketDeskDataManagementPageTests.The_page_shows_its_header_and_its_two_actions_and_no_outcome` | The page, its header and its two actions |
| `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` | `TicketDeskDataManagementApiTests.Remove_leaves_the_administrator_the_Default_project_and_the_stock_roles_and_the_demo_seed_runs_again` | Remove, and the restart's demo seed, DEV-21; a POST, DEV-7 |
| `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` | `TicketDeskDataManagementApiTests.Out_of_demo_mode_remove_leaves_the_administrator_alone` | Remove out of demo mode: the restart seeds no demo user, DEV-21 |
| `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` | `TicketDeskDataManagementApiTests.Create_sets_up_the_demo_tickets_users_and_notification_settings` | Create; a POST, DEV-7 |
| `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` | `TicketDeskDataManagementApiTests.An_action_from_another_origin_is_refused` | The origin check, DEV-7 |
| `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` | `TicketDeskDataManagementApiTests.A_user_who_is_no_administrator_is_refused` | Administrators only |
| `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` | `TicketDeskDataManagementApiTests.After_each_action_the_search_finds_only_the_tickets_left` | The index rebuilt in place, DEV-21 |
| `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` | `TicketDeskDataManagementApiTests.Remove_forgets_the_display_names_of_the_users_removed` | The memory cache cleared in place, DEV-21 |
| `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` | `TicketDeskDataManagementClientTests.Each_action_is_posted_to_its_route` | Each action posted to its route, DEV-7 |
| `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` | `DataManagementViewModelTests.A_failed_action_fails_the_page_and_shows_no_outcome` | A failed action shows the error page and no outcome |

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | Signed in as `admin@example.com`, open the administrator menu (the gears) and choose "Demo Data Management" | The "Manage Demo Data" page: the header "Manage Demo Data", the actions "Remove Demo Data" and "Create Demo Data", no outcome line |
| W-2 | On the demo data page, choose "Remove Demo Data"; then open the ticket center, then the user administration | "Removed" under the first action; the administrator stays signed in with the administrator menu; the ticket center lists no ticket; the user list shows the administrator, and the staff and regular demo users set up again by the restart's demo seed |
| W-3 | On the demo data page, choose "Create Demo Data"; then open the ticket center | "Created" under the second action, and no "Removed"; the ticket center lists the demo tickets again |
| W-4 | Signed in as `staff@example.com`, open `/admin/data-management/demo` | The access denied page (no administrator menu either) |

## Deviations

DEV-7, DEV-21

The page tests `TicketDeskDataManagementPageTests.Remove_asks_the_api_and_shows_removed` and `TicketDeskDataManagementPageTests.Create_asks_the_api_and_shows_only_created` pin the outcome lines on the page; they were red before the page existed, on the missing buttons (an index out of range).

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: DemoDataParityTests).
- **Seen red on the port**: `DemoDataParityTests.The_demo_data_page_shows_its_header_and_its_two_actions` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed Locator: Locator(".body-content .contentContainer h2") Expected: "Manage Demo Data" Timeout: 30000ms Error: element(s) not found; `DemoDataParityTests.Remove_leaves_the_signed_in_administrator_and_create_sets_up_the_demo_data_again` red because the page is missing: Locator.ClickAsync: Timeout 30000ms exceeded, waiting for Locator(".body-content .contentContainer > div > button").GetByText("Remove Demo Data"); `TicketDeskDataManagementPageTests.The_page_shows_its_header_and_its_two_actions_and_no_outcome` assertion failed: No elements were found that matches the selector '.contentContainer h2'; `TicketDeskDataManagementApiTests.Remove_leaves_the_administrator_the_Default_project_and_the_stock_roles_and_the_demo_seed_runs_again` assertion failed: removed.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskDataManagementApiTests.Out_of_demo_mode_remove_leaves_the_administrator_alone` assertion failed: removed.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskDataManagementApiTests.Create_sets_up_the_demo_tickets_users_and_notification_settings` assertion failed: created.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskDataManagementApiTests.A_user_who_is_no_administrator_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.Forbidden but was HttpStatusCode.NotFound; `TicketDeskDataManagementApiTests.After_each_action_the_search_finds_only_the_tickets_left` assertion failed: await SearchAsync(client, "K1") should be empty but had 1 item and was ["Test Ticket K1"]; `TicketDeskDataManagementApiTests.Remove_forgets_the_display_names_of_the_users_removed` assertion failed: await DisplayNamesAsync() should be ["Admin User", "HelpDesk User", "Regular User"] but was ["Regular User", "Admin User", "Morgan Diaz", "HelpDesk User"]; `TicketDeskDataManagementClientTests.Each_action_is_posted_to_its_route` assertion failed: (await manager.RemoveDemoDataAsync(CancellationToken.None)).Error should be null but was "missing"; `DataManagementViewModelTests.A_failed_action_fails_the_page_and_shows_no_outcome` assertion failed: Task should throw System.InvalidOperationException but did not; not seen red: DEV-7 keeps behaviour the port already has (`TicketDeskDataManagementApiTests.An_action_from_another_origin_is_refused`)
- **Item gate**: Verification green: roadmap item gate (integration tests: DemoDataParityTests, TicketDeskDataManagementApiTests, TicketDeskDataManagementPageTests, TicketDeskDataManagementClientTests).
- **Mutation**: mutation: score 62.5% (killed 40, survived 24, no coverage 0, timeout 0)

The Mutation line above is the first run's, as the committed evidence holds it. The first run scored 62.5%; the verify run of 2026-12-17 (job 01MA1P45, `--verify`) scored 79.7% (killed 51, survived 13), against the threshold 80%, with every aimed test below killing its mutant and the 13 survivors all in accepted classes (argument null guards, log messages only, and the one of Q-3). A later job (01MA1V6D, 2026-12-17) adds one more aimed test, `RemoveUsersHandlerTests.A_missing_command_is_refused_naming_the_argument` (Unit), on the null-guard survivor `RemoveUsersHandler.cs:24`: green at its first run and not seen red (T-2; the guard was not flipped by hand, T-4); the next verify's mutation run proves whether it kills that mutant. The same job adds two security cases to `TicketDeskDataManagementApiTests`, both green at their first run: `An_anonymous_caller_is_refused` (Remove and Create each answer 401 to an anonymous POST and leave the tickets as they were) and a Create row of `An_action_from_another_origin_is_refused` (403, the tickets as they were).

The first mutation check ran once (`--parallel 1`, base `812650c`, 2026-12-17 09:16-10:03) and exits red, its score below the threshold 80%: every survivor is classified in `mutation-P-025.md`, 12 by the class rulings (argument null guards; log messages only), 11 with an aimed test written after the run (`TicketDeskDataManagementApiTests`: `Remove_tells_the_notification_work_to_read_its_settings_again`, `Create_sets_up_no_notification_setting_for_a_demo_address_a_destination_holds`, `Out_of_demo_mode_create_sets_up_the_staff_and_regular_users`, `With_ResetDemoDataOnStartup_remove_ends_with_the_demo_data_again`; green at their first run, not seen red, T-2), 1 accepted with its reason (Q-3). A second run, which would prove the aimed tests kill their mutants, was not made: the job allows one.

Feature gate, once, 2026-12-17 10:07-10:30, on commit `4b45309`: "Verification green: feature gate (every Verification Command, every integration test)." Unit 507, Architecture 20, Integration 1107 (every parity test on the port, the new `DemoDataParityGroup` included), the format check without a change. The item gate's green run was before `dotnet format` changed whitespace only in two files; the feature gate ran the same tests after it.

## Review

- **Verdict**: PARITY, 2026-12-17, artifacts/P-025-parity-report.md
- **Walk-through**: 4 flows EQUIVALENT, 2026-12-17

The reviewer was started in the foreground with the item id only; it ran the reference gate (2 passed) and the item gate (20 passed), and walked W-1 to W-4 by hand on both applications in en-US (dates shown as 12/17/2026). It found no walk finding; it noted one console error on the port's pages, untraced, with nothing visible. The working tree was unchanged by the review.

The reviewer's full report, `artifacts/P-025-parity-report.md`, is not committed and is not in the checkout of job 01MA1V6D; the verdict and the walk record above are the build's own record of it, kept as written, with nothing added.

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

- **Q-1**: The original's demo push notification data (a subscriber setting and an e-mail destination per demo user) is made by its push notification seed at the first use of that context in demo mode (P-003 Q-3 gave it to P-021 and P-023), but no earlier item seeds it at the port's start; "Create Demo Data" makes it on the original. Recommended: P-025 makes it on "Create Demo Data", as the original's `CreateDemoData` does, and pins it with the parity test; the seed at start stays as it is (in demo mode no notification is queued, so a user sees nothing of it). Alternative: also seed it at the port's start in demo mode, as a repair of P-021 outside this item. Answered (Central, decision 01MA1P3X, 2026-12-17, under the owner's go): the recommended answer; the demo notification settings stay as built, made on "Create Demo Data", the start unchanged.
- **Q-2**: DEV-21 says the index is rebuilt "in the background"; the port rebuilds it inside the action's request, before the answer, so the page's "Removed" or "Created" comes once the search is right again. Recommended: keep it in the request (the demo data is 37 tickets; the outcome is the same, sooner); no change to DEV-21's decision. Answered (Central, decision 01MA1P3X, 2026-12-17, under the owner's go): the rebuild inside the request is accepted; the text of DEV-21 in `_port/deviations.md` and the roadmap row of P-025 now say the index is rebuilt inside the action's request, before the answer, in place of "in the background".
- **Q-3**: On a database without any project (every project deleted by hand), "Create Demo Data" on the original puts the demo tickets in the NullSoft project it has just added (`DemoDataManager.cs:43-44`, `Projects.First()`), while the port's seed first makes the Default project again (as a new database's seed does) and puts them there. The application itself never leaves the database without a project (neither action removes Default). Recommended: leave it, no deviation, since no user can reach it through the application; the mutation survivor it leaves (`DataManagementController.cs:56` Boolean) is accepted with this reason. Alternative: a Change deviation, or a repair that follows the original there. Answered (Central, decision 01MA1P3X, 2026-12-17, under the owner's go): the recommended answer; a database with no project at all is left as built, no deviation.
- **Q-4**: The mutation check ran once, as the job asked, and exits red on its score (62.5%, threshold 80%); eleven survivors have aimed tests written after the run that no second run has proven. Recommended: a verify job (roadmap Class rulings, porting BR-33) runs `node scripts/mutation-check.mjs --slice P-025 --base 812650c --evidence _port/items/P-025/ --verify --parallel 1` and confirms the aimed tests kill their mutants; until then the item is `ported` on Central's ruling of 2026-12-16 (a survivor with an aimed test does not hold the item). Alternative: hold P-025 `in progress` until a second run is green.

## Cost

- **Start**: 2026-12-17 08:56
- **End**: 2026-12-17 10:41
- **Elapsed**: 1h 45m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- **An action that restarts the original.** The original's `HttpRuntime.UnloadAppDomain` makes its start code run again at the next request (here the identity seed, which in demo mode brings the demo users back after "Remove"). Reading the action alone misses it; watching the original's database after the action and after one more request showed it. What the kit should change: `porting-dotnet-framework.md` § What to inventory could name `UnloadAppDomain` and a `Web.config` write as a restart whose start code is part of the behaviour.
- **A parity test that removes all data needs a start of its own.** The group of such a test gets its own fixture and collection (`DemoDataParityGroup`), as the registration group does, so no other parity test sees the changed database.
- **Two use cases on one unit of work.** Running the seed of the demo users twice in one request scope tracks the same rows twice; each use case of the action runs in a scope of its own, as the API's start runs its seeds.
