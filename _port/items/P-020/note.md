# Port note: P-020 User administration

## Item

- **Id**: P-020
- **Name**: User administration: paged user list with roles, edit display name, e-mail, roles and lock, delete, create a user with roles; the administrator's own role kept, the pending role dropped when another is chosen, demo users protected in demo mode
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs`
`TicketDesk/TicketDesk.Web.Client/Views/UserAdministration/`
`TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/admin-edit-user.js`
`TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/admin-users.js`
`TicketDesk/TicketDesk.Web.Client/Models/AccountViewModel.cs`
`TicketDesk/TicketDesk.Web.Client/Models/UserViewModel.cs`
`TicketDesk/TicketDesk.Web.Identity/Model/TicketDeskUser.cs`
`TicketDesk/TicketDesk.Web.Identity/TicketDeskUserManager.cs`
`TicketDesk/TicketDesk.Localization/Views/UserAdministration/`

## Target paths

`src/Contracts/Users/` (UserAdministrationContracts.cs until it was split one type per file, 2026-12-17)
`src/Application/Users/Domain/UserAccountRules.cs`
`src/Application/Users/Domain/` (UsersDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Users/Infrastructure/` (UsersInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Application/Users/Handlers/UpdateUserAccount/UpdateUserAccountHandler.cs`
`src/Application/Users/Handlers/DeleteUser/DeleteUserHandler.cs`
`src/Application/Users/Handlers/CreateUser/CreateUserHandler.cs`
`src/Application/Users/Queries/GetUserList/GetUserListQuery.cs`
`src/Application/Users/Queries/GetUserEdit/GetUserEditQuery.cs`
`src/Host/TicketDesk/Api/Controllers/UserAdministrationController.cs`
`src/Host/TicketDesk/Client/ClientRegistration.cs`
`src/Host/TicketDesk/Client/Users/UserAdministrationServiceDelegate.cs`
`src/Host/TicketDesk/Client/Users/` (UserAdministrationViewModels.cs until it was split one type per file, 2026-12-17)
`src/Host/TicketDesk/Client/Users/Pages/UsersPage.razor`
`src/Host/TicketDesk/Client/Users/Pages/UsersPage.razor.cs`
`src/Host/TicketDesk/Client/Users/Pages/NewUserPage.razor`
`src/Host/TicketDesk/Client/Users/Pages/NewUserPage.razor.cs`
`src/Host/TicketDesk/Client/Users/Pages/EditUserPage.razor`
`src/Host/TicketDesk/Client/Users/Pages/EditUserPage.razor.cs`
`src/Host/TicketDesk/Client/wwwroot/js/admin-edit-user.js`
`src/Test/Integration/Parity/UserAdministrationParityTests.cs`
`src/Test/Integration/Users/TicketDeskUserAdministrationApiTests.cs`
`src/Test/Integration/Users/TicketDeskUserAdministrationPageTests.cs`
`src/Test/Unit/Users/UserAdministrationTests.cs`

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| `/admin/users`, from the administrator menu's "Manage Users": title "User Management", legend "Manage User Accounts", the columns User, Roles, Status; each user as "display name (user name)" linking to `/admin/user/{id}`, ordered by display name; their roles' display names; an open lock, or a closed one while a lock holds short of the largest date; 25 users a page, the pager showing another page in place; the "New User" link to `/admin/new` | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:40-55`, `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:224-238`, `TicketDesk/TicketDesk.Web.Client/Views/UserAdministration/` | `UserAdministrationParityTests.The_list_shows_each_user_with_roles_and_status` |
| A new user: the form (user name, e-mail address, password and its confirmation, display name) with the register form's rules; created under Identity 2's user validator with the default new user roles of the security settings and e-mail notification settings on their address and name; back to the list | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:174-222` | `UserAdministrationParityTests.A_new_user_is_created_with_the_default_roles_and_listed` |
| A new user whose user name and e-mail address another user has is refused with "Name … is already taken." and "Email '…' is already taken.", the form shown again | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:188-221`, `TicketDesk/TicketDesk.Web.Identity/TicketDeskUserManager.cs` | `UserAdministrationParityTests.A_new_user_with_a_taken_name_and_email_is_refused` |
| A user's page, title "Edit User Account", legend "Manage user account": the user name, e-mail address and display name, Locked and Disabled, the roles as select2 choices, every role offered, the role descriptions behind the info button, Delete, Save and "Back to users"; a user who does not exist goes to the list | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:88-102`, `TicketDesk/TicketDesk.Web.Client/Models/AccountViewModel.cs:63-100` | `UserAdministrationParityTests.A_row_opens_the_users_account` |
| In demo mode an account whose new e-mail address ends in `@example.com` is not changed: "Unable to change profile details for demo user.", the form keeping what was typed | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:116-120` | `UserAdministrationParityTests.A_demo_user_is_not_changed_in_demo_mode` |
| A save changes the user name, e-mail address and display name, locks the account for five minutes, and takes Pending Approval out when another role is chosen (on the page as soon as it is chosen, and again at the save); back to the list | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:122-160`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/admin-edit-user.js` | `UserAdministrationOutOfDemoParityTests.A_save_changes_the_account_locks_it_and_replaces_the_pending_role` |
| Disabled locks until the largest date; read back from the `datetime` column that end falls short of it, so the list shows a closed lock and the page shows Locked, not Disabled | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:284-309`, `TicketDesk/TicketDesk.Web.Client/Models/AccountViewModel.cs:63-100` | `UserAdministrationOutOfDemoParityTests.Disabling_an_account_locks_it_without_end` |
| The signed-in administrator's own Administrator role is never taken away | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:144-148` | `UserAdministrationOutOfDemoParityTests.The_administrator_keeps_their_own_administrator_role` |
| Another user's Administrator role is taken away | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:142-153` | `UserAdministrationOutOfDemoParityTests.Another_users_administrator_role_is_taken_away` |
| A save with a user name and e-mail address another user has is refused with both messages; the form keeps what was typed and nothing of it is stored (a lock changed in the same save stays changed, as the original commits it first) | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:122-171`, `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:240-251` | `UserAdministrationOutOfDemoParityTests.A_save_with_a_taken_name_and_email_is_refused` |
| The delete asks in its dialog, deletes the user with their roles and goes to the list | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:57-86` | `UserAdministrationOutOfDemoParityTests.A_user_is_deleted` |
| The signed-in administrator's own delete is not done: their page shows again, without a message (the original's message is lost in its redirect) | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:68-73` | `UserAdministrationOutOfDemoParityTests.The_administrator_cannot_delete_themselves` |
| Identity 2's other refusals at a save: an empty user name or e-mail address, an address that is no address, a lock on an account without lockout ("Lockout is not enabled for this user."), an empty display name; a lock left as it was keeps its end, an unlock clears it | `TicketDesk/TicketDesk.Web.Identity/TicketDeskUserManager.cs`, `TicketDesk/TicketDesk.Web.Identity/Model/TicketDeskUser.cs` | `UserAdministrationTests.An_account_is_checked_as_identitys_user_validator_checks_it`, `TicketDeskUserAdministrationApiTests.A_lock_on_an_account_without_lockout_is_refused` (in-process only: the demo data has no such account and the rest are the validator's cases) |
| Administrators only: a help desk user and an internal user are refused every route (the pages' refusal is P-004's, pinned there) | `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:23` | `TicketDeskUserAdministrationApiTests.A_user_who_is_no_administrator_is_refused` (API only, as P-018's and P-019's) |

The edit page reads the stored lock end as the server's local time (`DateTime.ToUniversalTime` on the value EF6 reads back without a kind, `Models/AccountViewModel.cs`), as the original does: on a server east of UTC a fresh five-minute lock shows unticked on the page, while the list, which compares the stored value directly, shows it locked. The port keeps that reading (`UserAccountRules.OnEditPage`, the API's local time zone), pinned by `UserAdministrationTests.The_edit_page_reads_the_stored_end_as_local_time`; see Q-1.

The original's user display cache (inventory X-16, `UserDisplayInfoCache`) has no counterpart: the port reads users from the database on every request, so nothing is cleared after a change.

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `UserAdministrationParityTests.The_list_shows_each_user_with_roles_and_status` | `TicketDeskUserAdministrationPageTests.The_list_shows_each_user_with_roles_and_lock` | The list with names, roles, locks, pager and the new user link |
| `UserAdministrationParityTests.A_new_user_is_created_with_the_default_roles_and_listed` | `TicketDeskUserAdministrationApiTests.A_new_user_gets_the_default_roles_and_email_notification_settings` | A new user with the default roles and notification settings, a JSON request (DEV-7) |
| `UserAdministrationParityTests.A_new_user_with_a_taken_name_and_email_is_refused` | `TicketDeskUserAdministrationApiTests.A_new_user_with_a_taken_name_and_email_is_refused` | The new user's refusal with Identity 2's messages |
| `UserAdministrationParityTests.A_row_opens_the_users_account` | `TicketDeskUserAdministrationPageTests.The_edit_page_shows_the_account_and_starts_the_roles_list` | A user's page |
| `UserAdministrationParityTests.A_demo_user_is_not_changed_in_demo_mode` | `TicketDeskUserAdministrationApiTests.In_demo_mode_a_demo_users_account_is_refused` | Demo users protected in demo mode |
| `UserAdministrationOutOfDemoParityTests.A_save_changes_the_account_locks_it_and_replaces_the_pending_role` | `TicketDeskUserAdministrationApiTests.A_save_changes_the_account_locks_it_and_replaces_the_pending_role` | The save of names, lock and roles, Pending Approval dropped, a JSON request (DEV-7) |
| `UserAdministrationOutOfDemoParityTests.Disabling_an_account_locks_it_without_end` | `TicketDeskUserAdministrationApiTests.A_save_that_disables_the_account_locks_it_until_the_end_of_time` | Disabled, and how it reads back |
| `UserAdministrationOutOfDemoParityTests.The_administrator_keeps_their_own_administrator_role` | `TicketDeskUserAdministrationApiTests.The_administrator_keeps_their_own_administrator_role` | One's own Administrator role kept |
| `UserAdministrationOutOfDemoParityTests.Another_users_administrator_role_is_taken_away` | `TicketDeskUserAdministrationApiTests.Another_users_administrator_role_is_taken_away` | Another's Administrator role taken away |
| `UserAdministrationOutOfDemoParityTests.A_save_with_a_taken_name_and_email_is_refused` | `TicketDeskUserAdministrationApiTests.A_save_with_a_taken_name_and_email_is_refused_and_the_lock_stays_changed` | The save's refusal, the typed values kept |
| `UserAdministrationOutOfDemoParityTests.A_user_is_deleted` | `TicketDeskUserAdministrationPageTests.The_delete_asks_first_then_deletes_and_goes_to_the_list` | The delete, a JSON request (DEV-7) |
| `UserAdministrationOutOfDemoParityTests.The_administrator_cannot_delete_themselves` | `TicketDeskUserAdministrationPageTests.A_refused_delete_shows_the_users_page_again` | One's own account not deleted |

The other in-process tests were red in the same run before the port's code (assertion failures, or for a few API tests the 404 of the missing route read as JSON): the rest of `TicketDeskUserAdministrationApiTests`, `TicketDeskUserAdministrationPageTests` and the 47 rows of `UserAdministrationTests` (each an assertion failure on the stubbed rules, `UserAccountRules.Validate(...) should be [...] but was []`). Two were green before the code and are not seen red (T-2): `TicketDeskUserAdministrationClientTests.Each_call_goes_to_its_route_and_its_answer_is_read`, since the service delegate and the Refit registration it proves were written with the stubs (pass-through wiring); `TicketDeskUserAdministrationApiTests.A_save_of_a_user_who_does_not_exist_is_not_found`, whose 404 the missing route also gave. The mutation check is their proof.

Nine tests were written after the code, for the first mutation run's survivors and uncovered lines (88.2%, 11 without coverage), and were not seen red (T-2); the following mutation runs are their proof: `UserRolesEditorTests.Disposing_the_started_editor_releases_its_module_once` and `UserRolesEditorTests.The_roles_are_read_no_more_once_released` (a stand-in for the browser module, as the owner ruled for P-012 and P-019), `TicketDeskUserAdministrationPageTests.The_info_button_shows_and_hides_the_role_descriptions`, `TicketDeskUserAdministrationPageTests.The_roles_list_starts_once_for_each_reading_of_the_user`, `TicketDeskUserAdministrationPageTests.An_account_shown_unlocked_has_no_unlock_hint`, `TicketDeskUserAdministrationPageTests.A_delete_goes_to_the_list_without_reading_the_user_again`, `TicketDeskUserAdministrationApiTests.The_list_refuses_a_page_before_the_first`, `TicketDeskUserAdministrationApiTests.A_new_user_whose_default_role_does_not_exist_fails_and_is_not_stored`, and, for the second run's survivor at `GetUserListQuery.cs:39`, `TicketDeskUserAdministrationApiTests.The_list_gives_a_users_roles_in_the_order_of_the_role_tables_key`. The second run gave 97.7% (4 survivors), the third, after the role-order test, 97.1% (5 survivors): the third kills the role-order mutant and the missing-role one, and leaves two more null guards (accepted as a class, BR-33) and one equivalent lookup; the evidence holds the third run. With them the production code changed without changing behaviour: fallbacks no input reaches were taken out (`?? string.Empty` on values the controller or the validator already settle, the custom message of a missing role, whose exception text never reaches the caller) and the new user's refusal branch returns first.

Four tests changed after their red run, for the harness, not the behaviour: the reference gate showed the original keeps the posted values on a refused save (MVC's helpers read the model state) and reads a disabled account back as locked, so `UserAdministrationParityTests.A_demo_user_is_not_changed_in_demo_mode`, `UserAdministrationOutOfDemoParityTests.A_save_with_a_taken_name_and_email_is_refused` and `UserAdministrationOutOfDemoParityTests.Disabling_an_account_locks_it_without_end` were corrected to the original before the port's red run, and the restore SQL tolerates the original's notification tables not existing yet; `TicketDeskUserAdministrationPageTests` types into the new user form with input events (the form's fields bind on input), `TicketDeskUserAdministrationApiTests` sets the fixture's clock to the real time (its locks are compared with `GETUTCDATE`), and `TicketDeskUserAdministrationApiTests.A_user_is_deleted_with_their_roles` deletes a user it inserts (a deleted demo user cannot be put back by the restore).

The mutation evidence was repaired on 2026-12-14 (job 01M9TSPAXR9GQGHD7TJ4PBMM9Q, after verify 01M9TPDQ found three runs on the same code giving three results). The cause was in the test harness, not the code: Stryker.NET runs mutants side by side in test processes of its own, and `ApiFixture` named a test class's database by the class alone, so each process dropped and re-created the database under another's running tests; the failures counted as kills, of mutants no test can kill (the null guard at `UpdateUserAccountHandler.cs:32`, killed by 11 save tests) and of mutants the tests do not observe. Two runs with `--parallel 1` before the repair still disagreed (98.8%, 2 survivors; 98.3%, 3 survivors, another set). `ApiFixture` now ends the database's name with the test process's id. The honest run then gave 89% (19 survivors); four aimed tests were added for the four that a test can observe, written after the code and not seen red (T-2), the mutation runs being their proof: `TicketDeskUserAdministrationApiTests.The_list_of_exactly_25_users_is_one_page` (`GetUserListQuery.cs:49`, the page count's rounding), `TicketDeskUserAdministrationApiTests.The_edit_page_gives_a_users_roles_and_every_role_in_the_order_of_the_role_tables_key` (`GetUserEditQuery.cs:27`, the roles' order, and `:44`, `Any` to `All` for a user with two roles), and the row `2026-12-14T12:00:00` of `UserAdministrationTests.The_edit_page_reads_the_stored_end_as_local_time` (`UserAccountRules.cs:63`, a lock that ends now is not held, as the original's `>` at `Models/AccountViewModel.cs:73`). `TicketDeskUserAdministrationApiTests.A_user_with_only_the_pending_role_is_refused` adds the Pending Approval role to the refused cases (the original's `TdAuthorize(Roles = "TdAdministrators")` at `Controllers/UserAdministrationController.cs:23`; on the original, `SignInParityTests.Each_role_opens_the_pages_its_role_lists_allow_and_goes_to_access_denied_for_the_others` already sends `TdPendingUsers` from `admin/users` to access denied); it was green on its first run, the port already refusing it. Two runs after the repair agree exactly: 91.3%, the same 15 survivors, 11 null guards (BR-33) and 4 equivalent role lookups.

## Flows

All in demo mode (the reference run's Reset `--demo` and Start; the port's Human check with `--demo`), signed in as `admin@example.com` unless the flow says otherwise. W-7 changes the administrator's e-mail address: put it back (W-7 again with `admin@example.com`, or the Reset) before the next flow.

| # | Flow | Outcome |
|---|---|---|
| W-1 | Open the administrator menu (the gears) and choose "Manage Users" | The user list: Admin User (admin@example.com) Administrator, HelpDesk User (staff@example.com) Help Desk Staff, Regular User (user@example.com) Internal User, each with an open lock; one page; a "New User" button |
| W-2 | On the list click "New User", fill `morgan.diaz`, `morgan.diaz@example.org`, password `Secret-12` twice, display name `Morgan Diaz`, click Create | The list, with Morgan Diaz (morgan.diaz) between HelpDesk User and Regular User, role Pending Approval |
| W-3 | On "New User" fill `staff@example.com` as user name and e-mail address, a password twice, a display name, click Create; then click Create with the form empty | "Name staff@example.com is already taken." and "Email 'staff@example.com' is already taken." above the form; then the required-field messages |
| W-4 | On the list click HelpDesk User (staff@example.com), change the display name, click Save | The user's page again with "Unable to change profile details for demo user." and the typed display name; nothing stored |
| W-5 | Open Morgan Diaz (from W-2), click the info button by the roles (the descriptions show, again to hide them), change the user name, e-mail address (`@example.org`) and display name, tick Locked, type `Help` in the roles and press Enter | Pending Approval leaves the roles as soon as Help Desk Staff is chosen; after Save, the list shows the new names, Help Desk Staff and a closed lock |
| W-6 | Open the user of W-5, untick Locked, tick Disabled, Save; open the user again | The list shows a closed lock; the page shows Locked ticked, Disabled not, with an "(unlock at: …)" hint at the end of the year 9999 |
| W-7 | Open Admin User, change the e-mail address to `admin@example.org`, remove the Administrator choice, Save | The list: Admin User keeps Administrator |
| W-8 | Open the user of W-5, click Delete, then Cancel; click Delete again and confirm | The dialog closes without a delete; then the list without that user |
| W-9 | Open Admin User, click Delete and confirm | Admin User's page again, no message; the user stays |
| W-10 | Signed in as `staff@example.com`, open `/admin/users`, `/admin/new` and `/admin/user/64165817-9cb5-472f-8bfb-6a35ca54be6a` | The access denied page each time |

## Deviations

DEV-7

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: UserAdministrationParityTests, UserAdministrationOutOfDemoParityTests).
- **Seen red on the port**: `UserAdministrationParityTests.The_list_shows_each_user_with_roles_and_status` red because the page is missing: Expect(page).ToHaveTitleAsync(expected) failed, Expected pattern: /User Management/, Received string: "TicketDesk"; `UserAdministrationParityTests.A_new_user_is_created_with_the_default_roles_and_listed` red because the page is missing: Locator.ClickAsync: Timeout 30000ms exceeded, waiting for Locator("main a.btn-primary"); `UserAdministrationParityTests.A_new_user_with_a_taken_name_and_email_is_refused` red because the page is missing: Locator.FillAsync: Timeout 30000ms exceeded, waiting for Locator("#UserName"); `UserAdministrationParityTests.A_row_opens_the_users_account` red because the page is missing: Locator.ClickAsync: Timeout 30000ms exceeded, waiting for Locator("main table tr.clickable td:first-child a").GetByText("HelpDesk User (staff@example.com)"); `UserAdministrationParityTests.A_demo_user_is_not_changed_in_demo_mode` red because the page is missing: Expect(Locator("#User_DisplayName")).ToHaveValueAsync failed, element(s) not found; `UserAdministrationOutOfDemoParityTests.A_save_changes_the_account_locks_it_and_replaces_the_pending_role` red because the page is missing: Locator.FillAsync: Timeout 30000ms exceeded, waiting for Locator("#UserName"); `UserAdministrationOutOfDemoParityTests.Disabling_an_account_locks_it_without_end` red because the page is missing: Expect(Locator("#User_DisplayName")).ToHaveValueAsync failed, element(s) not found; `UserAdministrationOutOfDemoParityTests.The_administrator_keeps_their_own_administrator_role` red because the page is missing: Expect(Locator("#userroles + .select2-container li.select2-selection__choice .select2-selection__choice__display")).ToHaveTextAsync failed, Expected: ["Administrator"], Received: []; `UserAdministrationOutOfDemoParityTests.Another_users_administrator_role_is_taken_away` red because the page is missing: Expect(Locator("#userroles + .select2-container li.select2-selection__choice .select2-selection__choice__display")).ToHaveCountAsync failed, Expected: 2, Received: 0; `UserAdministrationOutOfDemoParityTests.A_save_with_a_taken_name_and_email_is_refused` red because the page is missing: Expect(Locator("#User_DisplayName")).ToHaveValueAsync failed, element(s) not found; `UserAdministrationOutOfDemoParityTests.A_user_is_deleted` red because the page is missing: Locator.FillAsync: Timeout 30000ms exceeded, waiting for Locator("#UserName"); `UserAdministrationOutOfDemoParityTests.The_administrator_cannot_delete_themselves` red because the page is missing: Expect(Locator("#User_DisplayName")).ToHaveValueAsync failed, Expected: "Admin User", element(s) not found; `TicketDeskUserAdministrationPageTests.The_list_shows_each_user_with_roles_and_lock` assertion failed: The assertion did not pass within the timeout period, no row on the page; `TicketDeskUserAdministrationApiTests.A_new_user_gets_the_default_roles_and_email_notification_settings` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskUserAdministrationApiTests.A_new_user_with_a_taken_name_and_email_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.BadRequest but was HttpStatusCode.NotFound; `TicketDeskUserAdministrationPageTests.The_edit_page_shows_the_account_and_starts_the_roles_list` assertion failed: The assertion did not pass within the timeout period, no element matches '#User_UserName'; `TicketDeskUserAdministrationApiTests.In_demo_mode_a_demo_users_account_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.BadRequest but was HttpStatusCode.NotFound; `TicketDeskUserAdministrationApiTests.A_save_changes_the_account_locks_it_and_replaces_the_pending_role` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskUserAdministrationApiTests.A_save_that_disables_the_account_locks_it_until_the_end_of_time` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskUserAdministrationApiTests.The_administrator_keeps_their_own_administrator_role` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskUserAdministrationApiTests.Another_users_administrator_role_is_taken_away` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskUserAdministrationApiTests.A_save_with_a_taken_name_and_email_is_refused_and_the_lock_stays_changed` assertion failed: response.StatusCode should be HttpStatusCode.BadRequest but was HttpStatusCode.NotFound; `TicketDeskUserAdministrationPageTests.The_delete_asks_first_then_deletes_and_goes_to_the_list` assertion failed: The assertion did not pass within the timeout period, no delete link on the page; `TicketDeskUserAdministrationPageTests.A_refused_delete_shows_the_users_page_again` assertion failed: The assertion did not pass within the timeout period, no delete link on the page
- **Item gate**: Verification green: roadmap item gate (integration tests: UserAdministrationParityTests, UserAdministrationOutOfDemoParityTests, TicketDeskUserAdministrationApiTests, TicketDeskUserAdministrationPageTests, TicketDeskUserAdministrationClientTests).
- **Mutation**: mutation: score 91.3% (killed 157, survived 15, no coverage 0, timeout 0)

## Review

- **Verdict**: PARITY, 2026-12-14, artifacts/P-020-parity-report.md
- **Walk-through**: 10 flows EQUIVALENT, 2026-12-14

## Questions

| # | Question | Answer |
|---|---|---|
| Q-1 | The original's edit page reads the stored lock end as the server's local time, so on a server east of UTC a fresh lock shows unticked, and a save of that page then unlocks the account. Keep it, as ported, or propose a deviation that reads the end as UTC? | Recommended: keep it as ported (parity, no deviation); the port runs its API on Azure App Service in UTC, where the reading is right. Open for the owner; nothing waits on it |

## Cost

- **Start**: 2026-12-14 14:32
- **End**: 2026-12-14 17:20
- **Elapsed**: 2h 48m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A parity test that saves a form which the original shows again on a refusal must expect the posted values, not the stored ones: ASP.NET MVC's HTML helpers read the model state's attempted values before the model, so a controller that "re-reads the user" still shows what was typed.
- The mutation check's evidence reproduces only when no two test processes share state: Stryker.NET runs its own test processes side by side inside one run, which `--parallel 1` does not stop, so a test database named per class alone (or per lane) is dropped under running tests, and the false failures count as kills. Name it per test process too, and accept evidence only when two runs in a row give the same survivors.
- A value the original writes as `DateTime.MaxValue` into a SQL Server `datetime` column reads back as 23:59:59.997 and no longer equals the largest date; a rule that compares with it ("disabled") then fails on the original, and the port keeps that only by storing into the same column type.
