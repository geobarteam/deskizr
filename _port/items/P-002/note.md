# Port note: P-002 Language choice and the request culture

## Item

- **Id**: P-002
- **Name**: Language choice and the request culture: `/language?name=`, the `_culture` cookie for a year, the culture applied to every request, the de-DE and pt-BR resources, the client locale files
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/HomeController.cs:25-38` (SetLanguage)

`TicketDesk/TicketDesk.Web.Client/Infrastructure/Filters/LocalizationFilter.cs:9-21`, `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Filters.cs:21-25` (the culture of every request)

`TicketDesk/TicketDesk.Localization/CultureHelper.cs:26-142` (the valid and implemented cultures, the default, the mapping of a name)

`TicketDesk/TicketDesk.Web.Client/Web.config` (no globalization element: the default culture is en-US)

`TicketDesk/TicketDesk.Localization/`: the 38 de-DE and the 38 pt-BR resource files, each beside its neutral file

`TicketDesk/TicketDesk.Web.Client/Views/Shared/_Layout.cshtml:147-164`, `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Bundles.cs:114-129`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/locale_en-US.js`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/locale_pt-BR.js` (the client locale files; see Behaviour and Q-1)

The original as it runs: the reference run's Reset with demo data and its Start, read through this item's parity tests on 2026-12-10.

## Target paths

`src/Contracts/Localization/CultureHelper.cs` (the default, the valid cultures, the mapping); `src/Contracts/Localization/`: the 76 de-DE and pt-BR resource files, copied as they are beside their neutral files

`src/Host/TicketDesk/Client/Home/Pages/LanguagePage.razor`, `src/Host/TicketDesk/Client/Home/Pages/LanguagePage.razor.cs`, `src/Host/TicketDesk/Client/Home/LanguageViewModel.cs`

`src/Host/TicketDesk/Client/Shared/ClientCulture.cs`, `src/Host/TicketDesk/Client/Shared/BrowserDocument.cs`, `src/Host/TicketDesk/Client/Shared/NavigationReferrer.cs`, `src/Host/TicketDesk/Client/Shared/Services/CultureHandler.cs`, `src/Host/TicketDesk/Client/wwwroot/js/document.js`

`src/Host/TicketDesk/Client/ClientRegistration.cs`, `src/Host/TicketDesk/Client/Program.cs`, `src/Host/TicketDesk/Client/Deskizr.Host.TicketDesk.Client.csproj` (every culture's globalization data)

`src/Host/TicketDesk/Api/Localization/ApiLocalization.cs`, `src/Host/TicketDesk/Api/Program.cs`

`src/Test/Integration/Parity/LanguageParityTests.cs`, `src/Test/Integration/Parity/ParitySelectors.cs` (the language menu's toggle)

`src/Test/Integration/Home/TicketDeskLanguagePageTests.cs`, `src/Test/Integration/Home/TicketDeskLocalizationApiTests.cs`, `src/Test/Unit/Localization/CultureHelperTests.cs`, `src/Test/Unit/Home/ClientCultureTests.cs`, `src/Test/Unit/Home/LanguageViewModelTests.cs`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| A language chosen in the layout's Language menu shows the same page again in that language: the about page's heading and title, the menu's own labels (German "Über TicketDesk 2.5", "Über", "Sprache"; Portuguese "Sobre o TicketDesk 2.5", "Sobre", "Idioma"); English brings the English page back; the address stays the page's | `TicketDesk/TicketDesk.Web.Client/Controllers/HomeController.cs:25-38`, `TicketDesk/TicketDesk.Web.Client/Infrastructure/Filters/LocalizationFilter.cs:9-21` | `LanguageParityTests.Choosing_a_language_in_the_menu_shows_the_same_page_again_in_that_language` (three rows); in-process: `TicketDeskLanguagePageTests.Chosen_from_the_menu_of_a_page_the_cookie_is_written_and_that_page_loaded_again`, `LanguageViewModelTests.Chosen_from_a_page_of_the_client_the_cookie_is_written_then_that_page_is_loaded_again` |
| The choice is the `_culture` cookie: the name, path /, expiring at midnight a year from today | `TicketDesk/TicketDesk.Web.Client/Controllers/HomeController.cs:30-32` | `LanguageParityTests.The_choice_is_kept_in_the_culture_cookie_for_a_year`; in-process: `ClientCultureTests.The_cookie_keeps_the_name_as_given_until_midnight_a_year_from_today` |
| A later visit with the cookie shows every page in its language (home at / and /index, access denied, about) | `TicketDesk/TicketDesk.Web.Client/Infrastructure/Filters/LocalizationFilter.cs:11-20`, `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Filters.cs:23`, the de-DE and pt-BR resources | `LanguageParityTests.A_later_visit_shows_every_page_in_the_language_of_the_cookie` (four rows); in-process: `TicketDeskLanguagePageTests.At_its_start_the_client_takes_the_implemented_culture_of_the_cookie` |
| The cookie's name is mapped to an implemented culture: an implemented one in any case is taken; another valid culture of German or Portuguese gives de-DE or pt-BR; anything else, or no cookie, gives en-US | `TicketDesk/TicketDesk.Localization/CultureHelper.cs:72-127`, `TicketDesk/TicketDesk.Localization/CultureHelper.cs:36-50` | `LanguageParityTests.A_cookie_of_another_culture_shows_the_implemented_culture_of_its_language_or_english` (seven rows); in-process: `CultureHelperTests`, `ClientCultureTests.The_culture_is_the_implemented_one_of_the_cookie_or_english` |
| `/language?name=` opened without a Referer goes to the home page, in the culture the name maps to; the cookie holds the name as given (de-AT, fr-FR) | `TicketDesk/TicketDesk.Web.Client/Controllers/HomeController.cs:30-37` | `LanguageParityTests.The_language_address_without_a_referer_keeps_the_name_as_given_and_goes_home` (three rows); in-process: `TicketDeskLanguagePageTests.Opened_first_the_language_address_goes_back_to_the_documents_referer_or_home`, `LanguageViewModelTests.Opened_first_without_a_referer_the_language_goes_home` |
| `/language?name=` opened with a Referer of this application goes back to that page, its query included | `TicketDesk/TicketDesk.Web.Client/Controllers/HomeController.cs:34-35` | `LanguageParityTests.The_language_address_goes_back_to_the_referring_page_of_this_application`; in-process: `LanguageViewModelTests.Opened_first_the_language_goes_back_to_the_referer_of_the_document`, `LanguageViewModelTests.A_page_of_this_application_is_gone_back_to_and_no_referer_goes_home` |
| A Referer of another site: the original redirects there; the port goes home (DEV-4, port only) | `TicketDesk/TicketDesk.Web.Client/Controllers/HomeController.cs:34-35` | none (DEV-4); in-process: `LanguageViewModelTests.A_page_of_another_site_is_not_gone_back_to_the_visitor_goes_home` (six rows, trait `Deviation` DEV-4), `LanguageViewModelTests.A_page_under_another_base_path_of_the_same_site_is_not_this_application` |
| Every request runs in the cookie's culture: on the port the client sends it to the API in `Accept-Language`, and the API's request localization maps it as the original maps the cookie (DEV-4: the API's messages follow it); the API names the culture in `Content-Language`. No API answer of this item shows a localized text yet, so no parity test can show it | `TicketDesk/TicketDesk.Web.Client/Infrastructure/Filters/LocalizationFilter.cs:9-21` | none; in-process: `TicketDeskLocalizationApiTests.A_request_runs_in_the_implemented_culture_of_its_preferred_language` (nine rows), `TicketDeskLanguagePageTests.Every_call_to_the_API_carries_the_client_s_culture`, `TicketDeskLanguagePageTests.The_named_API_client_carries_the_client_s_culture` |

The client locale files: the layout of the original writes `window.currentCulture` and loads `~/bundles/common_locale_<culture>` (jQuery Globalize's culture, the jQuery validation messages of pt-BR and `Scripts/ticketdesk/locale_<culture>.js`), and the editors' pages load the select2 and summernote locale bundles. On the pages of this item none of them shows anything: the only text they hold is the Watch and Unwatch label of the ticket page (`locale_pt-BR.js`), and the validation and the editors belong to the forms. For de-DE the original has no such bundle, and its request answers 404. The port's forms validate with the resources' messages (DEV-27), so these files are carried with the items whose pages use them; see Q-1.

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | An anonymous visitor (no cookie) opens `/about`, clicks Language, then Deutsch (Deutschland) | The about page again at `/about`, now in German: heading "Über TicketDesk 2.5", title "Über", the menu Startseite, Ticket-Center, Neues Ticket, Konto, Sprache, Über; the about text and the footer stay as the resources have them. The browser keeps the cookie `_culture=de-DE` for the site until midnight a year from today |
| W-2 | After W-1, the visitor clicks Startseite, then opens `/access-denied` | The home page in German ("Willkommen bei TicketDesk 2.5 (Beta)"), then the access-denied page in German ("Zugriff verweigert"): every page runs in the chosen language |
| W-3 | After W-2, on the home page, the visitor clicks Sprache, then Português do Brasil | The home page again at `/`, in Portuguese: "Bem-vindo ao TicketDesk 2.5 (beta)", the change list "TD 2.5 Lista de Mudanças", the menu Página Inicial, Central de Chamados, Novo Chamado, Conta, Idioma, Sobre; the cookie now holds pt-BR |
| W-4 | After W-3, the visitor clicks Idioma, then English | The home page in English again, as W-1 of P-001 shows it; the cookie holds en-US |
| W-5 | A visitor without the cookie types `/language?name=de-DE` into the address bar | The home page at `/`, in German, as in W-2 |
| W-6 | After W-5, the visitor closes the tab and opens `/about` again in the same browser | The about page in German: the choice is kept between visits |

## Deviations

DEV-4 (approved): a Referer of another site goes home on the port, where the original redirects there. Pinned port only by `LanguageViewModelTests.A_page_of_another_site_is_not_gone_back_to_the_visitor_goes_home` (trait `Deviation` DEV-4); every parity test sends a Referer of the application itself or none, and runs on both. DEV-4 also names the client's `Accept-Language` to the API, which `TicketDeskLocalizationApiTests` pins.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: LanguageParityTests).
- **Seen red on the port**: `Microsoft.Playwright.PlaywrightAssertionException : Locator expected to have text` / `Error: element(s) not found 'Über TicketDesk 2.5'` (`Locator("main article header h2")`; the port answered `/language` with its Not Found page), and `Locator expected to have text 'Bem-vindo ao TicketDesk 2.5 (beta)'` / `But was: 'Welcome to  TicketDesk 2.5 (beta)'` (the cookie not read): "Failed!  - Failed:    16, Passed:     3, Skipped:     0, Total:    19". The three green before the code are the en-GB, fr-FR and xx-YY rows of `A_cookie_of_another_culture_shows_the_implemented_culture_of_its_language_or_english`: English is what a port without the feature shows, so they hold as the guard that no other culture is mapped to German or Portuguese
- **Item gate**: Verification green: roadmap item gate (integration tests: LanguageParityTests, TicketDeskLanguagePageTests, TicketDeskLocalizationApiTests).
- **Mutation**: mutation: score 83.3% (killed 269, survived 54, no coverage 0, timeout 1)

The reference gate ran once, 19 of 19 green, after one correction of the test: the original's cookie expired at "2027-12-10T00:00:16" local, not at midnight, because Chromium moves a server's Expires by the gap between the server's Date header and its own clock; `The_choice_is_kept_in_the_culture_cookie_for_a_year` now reads the expiry to the minute. No reference script changed.

The in-process tests were written before the code and seen red on a `NotImplementedException` placed on purpose: `CultureHelperTests`, `ClientCultureTests` and `LanguageViewModelTests`, 44 of 44 red; `TicketDeskLanguagePageTests` 4 of 4 red (after one correction of the harness: bUnit takes a query parameter only through the navigation, "To pass a value to a SupplyParameterFromQuery parameter, use the NavigationManager and navigate to the URI."); `TicketDeskLocalizationApiTests` 7 of 9 red ("response.Content.Headers.ContentLanguage should be [de-DE] but was []"), its two en-US rows green, since en-US is the API's default. After the code: Unit 44 of 44, the in-process Integration classes 13 of 13.

The mutation check ran three times, from base `01b1d87`, with the Unit and Integration projects and `FullyQualifiedName!~Parity`. First: "mutation: score 80.9% (killed 264, survived 62, no coverage 1, timeout 2)", red on one mutant without coverage (`BrowserDocument.GetCookiesAsync`, which only Program.Main calls). Repairs: the start's cookie read moved from Program.Main into `ClientCulture.ReadAsync`, with `At_its_start_the_client_takes_the_implemented_culture_of_the_cookie` (seen red: `System.NotImplementedException`), which also pins that the script module is imported once; `The_named_API_client_carries_the_client_s_culture` for the named client's handler (green on its first run, T-2: its code existed); three null guards, a `Clear()` of a header nothing sets and an unused `Dispose` removed, none of which any input can observe. Second: "mutation: score 81.5% (killed 263, survived 60, no coverage 0, timeout 1)", green; one survivor observable, the valid culture de-LI. Rows de-CH, de-LI and de-LU of `CultureHelperTests` killed it (green on their first run, T-2). Third: the Mutation line above. Its 54 survivors are classified `equivalent` in `_port/items/P-002/mutation-P-002.md`: 53 are entries of the original's list of valid cultures of languages TicketDesk does not implement, or of English, which give en-US listed or not; one is the empty text that stands in for no cookies.

Other gates, 2026-12-10: the feature gate, twice, after the first code and after the mutation repairs: "Verification green: feature gate (every Verification Command, every integration test).", the format check and P-001's parity tests on the port included. The item gate also ran twice, both green with the line above.

The in-process tests and what each catches (R-1):

| Test | Catches |
|---|---|
| `CultureHelperTests` | a name taken without the validity check, the case of an implemented name changed or refused, a close match by another language or with the language's case ignored, a default other than en-US, a German or Portuguese valid culture dropped from the list |
| `ClientCultureTests` | another cookie read as `_culture` (a prefix, a suffix), a value with `=` split, the cookie's expiry taken in UTC or at the time of day, a name normalized before it is stored, the path missing |
| `LanguageViewModelTests` | another site, another scheme or port, or another base path gone back to (DEV-4); the cookie written after the navigation, a navigation that keeps the history entry or does not load the client again; the document's Referer used after a navigation inside the client |
| `TicketDeskLanguagePageTests` | the page, its query parameter, the view model, the browser document or the referrer not registered or not wired; the culture not read at the start; the module imported per call; a client without the culture handler |
| `TicketDeskLocalizationApiTests` | the API's culture not from `Accept-Language`, the preference by quality ignored, a name not mapped as the original maps it, `Content-Language` missing |

## Review

- **Verdict**: PARITY, 2026-12-10, artifacts/P-002-parity-report.md
- **Walk-through**: 6 flows EQUIVALENT, 2026-12-10

First review, 2026-12-10 (job on `port/P-002-language`): the reviewer was started in the foreground with the item id and the job's instruction to walk the flows with the plain browser tools. It walked W-1 to W-6 on the original (reference Reset `--demo` and Start, port 44771) and then on the port (`_tools/port.mjs`, 7070), clearing the cookie between the two, and stopped both. Every flow was equivalent; its reference gate and item gate were green with the lines quoted in Proof. Not counted as differences: the original's two console errors on a German page (its missing de-DE locale bundle, see Q-1), and the empty cookie value for `/language` without a name, which both map to en-US. In W-4 the reviewer did not read the port's cookie back before clearing it; `The_choice_is_kept_in_the_culture_cookie_for_a_year` pins the value on both. `git status --porcelain` was empty before and after the review.

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

- **Q-1**: The roadmap row lists "the client locale files" in P-002. In the original they are script bundles: jQuery Globalize's cultures and the jQuery validation messages of pt-BR, used by the forms; select2's and summernote's locales, used by the editors; and `locale_<culture>.js`, whose only text is the ticket page's Watch and Unwatch label. None of them shows anything on a page of P-002, and the port does not use jQuery validation (DEV-27). Recommended answer: each is carried with the item whose page uses it: the Watch label with P-010 and P-014, the editors' locales with P-011, the validation messages as resources with each form. P-002 carries none of them, and its parity tests show that nothing differs on its pages. Alternative: P-002 carries the Watch strings now as a resource of the client. It does not hold P-002 back. **Answer**: the recommended answer (the owner, given through Central, 2026-12-10): each browser-script language file goes with the item whose page uses it

## Cost

- **Start**: 2026-12-10 10:02
- **End**: 2026-12-10 11:17
- **Elapsed**: 1h 15m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- **Chromium shifts a server cookie's expiry by the server's clock skew.** The original's `_culture` cookie, set to expire at midnight, read back from the browser at 00:00:16: Chromium moves an Expires by the gap between the response's Date header and its own clock. A parity test that pins a cookie's expiry compares to the minute. What the kit should change: `porting-dotnet-framework.md` § The parity harness could say so, beside the cookie reading of a browser-driven test.
- **A Blazor WebAssembly client has no Referer for a navigation inside it.** The original's `/language` goes back to `Request.UrlReferrer`. In the client, a menu link is a navigation without a document load, so `document.referrer` still names the page before the client was loaded. The port follows its own navigations (`NavigationReferrer`, a singleton created in Program.Main before the router) and uses `document.referrer` only on the first page. What the kit should change: the guideline's Redesign notes for a WebAssembly target could name this, for every action of the original that reads the Referer (P-009's change-project is the next).
- **bUnit gives a `SupplyParameterFromQuery` parameter only through the navigation.** Passing it as a parameter throws "To pass a value to a SupplyParameterFromQuery parameter, use the NavigationManager and navigate to the URI." What the kit should change: the scaffold's page test template could show a page with a query parameter.
- **A singleton that is only `IAsyncDisposable` breaks bUnit's synchronous dispose.** "type only implements IAsyncDisposable. Use DisposeAsync to dispose the container." The client's browser-document service keeps its script module for the client's life and needs no dispose. What the kit should change: the architecture guideline could say that a client singleton over a script module disposes nothing, or implements `IDisposable` too.
- **Stryker mutates every entry of an original's lookup table.** The original's list of 280 valid cultures gave a few dozen string survivors per run (a different sample each run), all equivalent but the German and Portuguese entries. What the kit should change: `mutation-check.mjs` could carry a classification over to a survivor of the same file and mutator whose text differs, or the guideline could say to classify such a table once with one reason, after a test pins every entry that can change an outcome.
- **A job's shell rule refuses `$` anywhere in a `node -e` script.** A regular expression with `$` in a `node -e` one-liner was refused ("not a simple command ('$')"), and so was a `gh pr create` with a body from `$(cat <<EOF)`. Glob, a helper script under `artifacts/job-tools/` and `--body-file` did the same. What the kit should change: none in the kit; a job text could say that `$` is refused in a command line.
