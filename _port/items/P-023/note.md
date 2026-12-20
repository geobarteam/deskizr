# Port note: P-023 Notification settings

## Item

- **Id**: P-023
- **Name**: Notification settings: enable notifications, intervals, retries, consolidation, broadcast, site root URL, the SMTP provider's configuration
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs`
`TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/Index.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/ListDeliveryProviderSettings.cshtml`
`TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/ConfigureDeliveryProvider.cshtml`
`TicketDesk/TicketDesk.Web.Client/Infrastructure/Helpers/DescriptionForHelper.cs`
`TicketDesk/TicketDesk.PushNotifications/Model/ApplicationPushNotificationSetting.cs`
`TicketDesk/TicketDesk.PushNotifications/TdPushNotificationContext.cs:69-89`
`TicketDesk/TicketDesk.PushNotifications/Delivery/SmtpDeliveryProviderConfiguration.cs`
`TicketDesk/TicketDesk.PushNotifications/Delivery/SendGridDeliveryProviderConfiguration.cs`
`TicketDesk/TicketDesk.PushNotifications/Delivery/SmtpDeliveryProvider.cs:27`
`TicketDesk/TicketDesk.PushNotifications/Delivery/SendGridDeliveryProvider.cs:31`

## Target paths

`src/Contracts/Tickets/` (NotificationSettingsContracts.cs until it was split one type per file, 2026-12-17)
`src/Application/ApplicationRegistration.cs`
`src/Application/Tickets/Domain/` (NotificationSettingsDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Domain/` (TicketsDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Infrastructure/` (NotificationQueueInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Queries/GetNotificationSettings/GetNotificationSettingsQuery.cs`
`src/Application/Tickets/Queries/GetDeliveryProviderConfiguration/GetDeliveryProviderConfigurationQuery.cs`
`src/Application/Tickets/Handlers/UpdateNotificationSettings/UpdateNotificationSettingsHandler.cs`
`src/Application/Tickets/Handlers/UpdateDeliveryProviderConfiguration/UpdateDeliveryProviderConfigurationHandler.cs`
`src/Host/TicketDesk/Api/Controllers/NotificationSettingsController.cs`
`src/Host/TicketDesk/Api/Hosting/NotificationQueueService.cs`
`src/Host/TicketDesk/Api/Hosting/NotificationDeliveryService.cs`
`src/Host/TicketDesk/Client/ClientRegistration.cs`
`src/Host/TicketDesk/Client/Tickets/` (NotificationSettingsViewModels.cs until it was split one type per file, 2026-12-17)
`src/Host/TicketDesk/Client/Tickets/Pages/NotificationSettingsPage.razor`
`src/Host/TicketDesk/Client/Tickets/Pages/NotificationSettingsPage.razor.cs`
`src/Host/TicketDesk/Client/Tickets/Pages/ConfigureDeliveryProviderPage.razor`
`src/Host/TicketDesk/Client/Tickets/Pages/ConfigureDeliveryProviderPage.razor.cs`
`src/Test/Integration/Parity/NotificationSettingsParityTests.cs`
`src/Test/Integration/Tickets/TicketDeskPushNotificationSettingsApiTests.cs`
`src/Test/Integration/Tickets/TicketDeskPushNotificationSettingsPageTests.cs`
`src/Test/Integration/Tickets/TicketDeskNotificationQueueServiceTests.cs`
`src/Test/Integration/Tickets/TicketDeskNotificationDeliveryServiceTests.cs`

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| `/admin/push-notification-settings`, from the administrator menu's "Push Notification Settings": title, legend, the four panels; both delivery providers (SendGrid, SMTP) with a disabled checkbox of their state and a Configure link; every value as stored (the defaults while none are); the site root URL as stored, the current root URL while none is, and the button that puts the current root URL in its place | `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:45-53`, `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:75-99`, `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:167-180`, `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/Index.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/ListDeliveryProviderSettings.cshtml` | `NotificationSettingsParityTests.The_page_shows_the_stored_settings` |
| A save stores every value (a text left empty as null), keeps the providers, stores the site root URL without its last slash in the application settings, and shows the page again with "Settings saved!" and, when notifications are on and no provider is, "At least one provider must be enabled…" | `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:56-73`, `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/Index.cshtml:61-67`, `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/Index.cshtml:98-101` | `NotificationSettingsParityTests.A_save_stores_the_settings_and_shows_the_page_again` |
| An empty site root URL is stored empty; the page then offers the current root URL | `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:63`, `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:167-175` | `NotificationSettingsParityTests.An_empty_site_root_url_is_stored_empty_and_the_current_one_is_offered` |
| A number left empty is refused with "The <label> field is required." under it; nothing is saved | `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/Index.cshtml:145-168` | `NotificationSettingsParityTests.A_number_left_empty_is_refused_with_its_message` |
| A site root URL that is no URL is refused with the page's message; nothing is saved | `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/Index.cshtml:33-39`, `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/Index.cshtml:121-138` | `NotificationSettingsParityTests.A_site_root_that_is_no_url_is_refused_with_its_message` |
| A custom broadcast address that is no e-mail address saves nothing (the original shows no message for it: its message slot names the display name) | `TicketDesk/TicketDesk.PushNotifications/Model/ApplicationPushNotificationSetting.cs:127-131`, `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/Index.cshtml:206-214` | `NotificationSettingsParityTests.A_custom_address_that_is_no_email_address_saves_nothing` |
| A provider's Configure link opens its form with its fields as stored (the defaults of a new configuration while none is); a save stores its configuration in the order of its properties, sets it on or off, and goes back to the settings; the stored password is not written back into the page on the port, and a password left empty keeps the stored one (DEV-19) | `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:101-164`, `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/ConfigureDeliveryProvider.cshtml` | `NotificationSettingsParityTests.Configuring_smtp_stores_and_enables_it` |
| A required provider field left empty is refused with its message; nothing is saved | `TicketDesk/TicketDesk.PushNotifications/Delivery/SmtpDeliveryProviderConfiguration.cs:30-58`, `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:135-143` | `NotificationSettingsParityTests.The_smtp_form_refuses_empty_required_fields` |
| In demo mode the page shows only its alert | `TicketDesk/TicketDesk.Web.Client/Views/PushNotificationSettings/Index.cshtml:50-57` | `NotificationSettingsDemoParityTests.In_demo_mode_the_page_shows_only_the_demo_alert` |
| Administrators only: a help desk user and an internal user are refused every call (the pages' refusal is P-004's) | `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:29-31` | `TicketDeskPushNotificationSettingsApiTests.A_user_who_is_no_administrator_is_refused` (API only, as P-018's and P-019's) |
| After a save the background notification work runs on the new settings: the original restarts itself (`UnloadAppDomain`), the port's queue and delivery read the settings again; a newly configured delivery provider is used at the next round (DEV-38) | `TicketDesk/TicketDesk.Web.Client/Controllers/PushNotificationSettingsController.cs:70` | `TicketDeskNotificationQueueServiceTests.Settings_saved_on_are_read_again_before_the_next_save`, `TicketDeskNotificationDeliveryServiceTests.Settings_saved_on_start_the_delivery_that_was_off` (in process: no page shows it) |
| After a save with a custom broadcast address the next start adds that address only when it is missing, so the queue stays on; the original fails at that restart with HTTP 500 on the unique index (DEV-39) | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:174` | `TicketDeskNotificationSettingsApiTests.A_second_start_with_a_custom_broadcast_address_keeps_the_queue_on` (port only, DEV-39: the original crashes) |
| After a save to all staff and then a save with a custom broadcast address, a new ticket is broadcast to the custom address only; the original's restart after the first save adds admin and staff as well (DEV-40) | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:112-129` | `TicketDeskNotificationSettingsApiTests.A_save_to_all_staff_then_to_a_custom_address_broadcasts_a_new_ticket_to_the_custom_address_only` (port only, DEV-40) |

SendGrid is kept (DEV-18 rejected): its form and save are the SMTP provider's with its own fields; the API tests pin them (`TicketDeskPushNotificationSettingsApiTests.A_provider_never_configured_shows_its_defaults`, `Saving_a_provider_never_configured_adds_it_with_its_password`).

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `NotificationSettingsParityTests.The_page_shows_the_stored_settings` | `TicketDeskPushNotificationSettingsPageTests.The_page_shows_the_stored_settings_and_the_providers` | The page with the stored settings, the providers and their links |
| `NotificationSettingsParityTests.A_save_stores_the_settings_and_shows_the_page_again` | `TicketDeskPushNotificationSettingsApiTests.A_save_stores_each_value_keeps_the_providers_and_trims_the_site_root` | The save of every value, the providers kept, the site root trimmed; a JSON request (DEV-7) |
| `NotificationSettingsParityTests.An_empty_site_root_url_is_stored_empty_and_the_current_one_is_offered` | `TicketDeskPushNotificationSettingsPageTests.Without_a_stored_site_root_the_current_one_is_offered_and_the_button_puts_it_back` | The current root URL offered while none is stored |
| `NotificationSettingsParityTests.A_number_left_empty_is_refused_with_its_message` | `TicketDeskPushNotificationSettingsPageTests.A_number_left_empty_shows_its_message_and_sends_nothing` | A number left empty refused with its message |
| `NotificationSettingsParityTests.A_site_root_that_is_no_url_is_refused_with_its_message` | `TicketDeskPushNotificationSettingsPageTests.A_number_left_empty_shows_its_message_and_sends_nothing` | The page's own check refuses the save before it is sent; the URL check's own in-process test was written after the code (below) |
| `NotificationSettingsParityTests.A_custom_address_that_is_no_email_address_saves_nothing` | `TicketDeskPushNotificationSettingsApiTests.A_save_with_a_missing_number_or_a_wrong_address_is_refused` | A wrong address or a missing number saves nothing |
| `NotificationSettingsParityTests.Configuring_smtp_stores_and_enables_it` | `TicketDeskPushNotificationSettingsApiTests.Saving_the_smtp_configuration_stores_it_and_an_empty_password_keeps_the_stored_one` | The provider's configuration saved, an empty password keeping the stored one, DEV-19 |
| `NotificationSettingsParityTests.Configuring_smtp_stores_and_enables_it` | `TicketDeskPushNotificationSettingsPageTests.The_provider_page_shows_its_fields_and_a_save_goes_back_to_the_settings` | The provider's form, its password field empty, DEV-19; the save goes back to the settings |
| `NotificationSettingsParityTests.The_smtp_form_refuses_empty_required_fields` | `TicketDeskPushNotificationSettingsApiTests.Required_provider_fields_left_empty_are_refused_with_their_messages` | The required fields' messages |
| `NotificationSettingsParityTests.The_smtp_form_refuses_empty_required_fields` | `TicketDeskPushNotificationSettingsPageTests.A_refused_provider_save_shows_each_message_at_its_field` | Each message shown at its field |
| `NotificationSettingsDemoParityTests.In_demo_mode_the_page_shows_only_the_demo_alert` | `TicketDeskPushNotificationSettingsPageTests.In_demo_mode_the_page_shows_only_its_alert` | The demo mode alert alone |

The other in-process tests written before the code were red in the same run (assertion failures: the API's routes answered 404 where the tests expect 200, 204, 400 or 403; the pages' elements were missing; the stub service delegate answered "not yet"), among them `TicketDeskPushNotificationSettingsApiTests.A_user_who_is_no_administrator_is_refused` (`response.StatusCode should be HttpStatusCode.Forbidden but was HttpStatusCode.NotFound`, eight cases) and `TicketDeskPushNotificationSettingsClientTests.Each_call_goes_to_its_route_and_its_answer_is_read` (`page.Error should be null but was "not yet"`). The API tests that read the page with `GetFromJsonAsync` failed on the 404 with an exception before the code; their behaviour is pinned by the twins above.

In-process tests written after the code (T-2), not seen red, each proven by the mutation run that kills the mutants of its lines: `TicketDeskNotificationQueueServiceTests.Settings_saved_on_are_read_again_before_the_next_save`, `TicketDeskNotificationDeliveryServiceTests.Settings_saved_on_start_the_delivery_that_was_off`, `A_schedule_that_cannot_be_read_waits_for_the_next_change` and `Each_interval_brings_one_round_on_the_schedule_read_once` (the settings signal that stands in for the original's restart); `TicketDeskPushNotificationSettingsPageTests.A_site_root_that_is_no_url_shows_its_message_and_sends_nothing`, `The_sendgrid_page_shows_and_sends_its_checkboxes`, `A_second_provider_opened_sends_only_its_own_fields` and `An_unknown_provider_type_is_named_in_the_failure`; `TicketDeskPushNotificationSettingsApiTests.Each_provider_field_shows_its_label_prompt_and_help`, `Every_required_provider_field_left_empty_is_refused`, `A_port_that_is_no_number_is_refused`, `Saving_a_provider_without_stored_settings_stores_them`, `A_save_without_application_settings_stores_them_with_the_site_root` and `An_unknown_provider_is_named_in_the_answer`; and the unit tests `NotificationSettingsRulesTests` (the stored JSON's fallbacks, a provider saved beside another, the site root URL's slashes). The first mutation run scored 70.4% with 15 mutants uncovered; these took it to 92.5%.

One of them found a fault of the port: `TicketDeskPushNotificationSettingsApiTests.A_save_stores_empty_texts_as_null_and_has_the_background_work_read_the_settings_again` failed with `response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.BadRequest`: a custom broadcast address emptied in the form came as an empty text, which the e-mail check refuses, where the original's model binding makes it null and saves. The form now takes an empty address as none (`NotificationSettingsContracts.cs`), and `TicketDeskPushNotificationSettingsPageTests.A_custom_address_emptied_is_sent_as_none` pins it on the page.

Two tests changed after they were written, before the port's code existed: `NotificationSettingsParityTests.An_empty_site_root_url_is_stored_empty_and_the_current_one_is_offered` first expected the original to fail on an empty site root URL (a reading of `PushNotificationSettingsController.cs:63`); the reference gate showed that the original stores it empty, and the test was corrected to the original, never the other way round. `NotificationSettingsDemoParityTests.In_demo_mode_the_page_shows_only_the_demo_alert` navigated before the sign-in had ended (its first run on the port read the sign-in page's demo alert); it now waits for the home page as the other parity tests do. Both ran again on the original (reference gate, green) and were seen red on the port.

`TicketDeskNotificationQueueServiceTests` (P-021) changed only in how it builds the service, which takes the settings signal now.

DEV-39 (2026-12-15, after the first review): `TicketDeskNotificationSettingsApiTests.A_second_start_with_a_custom_broadcast_address_keeps_the_queue_on` was written before the fix and seen red, `await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), COUNT(*)) FROM notifications.PushNotificationItems WHERE ContentSourceType = N'ticket';") should not be ["0"] but was ["0"]` (the second start failed on `IX_SubscriberDestination` and switched the queue off); then green after `SubscriberNotificationSetting.SetBroadcastDestinations` (`src/Application/Users/Domain/UsersDomain.cs`) added the custom address only when it is missing. It answers P-021 note Q-1 too.

DEV-40 (2026-12-15, after the walk of job 01M9XTKG): `TicketDeskNotificationSettingsApiTests.A_save_to_all_staff_then_to_a_custom_address_broadcasts_a_new_ticket_to_the_custom_address_only` was written after the code (T-2) and green on its first run, not seen red: the port already behaved so, and no production code changed. With notifications off at the start, a save to all staff and then a save with `helpdesk@example.com` queue a new ticket's broadcast for that address alone; it pins the walk finding of Q-3 under DEV-40 (port only: the original's restart adds admin and staff as well).

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | Out of demo mode, signed in as `admin@example.com`, open the administrator menu (the gears) and choose "Push Notification Settings" | The page: Delivery providers SendGrid Provider (Email) and SMTP Provider (Email), each unchecked and disabled with a Configure link; Notifications Enabled unchecked; background queues checked; the Site Root Url the current root URL; intervals 2, 5 retries, 2; new ticket notifications enabled, to all administrators and help desk staff; exclude own events and consolidation checked, 2 and 10 |
| W-2 | On the page tick Notifications Enabled, set the delivery interval to 5, choose "Send to specified email address", type `Help Desk` and `helpdesk@example.com`, click Save | "Settings saved!" with the note that the server restarted; "At least one provider must be enabled in order for messages to be sent."; the values as saved |
| W-3 | On the page type `https://help.example.com/` in Site Root Url and click Save; then click the link button beside the field | The field shows `https://help.example.com`; the button puts the current root URL in it |
| W-4 | On the page empty Number of Retry Attempts and click Save; then type `help desk` in Site Root Url and click Save | "The Number of Retry Attempts field is required."; then the URL message; nothing saved |
| W-5 | Click Configure beside SMTP Provider (Email); tick Provider Enabled, type a server, port 587, tick Enable SSL, a user name, a password and `helpdesk@example.com` as from address, click Save | Back on the settings page, SMTP checked; Configure again shows the values saved, its password field empty on the port (DEV-19), filled on the original |
| W-6 | On the SMTP form empty SMTP Server Name and click Save | "The SMTP Server Name field is required." and "The SMTP From Address field is required." at their fields; nothing saved; "Back to settings" goes back |
| W-7 | In demo mode, signed in as `admin@example.com`, open the page | Only the demo mode alert under the legend |
| W-8 | Signed in as `staff@example.com`, open `/admin/push-notification-settings` | The access denied page |

## Walk findings

| Finding | Flow | Covered by |
|---|---|---|
| After a save in mode "all" and then a save with a custom address, the original's broadcast destinations keep admin and staff beside the custom address (its restart after the first save added them; a custom-mode start never removes), the port's hold the custom address alone (it runs no broadcast set-up between saves) | W-2 | `TicketDeskNotificationSettingsApiTests.A_save_to_all_staff_then_to_a_custom_address_broadcasts_a_new_ticket_to_the_custom_address_only` (port only, DEV-40) |

## Deviations

DEV-7, DEV-19, DEV-38, DEV-39, DEV-40

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: NotificationSettingsParityTests, NotificationSettingsDemoParityTests).
- **Seen red on the port**: `NotificationSettingsParityTests.The_page_shows_the_stored_settings` red because the page is missing: it failed on the empty page of the stub, the run of 2026-12-15 15:10 (its message was cut from the run's output); `NotificationSettingsParityTests.A_save_stores_the_settings_and_shows_the_page_again` red because the page is missing: Expect(locator).ToHaveValueAsync(expected) failed, Locator("#DeliveryIntervalMinutes"), Expected: "2", Error: element(s) not found; `NotificationSettingsParityTests.An_empty_site_root_url_is_stored_empty_and_the_current_one_is_offered` red because the page is missing: Expect(locator).ToHaveValueAsync(expected) failed, Locator("#siteRootUrl"), Expected: "https://help.example.com", Error: element(s) not found; `NotificationSettingsParityTests.A_number_left_empty_is_refused_with_its_message` red because the page is missing: Expect(locator).ToHaveValueAsync(expected) failed, Locator("#RetryAttempts"), Expected: "5", Error: element(s) not found; `NotificationSettingsParityTests.A_site_root_that_is_no_url_is_refused_with_its_message` red because the page is missing: Expect(locator).ToHaveValueAsync(expected) failed, Locator("#DeliveryIntervalMinutes"), Expected: "2", Error: element(s) not found; `NotificationSettingsParityTests.A_custom_address_that_is_no_email_address_saves_nothing` red because the page is missing: Expect(locator).ToHaveValueAsync(expected) failed, Locator("#DeliveryIntervalMinutes"), Error: element(s) not found; `NotificationSettingsParityTests.Configuring_smtp_stores_and_enables_it` red because the page is missing: it failed on the empty page of the stub, which has no Configure link, the run of 2026-12-15 15:10 (its message was cut from the run's output); `NotificationSettingsParityTests.The_smtp_form_refuses_empty_required_fields` red because the page is missing: a Playwright call timed out on the empty page of the stub, which has no Configure link, the run of 2026-12-15 15:10; `NotificationSettingsDemoParityTests.In_demo_mode_the_page_shows_only_the_demo_alert` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed, Locator("main .alert-warning"), Error: element(s) not found; `TicketDeskPushNotificationSettingsPageTests.The_page_shows_the_stored_settings_and_the_providers` assertion failed: The assertion did not pass within the timeout period, No elements were found that matches the selector '#DeliveryIntervalMinutes'; `TicketDeskPushNotificationSettingsApiTests.A_save_stores_each_value_keeps_the_providers_and_trims_the_site_root` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskPushNotificationSettingsPageTests.Without_a_stored_site_root_the_current_one_is_offered_and_the_button_puts_it_back` assertion failed: The assertion did not pass within the timeout period, No elements were found that matches the selector '#siteRootUrl'; `TicketDeskPushNotificationSettingsPageTests.A_number_left_empty_shows_its_message_and_sends_nothing` assertion failed: The assertion did not pass within the timeout period, No elements were found that matches the selector '#RetryAttempts'; `TicketDeskPushNotificationSettingsApiTests.A_save_with_a_missing_number_or_a_wrong_address_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.BadRequest but was HttpStatusCode.NotFound; `TicketDeskPushNotificationSettingsApiTests.Saving_the_smtp_configuration_stores_it_and_an_empty_password_keeps_the_stored_one` assertion failed: response.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskPushNotificationSettingsPageTests.The_provider_page_shows_its_fields_and_a_save_goes_back_to_the_settings` assertion failed: The assertion did not pass within the timeout period, No elements were found that matches the selector '#SmtpServer'; `TicketDeskPushNotificationSettingsApiTests.Required_provider_fields_left_empty_are_refused_with_their_messages` assertion failed: response.StatusCode should be HttpStatusCode.BadRequest but was HttpStatusCode.NotFound; `TicketDeskPushNotificationSettingsPageTests.A_refused_provider_save_shows_each_message_at_its_field` assertion failed: The assertion did not pass within the timeout period, No elements were found that matches the selector '#SmtpServer'; `TicketDeskPushNotificationSettingsPageTests.In_demo_mode_the_page_shows_only_its_alert` assertion failed: The assertion did not pass within the timeout period, No elements were found that matches the selector 'main .alert-warning'
- **Item gate**: Verification green: roadmap item gate (integration tests: NotificationSettingsParityTests, NotificationSettingsDemoParityTests, TicketDeskPushNotificationSettings, TicketDeskNotificationSettingsApiTests, TicketDeskNotificationQueueServiceTests, TicketDeskNotificationDeliveryServiceTests, TicketDeskNotificationDeliveryApiTests), run again 2026-12-15 after the DEV-40 test was added: 488 unit, 20 architecture and 76 integration tests green.
- **Mutation**: mutation: score 94.1% (killed 270, survived 17, no coverage 0, timeout 0)
- **Flaky**: feature gate failed and passed on an immediate re-run: `TicketCenterParityTests.The_filters_and_the_page_size_change_the_list_and_are_kept`, `TicketDeskNotificationSettingsApiTests.A_save_to_all_staff_then_to_a_custom_address_broadcasts_a_new_ticket_to_the_custom_address_only`
- **Flaky fixed**: `TicketCenterParityTests.The_filters_and_the_page_size_change_the_list_and_are_kept` fixed in 1405b05, `TicketDeskNotificationSettingsApiTests.A_save_to_all_staff_then_to_a_custom_address_broadcasts_a_new_ticket_to_the_custom_address_only` fixed in 1405b05

The feature gate of 2026-12-15 (1,058 of 1,059 integration tests green, 488 unit and 20 architecture tests green) failed on that test of P-008 alone, which passed when run again on its own at once; its format check, which the gate did not reach, ran on its own after `dotnet format Deskizr.slnx` (whitespace and the order of the usings in two P-023 files only) and is clean.

## Review

- **Verdict**: PARITY, 2026-12-15, artifacts/P-023-parity-report-2.md (a fresh parity reviewer pass after DEV-40 was approved, judging the walk recorded below without a new browser walk, as the job asked; the one difference of that walk is DEV-40, approved and pinned by a port-only test). Earlier: DIFFERENCES, 2026-12-15, artifacts/P-023-parity-report.md (the review after the DEV-39 fix; the first review of 2026-12-15, before the fix, was PARITY with 8 flows equivalent; a review of the same day ended NOT WALKED on the browser's connection)
- **Walk-through**: 8 flows EQUIVALENT, 2026-12-15

The walk of record: walked 2026-12-15 (job 01M9XTKG), browser en-US, both out of demo mode on the demo data: the settings page, the plain save and the save with `Help Desk` and `helpdesk@example.com` show the same on both; restarted with the project's tools, the original answers HTTP 500 on `IX_SubscriberDestination` at its second start (DEV-39) where the port keeps running and queues the broadcast of a new ticket. One difference outside DEV-38 and DEV-39: after the same two saves the original's broadcast goes to admin, staff and the custom address, the port's to the custom address alone (Q-3, now DEV-40, approved); W-1 to W-8 walked on both: EQUIVALENT apart from the approved DEV-38, DEV-39 and DEV-40

## Questions

| # | Question | Answer |
|---|---|---|
| Q-1 | The original's delivery uses the provider configuration it loaded at its last start, so a provider configured on its page is used only after the next settings save restarts it; the port's delivery reads the providers at each round (P-022), so a configured provider is used at the next round. Record it as a Change? | Answered 2026-12-15 by Central for the owner (decision 01M9X5VH): recorded as DEV-38, no code change |

| Q-2 | The parity reviewer saw the original fail with HTTP 500 on its restart after a save with a custom broadcast address (a duplicate key on `IX_SubscriberDestination`, `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:174`); the port keeps running. Record it as a Change? | Answered 2026-12-15 by Central for the owner (decision 01M9X5VH): recorded as DEV-39, and the port's start adds the custom address only when it is missing |
| Q-3 | The walk of 2026-12-15 saw the original keep admin and staff as new-ticket broadcast recipients beside a custom address saved after a save in mode "all" (its self-restart after each save runs the broadcast set-up, which in custom mode adds and never removes, `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:112-129`); the port, which re-reads the settings without that set-up, sends to the custom address alone. Recommended: record it as a Change (the port's recipients are what the page promises), with a test that pins the port's list; otherwise run the broadcast set-up on each settings save, as the original's restart does | Answered 2026-12-15 by Central for the owner: recorded as DEV-40, the port mails the custom address only, which is what the settings page says; no production code change |

## Cost

- **Start**: 2026-12-15 14:48
- **End**: 2026-12-15 16:40
- **Elapsed**: 1h 52m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A settings page whose save restarts the original (`HttpRuntime.UnloadAppDomain`) asks the port's hosted services to read the settings again: a signal the save raises and the services watch stands in for the restart, with an in-process test per service.
- A parity test that navigates right after a sign-in waits for the sign-in's own landing page first, or it may read the sign-in page on the port.
