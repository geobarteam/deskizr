# Port note: P-004 Sign in, sign out, authorization and the signed-in layout

## Item

- **Id**: P-004
- **Name**: Sign in, sign out, authorization and the signed-in layout
- **Class**: Replace

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:114-222` (sign-in, the LDAP fallback that DEV-8 drops, sign-out, the local return URL)

`TicketDesk/TicketDesk.Web.Client/Views/User/Signin.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/User/Lockout.cshtml`, `TicketDesk/TicketDesk.Web.Client/Models/UserViewModel.cs:49-62`

`TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Auth.cs:36-48` (the application cookie, the sign-in path, the security stamp)

`TicketDesk/TicketDesk.Web.Identity/TicketDeskUserManager.cs:59-71` (password of at least 5 characters, lockout 5 failures for 5 minutes)

`TicketDesk/TicketDesk.Web.Client/Infrastructure/Filters/TdAuthorizeAttribute.cs`, and the role lists of the controllers that carry it: `TicketDesk/TicketDesk.Web.Client/Controllers/AccountController.cs:18-20`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketController.cs:33`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketCenterController.cs:25`, `TicketDesk/TicketDesk.Web.Client/Controllers/TicketActivityController.cs:32`, `TicketDesk/TicketDesk.Web.Client/Controllers/SearchController.cs:27`, `TicketDesk/TicketDesk.Web.Client/Controllers/FileController.cs:27`, `TicketDesk/TicketDesk.Web.Client/Controllers/AutoCompleteController.cs:21`, `TicketDesk/TicketDesk.Web.Client/Controllers/UserAdministrationController.cs:23`, `TicketDesk/TicketDesk.Web.Client/Controllers/ProjectSettingsController.cs:14`, `TicketDesk/TicketDesk.Web.Client/Controllers/ApplicationSettingsController.cs:26`, `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:31`, `TicketDesk/TicketDesk.Web.Client/Controllers/DataManagementController.cs:28`, `TicketDesk/TicketDesk.Web.Client/Controllers/SearchManagerController.cs:24`

`TicketDesk/TicketDesk.Web.Client/Views/Shared/_Layout.cshtml:123-136`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_UserMenu.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_AdminMenu.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_AdminMenuItems.cshtml`

The resources: `TicketDesk/TicketDesk.Localization/Views/User/SignIn.resx`, `TicketDesk/TicketDesk.Localization/Views/User/Lockout.resx`, `TicketDesk/TicketDesk.Localization/Models/Strings.resx`, `TicketDesk/TicketDesk.Localization/Validation.resx`, `TicketDesk/TicketDesk.Localization/Controllers/Strings.resx`

The original as it runs: the reference run's Reset with demo data and its Start, read through this item's parity tests on 2026-12-10.

## Target paths

API: `src/Host/TicketDesk/Api/Identity/ApiIdentitySetup.cs` (the session scheme over the cookie and the bearer value, the policies, the fallback policy), `src/Host/TicketDesk/Api/Controllers/AuthController.cs`, `src/Host/TicketDesk/Api/Controllers/HomeController.cs` (`[Authorize]` on the controller, its action public), `src/Host/TicketDesk/Api/Program.cs`

Application: `src/Application/Users/Domain/UsersDomain.cs` (lockout rules, the session), `src/Application/Users/Handlers/SignIn/SignInHandler.cs`, `src/Application/Users/Handlers/SignOutSession/SignOutSessionHandler.cs`, `src/Application/Users/Handlers/AuthenticateSession/AuthenticateSessionHandler.cs`, `src/Application/Users/Infrastructure/UsersInfrastructure.cs`

Contracts: `src/Contracts/Users/AuthContracts.cs` (the sign-in form with its annotations, the DTOs, `IAuthApi`, the roles and the role lists as policies)

Schema: `src/Migrations/Scripts/2026121002_UserSessions.sql` (DEV-6: `deskizr.UserSessions`, in a schema of the port's own)

Client: `src/Host/TicketDesk/Client/Users/Pages/SignInPage.razor`, `src/Host/TicketDesk/Client/Users/Pages/SignInPage.razor.cs`, `src/Host/TicketDesk/Client/Users/SignInViewModel.cs`, `src/Host/TicketDesk/Client/Users/AuthServiceDelegate.cs`, `src/Host/TicketDesk/Client/Users/CurrentUserService.cs`, `src/Host/TicketDesk/Client/Users/PageAuthorization.cs`, `src/Host/TicketDesk/Client/Users/SessionTokenStore.cs`, `src/Host/TicketDesk/Client/wwwroot/js/session.js`, `src/Host/TicketDesk/Client/Layout/MainLayout.razor`, `src/Host/TicketDesk/Client/Shared/LayoutViewModel.cs`, `src/Host/TicketDesk/Client/Shared/Services/CookieHandler.cs`, `src/Host/TicketDesk/Client/ClientRegistration.cs`, `src/Host/TicketDesk/Client/Program.cs`

Tests: `src/Test/Integration/Parity/SignInParityTests.cs`, `src/Test/Integration/Parity/ParitySelectors.cs`, `src/Test/Integration/Users/TicketDeskAuthApiTests.cs`, `src/Test/Integration/Users/TicketDeskSignInPageTests.cs`, `src/Test/Integration/FakeAuthApi.cs`, `src/Test/Unit/Users/PageAuthorizationTests.cs`, `src/Test/Unit/Users/SignInHandlerTests.cs`, `src/Test/Unit/Users/SessionTests.cs`, `src/Test/Unit/Users/SignInViewModelTests.cs`, `src/Test/Unit/Users/EitherAssertions.cs`; the layout's earlier bUnit classes get the faked sign-in API (`src/Test/Integration/Home/TicketDeskLayoutTests.cs` also signs a ticket user in for its active-entry rows, since the ticket pages now go to sign-in for an anonymous visitor)

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| The sign-in page: legend and title "Sign In", header "Enter your Sign In Credentials", the labels "Username / Email", "Password", "Remember me?", the demo users' credentials in demo mode, a password field, remember me unchecked, the "Sign In" button; no register link while RegisterEnabled is false | `TicketDesk/TicketDesk.Web.Client/Views/User/Signin.cshtml:1-72`, `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:114-122` | `SignInParityTests.The_sign_in_page_shows_its_form_and_the_demo_credentials`; in-process: `TicketDeskSignInPageTests.The_demo_users_show_in_demo_mode`, `SignInViewModelTests.The_register_link_follows_the_setting` |
| A sign-in by user name or e-mail goes home; the account menu shows the user's display name with My Account and Log Off; the bar under the menu appears | `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:137-150`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_UserMenu.cshtml:19-35`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_Layout.cshtml:123-136` | `SignInParityTests.Signing_in_goes_home_and_the_account_menu_shows_the_users_name_and_their_own_links` (three demo users); in-process: `TicketDeskAuthApiTests.A_user_signs_in_by_user_name_or_by_e_mail_address_whatever_the_case`, `SignInHandlerTests.The_right_password_starts_a_session_found_by_user_name_or_e_mail`, `TicketDeskSignInPageTests.The_signed_in_layout_names_the_user_and_gives_an_administrator_the_settings_menu` |
| My Account opens `/account/manage` | `TicketDesk/TicketDesk.Web.Client/Views/Shared/_UserMenu.cshtml:29-31` | `SignInParityTests.My_account_in_the_account_menu_opens_the_account_page` |
| An administrator has the settings menu in the bar, with the six administration links; another user has none | `TicketDesk/TicketDesk.Web.Client/Views/Shared/_AdminMenu.cshtml:16-34`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_AdminMenuItems.cshtml` | `SignInParityTests.An_administrator_has_the_settings_menu_in_the_bar_under_the_menu`, `SignInParityTests.A_user_who_is_no_administrator_has_no_settings_menu_in_the_bar`; in-process: `TicketDeskSignInPageTests.The_settings_menu_of_the_bar_opens_on_its_toggle`, `SignInViewModelTests.Only_an_administrator_has_the_settings_menu_in_the_bar` |
| A missing user name or password: "The Username / Email field is required.", "The Password field is required."; nothing sent | `TicketDesk/TicketDesk.Web.Client/Models/UserViewModel.cs:49-58`, `TicketDesk/TicketDesk.Localization/Validation.resx` | `SignInParityTests.Signing_in_without_a_user_name_or_a_password_names_each_required_field`; in-process: `TicketDeskSignInPageTests.The_form_names_each_required_field_and_sends_nothing`, `TicketDeskAuthApiTests.A_missing_field_answers_400_with_its_required_message` |
| A wrong password, or an unknown user name or e-mail: "Invalid login attempt.", the user name kept, the password empty | `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:189-190` | `SignInParityTests.A_wrong_password_or_an_unknown_user_is_an_invalid_login_attempt` (three rows); in-process: `TicketDeskAuthApiTests.A_wrong_password_or_user_answers_400_invalid_login_attempt`, `TicketDeskSignInPageTests.A_wrong_password_shows_the_invalid_login_attempt_and_keeps_the_user_name`, `SignInViewModelTests.A_failed_sign_in_stays_with_its_message_the_user_name_kept_and_the_password_emptied` |
| Lockout: five failures lock out for five minutes and show the lockout view ("Locked Out", legend "Sign In", "Your account has been locked out. Please wait a few minutes and try again."); the failure count starts again; the right password is refused meanwhile. A user name holding an @ is tried again as an e-mail address, and each try counts: such a user is locked out at the third wrong attempt | `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:137-153`, `TicketDesk/TicketDesk.Web.Identity/TicketDeskUserManager.cs:69-71`, `TicketDesk/TicketDesk.Web.Client/Views/User/Lockout.cshtml` | `SignInParityTests.Repeated_wrong_passwords_lock_the_account_out` (two rows, the state read through the same SQL); in-process: `TicketDeskAuthApiTests.Five_failures_lock_the_account_out_for_five_minutes`, `TicketDeskAuthApiTests.A_right_password_forgets_the_earlier_failures`, `SignInHandlerTests` (lockout rows), `TicketDeskSignInPageTests.A_locked_out_account_shows_the_lockout_view` |
| After a sign-in, a local return URL is followed (its query kept); another (a full URL, `//host`) goes home | `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:215-222` | `SignInParityTests.Signing_in_goes_to_a_local_return_url_and_home_for_any_other` (four rows); in-process: `PageAuthorizationTests.Only_an_address_of_this_application_is_local`, `SignInViewModelTests.A_sign_in_keeps_the_session_learns_the_user_and_goes_to_the_local_return_url_or_home`, `TicketDeskSignInPageTests.A_sign_in_sends_the_form_and_goes_to_the_return_url` |
| Remember me makes the session cookie last 14 days; without it the cookie ends with the browser session; the cookie is HttpOnly (DEV-6: the API's cookie, `Secure` and `SameSite=None`) | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Auth.cs:36-48`, `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:137` | `SignInParityTests.Remember_me_keeps_the_session_cookie_for_fourteen_days_and_otherwise_for_the_browser_session` (two rows; the cookie's name from the selector map); in-process: `TicketDeskAuthApiTests.Signing_in_answers_the_session_and_sets_an_http_only_secure_cross_site_cookie_for_the_browser_session`, `TicketDeskAuthApiTests.Remember_me_makes_the_cookie_last_fourteen_days` |
| Log Off signs out and goes home; the anonymous menu is back, the bar gone, and a protected page asks for sign-in again (DEV-7: a JSON request to the API in place of the GET) | `TicketDesk/TicketDesk.Web.Client/Controllers/UserController.cs:193-198` | `SignInParityTests.Log_off_signs_out_and_goes_home`; in-process: `TicketDeskAuthApiTests.Sign_out_ends_the_session_and_deletes_the_cookie`, `TicketDeskSignInPageTests.Log_off_signs_out_on_the_api_and_shows_the_anonymous_menu`, `SignInViewModelTests.Log_off_signs_out_on_the_api_forgets_the_session_closes_the_menus_and_goes_home` |
| A page a role list protects, opened anonymously, goes to `/user/sign-in?ReturnUrl=<the page>`; signing in there goes back to it | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Auth.cs:39`, `TicketDesk/TicketDesk.Web.Client/Infrastructure/Filters/TdAuthorizeAttribute.cs:19-27` | `SignInParityTests.A_protected_page_opened_anonymously_goes_to_sign_in_with_its_return_url` (eleven pages of every role list), `SignInParityTests.Signing_in_from_the_redirect_goes_back_to_the_protected_page`; in-process: `PageAuthorizationTests.A_page_is_allowed_to_the_roles_of_its_role_list`, `PageAuthorizationTests.The_sign_in_address_carries_the_page_as_its_return_url`, `TicketDeskSignInPageTests.An_anonymous_visitor_has_no_bar_under_the_menu_and_a_protected_page_sends_them_to_sign_in` |
| Every role against every role list (BR-12): the ticket pages for internal users, help desk and administrators; the account for any signed-in user; the administration for administrators; a signed-in user without the role goes to `/access-denied` | `TicketDesk/TicketDesk.Web.Client/Infrastructure/Filters/TdAuthorizeAttribute.cs:23-26` and the controllers' role lists above | `SignInParityTests.Each_role_opens_the_pages_its_role_lists_allow_and_goes_to_access_denied_for_the_others` (four roles by three role lists); in-process, on the API's own policies: `TicketDeskAuthApiTests.Each_policy_allows_the_roles_of_its_role_list_and_refuses_the_others` (four roles and anonymous by three policies); on the client: `PageAuthorizationTests`, `TicketDeskSignInPageTests.A_user_without_the_role_goes_to_access_denied_and_the_page_is_not_shown`, `SignInViewModelTests.The_layout_sends_a_visitor_the_page_does_not_allow_to_sign_in_or_access_denied` |
| The API: 401 for a call without a valid session (never a redirect), the session by cookie or bearer value, sliding 14 days, ended by sign-out and by a new security stamp; a version 2 password hash signs in and is hashed again in the current format (DEV-6) | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Auth.cs:40-47` | none (the API's own, DEV-6); in-process: `TicketDeskAuthApiTests` (the session, stamp, sign-out and hash tests), `SessionTests` |

The LDAP fallback of `UserController.cs:155-187` is not ported (DEV-8, approved: no installation signs in through a domain). The original's project menu in the bar under the menu (`NavigationController.ProjectMenu`, two demo projects) belongs to roadmap item P-009, which covers F-10. The user display name cache (`UserDisplayInfoCache`) serves the ticket pages' names of other users, none of which this item shows: it moved to P-008 (Q-1, answered by the owner, 2026-12-10).

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | An anonymous visitor on the home page opens Account, then Sign In | The sign-in page at `/user/sign-in`: title and legend "Sign In", the header, the demo users' credentials (demo mode), the three fields, the Sign In button, no register link |
| W-2 | On the sign-in page, the visitor presses Sign In with both fields empty | Under each field: "The Username / Email field is required." and "The Password field is required."; still the sign-in page |
| W-3 | On the sign-in page, the visitor enters `admin@example.com` and a wrong password and presses Sign In | "Invalid login attempt." above the fields; the user name kept, the password empty; still anonymous |
| W-4 | On the sign-in page, the visitor signs in as `admin@example.com` / `123456` | The home page; the account menu reads "Admin User" and holds My Account and Log Off; under the menu a bar with the quick search and the Settings menu, which lists Manage Users, Manage Projects, Application Settings, Push Notification Settings, Demo Data Management and Search Management (the bar's project menu is P-009's) |
| W-5 | After W-4, the user opens the account menu and clicks Log Off | The home page, anonymous: the account menu reads "Account" again with Sign In, no bar under the menu |
| W-6 | An anonymous visitor types `/admin/users` | The sign-in page at `/user/sign-in?ReturnUrl=%2Fadmin%2Fusers`; signing in as `admin@example.com` / `123456` goes to `/admin/users` (whose page is roadmap item P-020's) |
| W-7 | A visitor signs in as `user@example.com` / `123456`, then types `/admin/users` | The access-denied page at `/access-denied`; the account menu reads "Regular User", and the bar has no Settings menu |
| W-8 | A visitor signs in as `staff@example.com` with a wrong password three times, then with `123456` | "Invalid login attempt." twice, then the lockout view: title "Locked Out", legend "Sign In", "Your account has been locked out. Please wait a few minutes and try again."; with the right password the lockout view again |

## Deviations

DEV-6 (approved): ASP.NET Core's password hasher verifies the version 2 hashes and hashes a right password again in the current format; the session is the API's cookie (`TicketDesk.Session`, HttpOnly, Secure, SameSite=None, persistent for 14 days with remember me, sliding) and a session token beside it, kept by the client in the browser's storage (local storage with remember me, session storage otherwise) and sent as the bearer value; the session is stored only as the token's hash in `deskizr.UserSessions`, a schema of the port's own, so the original's tables stay as they are (roadmap Q-1); the security stamp is checked on every request, where the original checks it every 30 minutes. Core Identity's user manager is not used, so the columns DEV-6 allowed to add to the original's tables are not needed and not added. The parity test of remember me reads the cookie by its name from the selector map.

DEV-7 (approved): Log Off is a JSON request to the API (`POST /api/auth/sign-out`), no GET; the sign-in a JSON request (`POST /api/auth/sign-in`) under the origin check.

DEV-8 (approved): no LDAP fallback.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: SignInParityTests).
- **Seen red on the port**: `Microsoft.Playwright.PlaywrightAssertionException : Page URL expected to be 'https://localhost:7070/user/sign-in?ReturnUrl=%2Faccount%2Fmanage'` / `But was: 'https://localhost:7070/account/manage'`, and `System.TimeoutException : Timeout 30000ms exceeded.` / `waiting for Locator("#UserNameOrEmail")` (no sign-in page on the port): 39 of 45 seen failing before the run reached its time limit
- **Item gate**: Verification green: roadmap item gate (integration tests: SignInParityTests).
- **Mutation**: mutation: score 96.3% (killed 206, survived 8, no coverage 0, timeout 3)

The mutation check ran twice, from base `50efebd`, with the Unit and Integration projects and `FullyQualifiedName!~Parity` (4 production projects, 3 runs at a time). First (15:54-15:58): "mutation: score 82.9% (killed 176, survived 29, no coverage 8, timeout 4)", red on 8 mutants without coverage (the session token store's script calls, the auth delegate's network failures, the renewal of a remembered session's cookie). Added, green on their first run (T-2: their code existed): `TicketDeskSessionTokenStoreTests` (the token kept with its expiry, read back at the start, sent only until it expires, forgotten at sign-out), `AuthServiceDelegateTests`, `TicketDeskAuthApiTests.A_remembered_session_that_slid_renews_its_cookie`, `TicketDeskAuthApiTests.A_session_not_remembered_keeps_its_browser_session_cookie`, the demo-mode row of `TicketDeskAuthApiTests.The_sign_in_page_options_say_whether_the_api_runs_in_demo_mode`, `PageAuthorizationTests.One_role_of_the_list_is_enough`, `SignInViewModelTests.A_sign_in_ends_only_once_the_api_said_who_is_signed_in`, and the exact errors of the session tests. Second (16:01-16:06): the Mutation line above, green; its 8 survivors are classified in `_port/items/P-004/mutation-P-004.md`: 6 equivalent, 2 accepted for the reviewer (the layout's unsubscription at its disposal; the `ticket` prefix's role list, which the parity tests pin out of process).

Times (wall clock, 2026-12-10): reference gate 15:20:57-15:21:45 (44 of 45), 15:22:15-15:23:01 (45 of 45), 15:50:40-15:51:30 (45 of 45); red run on the port 15:23-15:43 (stopped at its time limit); item gate 15:46:52-15:49:30 (44 of 45), 15:51:30-15:53:46 (45 of 45); mutation check 15:54:01-15:58 and 16:01:10-16:06; feature gate 16:06:55-16:10:30, red.

Where this run stopped (2026-12-10 16:12, the job's turn budget): the feature gate was red, 241 of 242: P-003's `DatabaseParityTests.The_three_demo_users_exist_in_their_roles` saw the users this item's parity tests add to the shared database of the run. Repair committed: `SignInParityTests` now deletes, after each test, the users it added (`p004-` user names, by the same SQL on both). Run again after that repair (2026-12-10, a second run): the reference gate, 45 of 45; the item gate, 45 of 45; the feature gate green, 242 of 242 integration tests with the format check; `node scripts/port.mjs check` green. No production file changed, so the Mutation line stands (not run again). The Proof lines above are these runs'.

The reference gate ran three times, 45 of 45 green on the last two: the first run (44 of 45) showed that the selector of the bar's settings links also took the project menu's links (`.dropdown-menu a`; now `.dropdown-menu-right a`, the admin menu's own class); the third followed a correction of `Log_off_signs_out_and_goes_home`, which now waits for the signed-in name before it opens another page (on the port the sign-in is a request the page makes, and the next navigation had cut it off). The port's own selector of a field's validation message (`.validation-message`, Blazor's) changes nothing on the original. No reference script changed.

Seen red: the parity tests ran on the port before its code, 45 tests with a 30-second wait each; the run was stopped by its time limit after 39 failures, every one of them a timeout on a missing page or a URL not redirected. The six without a run (`The_sign_in_page_shows_its_form_and_the_demo_credentials`, `My_account_in_the_account_menu_opens_the_account_page`, the two rows of `A_user_who_is_no_administrator_has_no_settings_menu_in_the_bar`, `Signing_in_without_a_user_name_or_a_password_names_each_required_field`, the false row of the remember-me test) all start on `/user/sign-in`, which the port did not have. The in-process tests were written after the code (T-2: not seen red); the mutation check is their proof. The item gate ran twice: the first, 44 of 45, red on `Log_off_signs_out_and_goes_home` (above); the second green.

## Review

- **Verdict**: PARITY, 2026-12-10, artifacts/P-004-parity-report.md

No Walk-through line: the report walked W-1 to W-5 and W-7 on both applications, equivalent, but did not walk the last step of W-6 (signing in from the redirect as the administrator, landing on `/admin/users`) or the last step of W-8 (the right password after the lockout) on the port. Every flow must be walked on both applications before the item can be `reviewed` (BR-28), so the item stays `ported` until those two steps are walked by a new review or by the owner.

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

- **Q-1**: The roadmap row names the user display name cache (`TicketDesk/TicketDesk.Web.Identity/Model/UserDisplayInfoCache.cs`), which the original uses for the names of other users on the ticket pages and in the ticket events; no page of this item shows one (the signed-in user's own name comes with the session). Recommended answer: the cache comes with the first item that shows other users' names, P-008 (the ticket center's owner and assigned columns), as an `IMemoryCache` of the API (DEV-1). Alternative: P-004 adds it now, unused until then. It does not hold P-004 back. **Answer**: by the owner, 2026-12-10: the recommended answer; the cache moves to P-008 (its row, X-16 among its inventory ids, and its criterion in the roadmap) and leaves P-004's scope and criteria.

## Cost

- **Start**: 2026-12-10 15:14
- **End**: 2026-12-10 17:20 (the second run, which finished the gates, added 0h 20m)
- **Elapsed**: 1h 18m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- `node scripts/port.mjs next` named P-004 as an approved Drop to set `dropped`, because DEV-8, a Drop, names P-004 among its items; DEV-8 drops one behaviour inside an item whose class is Replace. `next` should read a Drop as dropping the item only when the item's own class is Drop.
- A parity test on a WebAssembly port must wait for an outcome of a sign-in (the signed-in name) before it navigates away: the sign-in is a request of the page, which a navigation cuts off, where the original's form post completes before the next page.
- The port's red run of a large class of browser tests takes 30 seconds per test (the default expect timeout); a run with more than about 18 such tests reaches a job's 10-minute limit for a foreground command. Run it in the background with a longer limit, or lower the expect timeout for the red run only.
