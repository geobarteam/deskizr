# Port note: P-006 Self-registration: the register page when RegisterEnabled, the default new user roles (always TdPendingUsers), signed in afterwards, the e-mail notification settings created

## Item

- **Id**: P-006
- **Name**: Self-registration: the register page when RegisterEnabled, the default new user roles (always TdPendingUsers), signed in afterwards, the e-mail notification settings created
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:54-112` (the page and its post), `TicketDesk/TicketDesk.Web.Client/Views/User/Register.cshtml`, `TicketDesk/TicketDesk.Web.Client/Models/UserViewModel.cs:20-47`

`TicketDesk/TicketDesk.Web.Client/Views/User/Signin.cshtml:59-66` and `TicketDesk/TicketDesk.Web.Client/Views/Shared/_UserMenu.cshtml:36-43` (the links to the page while registration is on), `TicketDesk/TicketDesk.Web.Client/App_Start/ApplicationConfig.cs`, `TicketDesk/TicketDesk.Web.Client/Web.config:34-35` (RegisterEnabled, off as committed)

`TicketDesk/TicketDesk.Web.Identity/TicketDeskUserManager.cs:50-72` (the user validator: a user name and an e-mail address used once; lockout on by default)

`TicketDesk/TicketDesk.Domain/Model/ApplicaitonSettingsModel/ApplicationSecuritySetting.cs:9-57` (the default new user roles, always with TdPendingUsers), `TicketDesk/TicketDesk.Domain/TdDomainContext.cs:161-176`

The resources: `TicketDesk/TicketDesk.Localization/Views/User/Register.resx`, `TicketDesk/TicketDesk.Localization/Views/User/SignIn.resx`, `TicketDesk/TicketDesk.Localization/Models/Strings.resx`, `TicketDesk/TicketDesk.Localization/Validation.resx`

The original as it runs: the reference run's Reset with demo data and its Start with `--register` (new with this item), walked in a browser on 2026-12-12 (the page, the form's rules in the browser, a taken user name and e-mail address, a registration, and the user's row, role and notification settings read in the database).

## Target paths

API: `src/Host/TicketDesk/Api/Controllers/AuthController.cs` (`POST /api/auth/register`, public; `GET /api/auth/sign-in-options` also says whether registration is on, from `TicketDesk:RegisterEnabled`), `src/Host/TicketDesk/Api/ApiErrorMapping.cs` (`ToFormResult`: each line of an invalid error a message of the form)

Application: `src/Application/Users/Handlers/RegisterUser/RegisterUserHandler.cs`, `src/Application/Users/Domain/` (UsersDomain.cs until it was split one type per file, 2026-12-17) (`NewUserRoles`, the repository's security settings and notification settings), `src/Application/Users/Infrastructure/` (UsersInfrastructure.cs until it was split one type per file, 2026-12-17)

Contracts: `src/Contracts/Users/` (AuthContracts.cs until it was split one type per file, 2026-12-17) (the form `Register` with the original's annotations, the command `RegisterUser`, `SignInOptionsDto.RegisterEnabled`, `IAuthApi.RegisterAsync`)

Client: `src/Host/TicketDesk/Client/Users/Pages/RegisterPage.razor`, `src/Host/TicketDesk/Client/Users/Pages/RegisterPage.razor.cs`, `src/Host/TicketDesk/Client/Users/RegisterViewModel.cs`, `src/Host/TicketDesk/Client/Users/AuthServiceDelegate.cs`, `src/Host/TicketDesk/Client/Users/SignInViewModel.cs`, `src/Host/TicketDesk/Client/Shared/LayoutViewModel.cs`, `src/Host/TicketDesk/Client/Shared/TicketDeskSettings.cs`, `src/Host/TicketDesk/Client/wwwroot/appsettings.json`, `src/Host/TicketDesk/Client/ClientRegistration.cs`

Harness: `_port/reference/start.mjs` (`--register`), `_tools/port.mjs` (`start --register`), `src/Test/Integration/Parity/ParityFixture.cs` (`RegistrationParityFixture`, `RegistrationParityGroup`), `src/Test/Integration/Parity/ParitySelectors.cs`

Tests: `src/Test/Integration/Parity/RegisterParityTests.cs`, `src/Test/Integration/Users/TicketDeskRegisterApiTests.cs`, `src/Test/Integration/Users/TicketDeskRegisterPageTests.cs`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| While registration is off (as both applications are configured) the register page goes home | `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:56-66` | `RegisterOffParityTests.With_registration_off_the_register_page_goes_home` |
| While it is on, the sign-in page links to the page ("Register as a new user") and the account menu of an anonymous visitor has "Register" before "Sign In" | `TicketDesk/TicketDesk.Web.Client/Views/User/Signin.cshtml:61-65`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_UserMenu.cshtml:38-42` | `RegisterParityTests.The_sign_in_page_and_the_account_menu_link_to_the_register_page` |
| The register page: title "Register", legend "Register for a new user account", header "Account Details", the labels Username, Email, Password, Confirm password, Display Name, two password fields, the button "Register", the link "Login with an existing account" to sign-in | `TicketDesk/TicketDesk.Web.Client/Views/User/Register.cshtml` | `RegisterParityTests.The_register_page_shows_its_form` |
| The form's rules, checked before anything is posted, in the summary in the order of the fields: each field but the confirmation required, the e-mail address valid, the password at least 6 characters, the confirmation equal to it, the user name and display name at most 100 characters | `TicketDesk/TicketDesk.Web.Client/Models/UserViewModel.cs:20-47` | `RegisterParityTests.Register_names_each_field_its_form_refuses` |
| A user name or an e-mail address another user has (whatever the case) is refused: "Name … is already taken.", then "Email '…' is already taken."; the password fields emptied, the other fields kept, nobody added | `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:77-111`, `TicketDesk/TicketDesk.Web.Identity/TicketDeskUserManager.cs:52-56` | `RegisterParityTests.A_taken_user_name_and_email_address_are_refused_and_the_passwords_emptied` |
| A registration adds the user (nothing confirmed, lockout on), in the default new user roles, always with TdPendingUsers, signs them in for the browser session and goes home, where the account menu names them; the user gets e-mail notification settings on their address and name | `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:76-105`, `TicketDesk/TicketDesk.Domain/Model/ApplicaitonSettingsModel/ApplicationSecuritySetting.cs:11-52` | `RegisterParityTests.Registering_adds_a_pending_user_signs_them_in_and_gives_them_email_notifications`; the settings' other roles in process |
| While registration is off a post is refused, as the page is (DEV-9; the original's post does not check it) | `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:68-72` | none: on the port only, in process (`TicketDeskRegisterApiTests.While_registration_is_off_a_registration_is_refused`), as DEV-9 says |

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `RegisterOffParityTests.With_registration_off_the_register_page_goes_home` | `TicketDeskRegisterPageTests.With_registration_off_the_register_page_goes_home` | Home while registration is off |
| `RegisterOffParityTests.With_registration_off_the_register_page_goes_home` | `TicketDeskRegisterApiTests.While_registration_is_off_a_registration_is_refused` | The post refused while registration is off, DEV-9 |
| `RegisterParityTests.The_sign_in_page_and_the_account_menu_link_to_the_register_page` | `TicketDeskRegisterApiTests.The_sign_in_options_say_whether_registration_is_on` | The API's setting, which the client reads |
| `RegisterParityTests.The_sign_in_page_and_the_account_menu_link_to_the_register_page` | `TicketDeskRegisterPageTests.The_sign_in_page_links_to_the_register_page_while_registration_is_on` | The sign-in page's link |
| `RegisterParityTests.The_sign_in_page_and_the_account_menu_link_to_the_register_page` | `TicketDeskRegisterPageTests.The_account_menu_of_an_anonymous_visitor_links_to_the_register_page_while_registration_is_on` | The account menu's link |
| `RegisterParityTests.The_register_page_shows_its_form` | `TicketDeskRegisterPageTests.The_register_page_shows_its_form` | The register page |
| `RegisterParityTests.Register_names_each_field_its_form_refuses` | `TicketDeskRegisterPageTests.The_form_names_each_field_it_refuses_in_the_order_of_the_fields_and_sends_nothing` | The form's rules on the page |
| `RegisterParityTests.Register_names_each_field_its_form_refuses` | `TicketDeskRegisterApiTests.A_form_the_rules_refuse_answers_400_with_each_message` | The same rules on the API |
| `RegisterParityTests.A_taken_user_name_and_email_address_are_refused_and_the_passwords_emptied` | `TicketDeskRegisterApiTests.A_taken_user_name_or_email_address_is_refused` | A taken user name or e-mail address, whatever the case |
| `RegisterParityTests.A_taken_user_name_and_email_address_are_refused_and_the_passwords_emptied` | `TicketDeskRegisterPageTests.A_refusal_shows_the_apis_messages_empties_the_passwords_and_keeps_the_rest` | The refusal shown, the passwords emptied |
| `RegisterParityTests.A_taken_user_name_and_email_address_are_refused_and_the_passwords_emptied` | `TicketDeskRegisterPageTests.An_api_that_cannot_be_reached_is_named_in_the_summary` | The API out of reach, named in the summary |
| `RegisterParityTests.Registering_adds_a_pending_user_signs_them_in_and_gives_them_email_notifications` | `TicketDeskRegisterApiTests.A_registration_adds_the_user_signs_them_in_for_the_browser_session_and_adds_email_notifications` | The user, the session for the browser session, the notification settings |
| `RegisterParityTests.Registering_adds_a_pending_user_signs_them_in_and_gives_them_email_notifications` | `TicketDeskRegisterApiTests.The_new_user_gets_the_default_new_user_roles_and_always_the_pending_role` | The default new user roles, always TdPendingUsers |
| `RegisterParityTests.Registering_adds_a_pending_user_signs_them_in_and_gives_them_email_notifications` | `TicketDeskRegisterPageTests.A_registration_signs_the_new_user_in_and_goes_home` | Signed in, home |

## Flows

Both applications started with registration on: the original by the reference run's Reset (`node _port/reference/reset.mjs --demo`) and `node _port/reference/start.mjs --register`; the port by `node _tools/port.mjs reset` and `node _tools/port.mjs start --demo --register`. W-5 needs them started as configured, without `--register`.

| # | Flow | Outcome |
|---|---|---|
| W-1 | An anonymous visitor opens Sign In from the account menu; then opens the account menu again and clicks Register | The sign-in page's footer has the link "Register as a new user" to `/user/register`; the account menu lists "Register" then "Sign In"; Register opens the register page |
| W-2 | On the register page the visitor presses Register with every field empty; then types `p006-walk`, `not-an-address`, `abc`, `abd`, `Walker` and presses Register again | The page with its five labelled fields and the link "Login with an existing account"; the summary "The Username field is required.", "The Email field is required.", "The Password field is required.", "The Display Name field is required."; then "The Email field is not a valid e-mail address.", "The Password must be at least 6 characters long.", "The password and confirmation password do not match."; nothing posted, still the register page |
| W-3 | The visitor types `staff@example.com`, `user@example.com`, `abcdef`, `abcdef`, `Someone` and presses Register | "Name staff@example.com is already taken." and "Email 'user@example.com' is already taken." in the summary; the user name, e-mail address and display name kept, both password fields empty; nobody added |
| W-4 | The visitor types `p006-walk`, `p006-walk@elsewhere.test`, `abcdef`, `abcdef`, `New Walker` and presses Register; then logs off and signs in as `p006-walk` with `abcdef` | Home, signed in, the account menu reads "New Walker" (a pending user: no Ticket Center or New Ticket rights, P-004's); the sign-in again works; in the database the user is in TdPendingUsers with an enabled e-mail notification destination `p006-walk@elsewhere.test` named New Walker |
| W-5 | With both applications started as configured (registration off), the visitor opens `/user/register`, the sign-in page and the account menu | Home in place of the register page; no register link on the sign-in page nor in the menu |

## Deviations

DEV-9 (approved, 2026-12-10): while registration is off the post is refused with 403 "Registration is not enabled.", as the page is; the original's post does not check it. On the port only, in process: `TicketDeskRegisterApiTests.While_registration_is_off_a_registration_is_refused`.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: RegisterParityTests, RegisterOffParityTests).
- **Seen red on the port**: `RegisterOffParityTests.With_registration_off_the_register_page_goes_home` red because the page is missing: Page URL expected to be 'https://localhost:7070/' But was: 'https://localhost:7070/user/register'; `RegisterParityTests.The_sign_in_page_and_the_account_menu_link_to_the_register_page` red because the page is missing: Locator expected to have text, element(s) not found 'Register as a new user'; `RegisterParityTests.The_register_page_shows_its_form` red because the page is missing: Page title expected to be 'Register' But was: 'TicketDesk'; `RegisterParityTests.Register_names_each_field_its_form_refuses` red because the page is missing: Timeout 30000ms exceeded waiting for Locator("#UserName"); `RegisterParityTests.A_taken_user_name_and_email_address_are_refused_and_the_passwords_emptied` red because the page is missing: Timeout 30000ms exceeded waiting for Locator("#UserName"); `RegisterParityTests.Registering_adds_a_pending_user_signs_them_in_and_gives_them_email_notifications` red because the page is missing: Timeout 30000ms exceeded waiting for Locator("#UserName"); `TicketDeskRegisterPageTests.With_registration_off_the_register_page_goes_home` assertion failed: navigation.Uri should be "http://localhost/" but was "http://localhost/user/register"; `TicketDeskRegisterApiTests.While_registration_is_off_a_registration_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.Forbidden but was HttpStatusCode.Unauthorized; `TicketDeskRegisterApiTests.The_sign_in_options_say_whether_registration_is_on` assertion failed: options should be SignInOptionsDto { DemoMode = False, RegisterEnabled = True } but was SignInOptionsDto { DemoMode = False, RegisterEnabled = False }; `TicketDeskRegisterPageTests.The_sign_in_page_links_to_the_register_page_while_registration_is_on` assertion failed: cut.FindAll(".panel-footer a[href='/user/register']").Count should be 1 but was 0; `TicketDeskRegisterPageTests.The_account_menu_of_an_anonymous_visitor_links_to_the_register_page_while_registration_is_on` assertion failed: the menu's links should be ["Register", "Sign In"] but was ["Sign In"]; `TicketDeskRegisterPageTests.The_register_page_shows_its_form` assertion failed: cut.FindAll(selector) should have single item but had 0; `TicketDeskRegisterPageTests.The_form_names_each_field_it_refuses_in_the_order_of_the_fields_and_sends_nothing` assertion failed: cut.FindAll(selector) should have single item but had 0; `TicketDeskRegisterApiTests.A_form_the_rules_refuse_answers_400_with_each_message` assertion failed: response.StatusCode should be HttpStatusCode.BadRequest but was HttpStatusCode.Unauthorized; `TicketDeskRegisterApiTests.A_taken_user_name_or_email_address_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.BadRequest but was HttpStatusCode.Unauthorized; `TicketDeskRegisterPageTests.A_refusal_shows_the_apis_messages_empties_the_passwords_and_keeps_the_rest` assertion failed: cut.FindAll(selector) should have single item but had 0; `TicketDeskRegisterPageTests.An_api_that_cannot_be_reached_is_named_in_the_summary` assertion failed: cut.FindAll(selector) should have single item but had 0; `TicketDeskRegisterApiTests.A_registration_adds_the_user_signs_them_in_for_the_browser_session_and_adds_email_notifications` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.Unauthorized; `TicketDeskRegisterApiTests.The_new_user_gets_the_default_new_user_roles_and_always_the_pending_role` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.Unauthorized; `TicketDeskRegisterPageTests.A_registration_signs_the_new_user_in_and_goes_home` assertion failed: cut.FindAll(selector) should have single item but had 0
- **Item gate**: Verification green: roadmap item gate (integration tests: RegisterParityTests, RegisterOffParityTests, TicketDeskRegisterApiTests, TicketDeskRegisterPageTests).
- **Mutation**: mutation: score 98.2% (killed 55, survived 1, no coverage 0, timeout 0)

The run, 2026-12-12. The reference run had registration off, so the harness got a second parity group: `RegistrationParityFixture` starts the original with the reference run's Start `--register` (the copy's `Web.config` gets `ticketdesk:RegisterEnabled=true`; the next Reset puts it back) and the port with `start --register` (the API's `TicketDesk:RegisterEnabled`); the group runs alone, after the main group stopped its application. A reference script changed, so the reference gate ran twice in a row, both green (7 of 7). Its first run was red on a fault of the test's own: the user's row was read under the guard meant for the notification tables, which the original's demo database lacks until its notification code first runs.

On the port, whether registration is on became the API's setting, which the client asks for (`GET /api/auth/sign-in-options`), in place of the client's own `ticketdesk:RegisterEnabled` in `wwwroot/appsettings.json`: the API refuses a post while it is off (DEV-9), so the two must agree, and the client's environment, fixed when it is built, cannot be switched at start (tried first, with `dotnet run -e ASPNETCORE_ENVIRONMENT=…`: the client still loaded `appsettings.Development.json`). No behaviour a user sees changes. P-004's unit test `SignInViewModelTests.The_register_link_follows_the_setting` read the old setting and was removed; the sign-in page's and the layout's links are now pinned by this item's page twins. The older unit tests that built `TicketDeskSettings` with two values or `LayoutViewModel` without the auth delegate were changed for the constructors only, no expected value.

The twins were seen red against a stub page (the route only) and no endpoint: 19 of 22 red on assertions; the three green were the "registration off" rows of three theories (`The_sign_in_options_say_whether_registration_is_on(False)`, and the two link theories' `on: False` rows), behaviour the port already had, each in a theory whose other row was red. The parity tests ran on the port before the code: 7 of 7 red, the page missing. After the code: one twin red on a fault of its own (Shouldly's comparer overload not taken), its assertion written field by field; then red only in the class's order, since the roles theory changes the settings row: the API tests now start each on the original's default settings row (`InitializeAsync`), and the assertion stands as written. Item gate 29 of 29 (Unit 184, Architecture 20).

The mutation check from the item's base `6953888`, three runs. The first was red, "mutation: score 86.2% (killed 49, survived 6, no coverage 2, timeout 1)"; written after their code for it (T-2: not seen red, the mutation check is their proof): `TicketDeskRegisterApiTests.A_default_role_that_does_not_exist_is_an_error_and_nobody_is_added`, `AuthServiceDelegateTests.No_register_link_is_shown_when_the_api_cannot_say`, and `RegisterViewModelTests` (home in place of the page while registration is off, a registration's way home, a new visit after a refusal, the layout's one question to the API). The second, "mutation: score 94.8% (killed 55, survived 3, no coverage 0, timeout 0)", left the passwords of a new visit (the test then types them again before the visit), a settings list that is no array (the code no longer checks its kind: such a list fails, as the original's setter fails on a null list; a settings row without the list got its theory row, `roles-unset`) and the controller's argument null guard. The third is the Mutation line; its survivor is classified in `_port/items/P-006/mutation-P-006.md` (accepted: the text of an exception only the log shows). Item gate again 31 of 31 (Unit 189, Architecture 20). Feature gate green: 349 of 349 integration tests and the format check. Then `port.mjs check` named Microsoft.Playwright 1.66.0, released during the item (BR-30): upgraded from 1.65.2 as its own commit, a clean build without a warning, the item gate green again (32 of 32, `AboutParityTests` with it) and the reference gate green again (7 of 7).

## Review

- **Verdict**: PARITY, 2026-12-12, artifacts/P-006-parity-report.md
- **Walk-through**: 5 flows EQUIVALENT, 2026-12-12

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

None.

## Cost

- **Start**: 2026-12-12 00:51
- **End**: 2026-12-12 01:45
- **Elapsed**: 0h 54m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A setting that only some parity tests need switched on (here RegisterEnabled, off in the reference run) needs a second parity group with its own fixture, started with the setting on both applications; a collection with `DisableParallelization = true` runs alone, after the others stopped their application. The parity harness template could carry such a variant fixture.
- A Blazor WebAssembly client's environment is fixed when it is built: a run-time switch of a client setting cannot come from the environment. A setting the API also enforces is better asked of the API, one source for both; the stack guideline could say so.
- The original's notification tables exist only once its notification code ran: a parity test that reads them guards that query alone, never the user's.
