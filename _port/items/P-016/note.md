# Port note: P-016 Search: the quick search box and the search page over the index, restricted to the selected project; the index updated after each save and rebuilt at start

## Item

- **Id**: P-016
- **Name**: Search: the quick search box and the search page over the index, restricted to the selected project; the index updated after each save and rebuilt at start
- **Class**: Replace

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/SearchController.cs`, `TicketDesk/TicketDesk.Web.Client/Views/Search/Index.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_QuickSearch.cshtml`, `TicketDesk/TicketDesk.Web.Client/Views/Shared/_Layout.cshtml:92-130`, `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/search.js`, `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Search.cs`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:34-48`, `TicketDesk/TicketDesk.Domain/Model/Extensions/SearchManagerExtensions.cs`, `TicketDesk/TicketDesk.Search.Common/TdSearchContext.cs`, `TicketDesk/TicketDesk.Search.Common/SearchIndexItem.cs`, `TicketDesk/TicketDesk.Search.Lucene/LuceneSearchConnector.cs`, `TicketDesk/TicketDesk.Search.Lucene/LuceneIndexProvider.cs`, `TicketDesk/TicketDesk.Search.Lucene/LuceneSearchIndexItemExtensions.cs`, `TicketDesk/TicketDesk.Search.Lucene/LuceneSearchLocatorProvider.cs`

The original as it runs, by hand in the browser before the tests were written (2026-12-13), after the reference run's Reset `--demo` and Start: the demo data leaves the index empty (its index folder under App_Data holds only its segment files), so "test" and "K1" find nothing; a comment saved on ticket 30 ("Checked the periscope today.") is found by "periscope" a moment later, from the quick search box of the signed-in bar (`/search?term=periscope`), shown as "Showing results from all projects" and one panel: Active, #30, Test Ticket K1 linked to `/ticket/30`, Default, the tags test and moretest, "Low Priority Software Problem", "Assigned To: Admin User", "Owned By: Regular User", the update line, and the first 100 characters of the details followed by "...".

What the original shows that its code does not say at first sight, and that the port follows: the panel's details are the details' HTML without its tags, cut after 100 characters with a blank line and "..." (`TicketDesk/TicketDesk.Web.Client/Views/Search/Index.cshtml`), which the browser shows as one space. A query Lucene's parser cannot read (a lone `(`) fails the original's page with its error page; the port's API answers 500 and its page shows the error page, as a failing call does on every page of the port.

DEV-12 and DEV-13 in what a user sees: the port rebuilds its index from the database at every start, where the original keeps the index it has and only optimizes it; so on the parity tests' first state the port finds the demo tickets and the original does not. The parity tests therefore search only for a word a ticket was given by a save during the test, which both index after the save; the rebuild is pinned on the port only (`TicketDeskSearchApiTests.DEV12_the_index_is_rebuilt_from_the_database_at_start_and_a_search_answers_at_most_20`). The ranking of the results is not compared (DEV-12).

## Target paths

Contracts: `src/Contracts/Tickets/` (TicketsContracts.cs until it was split one type per file, 2026-12-17) (`UpdateSearchIndex`, `SearchTickets`, `SearchResultDto`, `SearchResultsDto`, `ISearchApi`)

Application: `src/Application/Tickets/Domain/` (SearchDomain.cs until it was split one type per file, 2026-12-17) (`SearchIndexItem`, `TicketSearch`, `ISearchIndexGateway`, `ISearchIndexQueueGateway`, `ISearchIndexRepository`, `SearchIndexSetting`), `src/Application/Tickets/Infrastructure/` (SearchInfrastructure.cs until it was split one type per file, 2026-12-17) (`LuceneSearchIndex`, `SavedTicketsChannel`, `LuceneSearchIndexGateway`, `SearchIndexQueueGateway`, `SearchIndexRepository`), `src/Application/Tickets/Handlers/UpdateSearchIndex/UpdateSearchIndexHandler.cs`, `src/Application/Tickets/Queries/SearchTickets/SearchTicketsQuery.cs`, `src/Application/Tickets/Handlers/CreateTicket/CreateTicketHandler.cs` and `src/Application/Tickets/Handlers/PerformTicketActivity/PerformTicketActivityHandler.cs` (the ticket saved queued for the index), `src/Application/ApplicationRegistration.cs` (the index and the channel, one each for the API's life), `src/Application/Deskizr.Application.csproj` and `Directory.Packages.props` (Lucene.Net, Lucene.Net.Analysis.Common and Lucene.Net.QueryParser 4.8.0-beta00018, held back by DEV-12 in `CLAUDE.md`'s Pack values)

API: `src/Host/TicketDesk/Api/Controllers/SearchController.cs`, `src/Host/TicketDesk/Api/Hosting/SearchIndexService.cs` (the hosted service of DEV-13), `src/Host/TicketDesk/Api/Program.cs` (`TicketDesk:SearchIndexPath`, else App_Data/ticketdesk-searchindex under the API's content root, roadmap Q-5)

Client: `src/Host/TicketDesk/Client/Tickets/Pages/SearchPage.razor`, `src/Host/TicketDesk/Client/Tickets/Pages/SearchPage.razor.cs`, `src/Host/TicketDesk/Client/Tickets/SearchViewModel.cs`, `src/Host/TicketDesk/Client/Tickets/SearchServiceDelegate.cs`, `src/Host/TicketDesk/Client/ClientRegistration.cs`; the quick search box (`src/Host/TicketDesk/Client/Shared/QuickSearch.razor`) was the layout's already and is unchanged

Run script: `_tools/port.mjs` (the API's search index in the run folder's searchindex folder, under artifacts, made at start); `.gitignore` (the App_Data folders)

Tests: `src/Test/Integration/Parity/SearchParityTests.cs`, `src/Test/Integration/Parity/ParitySelectors.cs`, `src/Test/Integration/Tickets/TicketDeskSearchApiTests.cs`, `src/Test/Integration/Tickets/TicketDeskSearchPageTests.cs` (with `TicketDeskSearchClientTests`), `src/Test/Integration/Tickets/TicketDeskSearchIndexServiceTests.cs`, `src/Test/Unit/Tickets/TicketSearchTests.cs`, `src/Test/Unit/Tickets/SearchViewModelTests.cs`, `src/Test/Integration/ApiFixture.cs` (a search index folder of its own per test host); the mutation evidence `_port/items/P-016/mutation-P-016.md`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| A ticket saved is taken into the index after the save, its comments with it, and found by a word of them | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.Search.cs`, `TicketDesk/TicketDesk.Web.Client/Models/Extensions/TicketExtensions.cs:34-48`, `TicketDesk/TicketDesk.Search.Lucene/LuceneIndexProvider.cs` | `SearchParityTests.A_comment_saved_on_a_ticket_is_found_by_the_quick_search_and_links_to_the_ticket` |
| The quick search box of the signed-in bar sends its term to `/search?term=`; the page shows the legend, the project line, and each ticket as a panel: status, number, title linked to the ticket, project, tags, priority, category and type, assigned and owning users, details without markup cut after 100 characters | `TicketDesk/TicketDesk.Web.Client/Views/Shared/_QuickSearch.cshtml`, `TicketDesk/TicketDesk.Web.Client/Controllers/SearchController.cs`, `TicketDesk/TicketDesk.Web.Client/Views/Search/Index.cshtml` | `SearchParityTests.A_comment_saved_on_a_ticket_is_found_by_the_quick_search_and_links_to_the_ticket` |
| `/search/{term}` searches as the query does; with a project selected only its tickets are found and the line names it | `TicketDesk/TicketDesk.Web.Client/Controllers/SearchController.cs`, `TicketDesk/TicketDesk.Search.Lucene/LuceneSearchLocatorProvider.cs` | `SearchParityTests.The_term_in_the_path_searches_too_and_a_selected_project_restricts_the_results` |
| Without a term: the legend only, no project line, no result | `TicketDesk/TicketDesk.Web.Client/Controllers/SearchController.cs` | `SearchParityTests.A_search_without_a_term_shows_no_results_and_no_project_line` |
| At most 20 tickets a search; the index rebuilt from the database at start (DEV-12, port only) | `TicketDesk/TicketDesk.Search.Lucene/LuceneSearchLocatorProvider.cs` | `TicketDeskSearchApiTests.DEV12_the_index_is_rebuilt_from_the_database_at_start_and_a_search_answers_at_most_20` |

The search is the ticket users' (`TdAuthorize` with the internal, help desk and administrator roles): a pending user is refused (`TicketDeskSearchApiTests.A_user_without_a_ticket_users_role_is_refused`); the anonymous caller is P-004's fallback policy's (Class rulings), and the client's page sends an anonymous visitor to sign-in by P-004's `PageAuthorization`, which already named `search`.

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `SearchParityTests.A_comment_saved_on_a_ticket_is_found_by_the_quick_search_and_links_to_the_ticket` | `TicketDeskSearchPageTests.The_term_of_the_query_is_searched_and_each_ticket_found_shown_with_a_link` | The quick search and the result's panel, DEV-13 |
| `SearchParityTests.The_term_in_the_path_searches_too_and_a_selected_project_restricts_the_results` | `TicketDeskSearchApiTests.A_comment_saved_is_found_and_a_selected_project_restricts_the_results` | A save indexed, the selected project's filter and line, DEV-13 |
| `SearchParityTests.A_search_without_a_term_shows_no_results_and_no_project_line` | `TicketDeskSearchPageTests.Without_a_term_the_page_asks_nothing_and_shows_only_its_legend` | No term, nothing searched |
| `SearchParityTests.A_click_anywhere_on_a_result_panel_opens_its_ticket` | `TicketDeskSearchPageTests.A_click_anywhere_on_a_result_panel_opens_its_ticket` | The whole panel clickable to its ticket (the walk's finding) |

The other in-process tests of the item, each seen red before the code (assertion failures: the API's 404 where the route was missing, the page's empty markup, the skeleton delegate's "not yet"): `TicketDeskSearchApiTests` (`Without_a_term_nothing_is_searched`, `A_user_without_a_ticket_users_role_is_refused`, `DEV12_the_index_is_rebuilt_from_the_database_at_start_and_a_search_answers_at_most_20`), `TicketDeskSearchPageTests.The_term_of_the_path_is_searched_and_an_unassigned_ticket_is_marked_so`, `TicketDeskSearchClientTests.The_search_is_asked_of_the_search_route_with_the_term`, and `TicketSearchTests` (the details' tags removed and the cut after 100, the ticket as the index takes it), but for two of its rows green on the skeleton: the empty details row and `A_ticket_without_tags_is_indexed_with_none`, whose expected value was the skeleton's.

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | Signed in as the help desk user (`staff@example.com`), open ticket 30 (Test Ticket K1), click Comment, write "Checked the periscope today.", click the form's Comment button; then type "periscope" in the search box of the bar under the menu and press Enter | The search page `/search?term=periscope` (reload it once if the index has not taken the save yet): legend "Search", the line "Showing results from all projects", one panel: Active, #30, Test Ticket K1, Default, the tags test and moretest, "Low Priority Software Problem", "Assigned To: Admin User", "Owned By: Regular User", the update line, the details' first 100 characters and "..." |
| W-2 | On that page, click the panel's title; back on the results, click the panel's details text | Ticket 30's page opens, each time |
| W-3 | Choose NullSoft in the project menu of the bar, then open `/search/periscope` | The line "Showing results from project: NullSoft", no panel; with Default chosen the line names Default and ticket 30 is found again |
| W-4 | Open `/search` without a term | The legend "Search" only: no line, no panel |

## Walk findings

| Finding | Flow | Covered by |
|---|---|---|
| A click anywhere on a result's panel opens its ticket on the original (`search.js` with jquery.clickable), only the title's link did on the port | W-2 | `SearchParityTests.A_click_anywhere_on_a_result_panel_opens_its_ticket` |

## Deviations

DEV-12 (approved): Lucene.Net 4.8 in the API with the same fields and query parsing, its index in the API's data folder and rebuilt from the database at start; the ranking is not compared (`TicketDeskSearchApiTests.DEV12_the_index_is_rebuilt_from_the_database_at_start_and_a_search_answers_at_most_20`). DEV-13 (approved): the index updated after a save by a background queue served by a hosted service of the API; the parity tests wait for the ticket to be found after its save, on both. DEV-7 (approved, port-wide): the search is a read, a `GET` of the API, and changes no state.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: SearchParityTests).
- **Seen red on the port**: `SearchParityTests.A_comment_saved_on_a_ticket_is_found_by_the_quick_search_and_links_to_the_ticket` red because the page is missing: Expect(locator).ToBeVisibleAsync() failed, Locator("main fieldset legend") element(s) not found; `TicketDeskSearchPageTests.The_term_of_the_query_is_searched_and_each_ticket_found_shown_with_a_link` assertion failed: Texts(cut, "main fieldset .panel.clickable .panel-heading .panel-title") should be ["Active", "#30", "Test Ticket K1"] but was []; `SearchParityTests.The_term_in_the_path_searches_too_and_a_selected_project_restricts_the_results` red because the page is missing: Expect(locator).ToBeVisibleAsync() failed, Locator("main fieldset legend") element(s) not found; `TicketDeskSearchApiTests.A_comment_saved_is_found_and_a_selected_project_restricts_the_results` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `SearchParityTests.A_search_without_a_term_shows_no_results_and_no_project_line` red because the page is missing: Expect(locator).ToHaveTextAsync(expected) failed, Locator("main fieldset legend") Expected: "Search" element(s) not found; `TicketDeskSearchPageTests.Without_a_term_the_page_asks_nothing_and_shows_only_its_legend` assertion failed: Texts(cut, "main fieldset legend") should be ["Search"] but was []; `SearchParityTests.A_click_anywhere_on_a_result_panel_opens_its_ticket` red because the page is missing: Expect(page).ToHaveURLAsync(expected) failed, Expected: "https://localhost:7070/ticket/33" Received: "https://localhost:7070/search?term=bathysphere"; `TicketDeskSearchPageTests.A_click_anywhere_on_a_result_panel_opens_its_ticket` assertion failed: navigation.Uri should be "http://localhost/ticket/30" but was "http://localhost/search?term=periscope"
- **Item gate**: Verification green: roadmap item gate (integration tests: SearchParityTests, TicketDeskSearchApiTests, TicketDeskSearchPageTests, TicketDeskSearchClientTests).
- **Mutation**: mutation: score 100% (killed 117, survived 0, no coverage 0, timeout 0)

The run, 2026-12-13, from the item's base `acff7a4`. Before the code the port had compile-only skeletons (the contracts, `TicketSearch` answering empty values, a client delegate answering a failure, a search page with an empty `main`); the API had no search route. First item gate: Unit 370, Architecture 20, Integration 12 of the filter. The first mutation run scored 92% (5 survivors, 4 mutants without coverage): an Edit's queueing, the results' order, the setting's key and the default folder, the path's term before the query's, a failed search, the hosted service's log of a failure, and the forced unlock of a found index lock. Tests written after the code for them, each green on its first run, are not seen red (T-2), the mutation check shows they can fail: `TicketDeskSearchApiTests.A_ticket_edited_is_found_by_its_new_title`, `TicketDeskSearchApiTests.A_new_ticket_is_found_and_a_title_match_comes_before_a_comment_match` (the new ticket's queueing too), `TicketDeskSearchApiTests.The_index_stands_in_the_folder_the_setting_names`, `TicketDeskSearchPageTests.The_term_of_the_path_comes_before_the_term_of_the_query`, `SearchViewModelTests.A_failed_search_fails_the_page`, `TicketDeskSearchIndexServiceTests.A_failed_update_is_logged_and_the_next_tickets_saved_are_still_indexed`. The default folder moved from `Program.cs` into `SearchIndexSetting.From`, test first (`TicketSearchTests.The_index_stands_in_the_folder_the_setting_names_else_in_App_Data`, seen red: the empty and the missing setting gave the content root itself). The forced unlock was removed, not tested: the original removes Lucene 3's lock file that a crashed process left; Lucene 4.8's native lock is released by the system when its process ends, so a lock found belongs to a live writer, which must not be taken over. Last run: 99.1%, the one survivor classified equivalent in `mutation-P-016.md`. The item gate ran again after them: Unit 374, Architecture 20, Integration 17 of the filter. The first feature gate was red on `TicketDeskSearchApiTests.The_index_stands_in_the_folder_the_setting_names`, a fault of the test, not a flaky run: it looked at the folder before anything had opened the index, which the API opens at its first use; the test now searches first. The item gate then ran again (green, as above), and the feature gate once more: green (Unit 374, Architecture 20, Integration 797, the format check). The parity review of 2026-12-14 answered DIFFERENCES (1), `artifacts/P-016-parity-report.md`: the original's whole result panel is clickable, the port's only its title link; the item went back to `in progress`. The parity test first, green on the original (reference gate, 4 of 4), red on the port with its twin (above; the twin first failed on bUnit's missing handler, then, with a handler that did nothing, on its assertion), then the code (`SearchViewModel.OpenTicket`, the panel's click), the item gate (Integration 19 of the filter), the mutation check and the feature gate again. A verify of 2026-12-14 found the survivor changing between runs and the committed one unclassified: `TicketDeskSearchApiTests.With_one_project_the_results_have_no_project_line` was added (written after the code, for the mutation check, not seen red, T-2) and kills the project line mutant of `SearchTicketsQuery.cs:58`; the run of 2026-12-14 left one survivor, `SearchInfrastructure.cs:126`, classified equivalent in `mutation-P-016.md`; item gate green (Integration 20 of the filter), format check green. A second verify of 2026-12-14 found that survivor unstable too: `TicketDeskSearchApiTests.A_save_indexes_only_the_tickets_it_saved` was added (written after the code, for the mutation check, not seen red, T-2). It changes a ticket's title in the database behind the API, saves another ticket, waits until that save is found, and asserts that the changed title is not found. That kills the Block removal of the saved ids' filter at `SearchInfrastructure.cs:126` by its outcome, not by timing: under the mutant the one update that indexes the saved ticket reindexes every ticket, so the saved ticket and the changed title are committed together. The `:52` mutant (`userId is null` set to false) reaches only `Name(null)`, which no ticket gives (AssignedTo is guarded at `:70`, Owner and LastUpdateBy are NOT NULL). Stryker credits its kill to the whole batch of search tests, so no single test is aimed at it, and none can be without a null user id. Two mutation runs from `acff7a4` agree: 100%, 117 killed, no survivor. After them: reference gate green (4 of 4), item gate green (Unit 374, Architecture 20, Integration 21 of the filter), feature gate green (Unit 374, Architecture 20, Integration 801, the format check).

## Review

- **Verdict**: PARITY, 2026-12-14, artifacts/P-016-parity-report.md
- **Walk-through**: 4 flows EQUIVALENT, 2026-12-14

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

None. Where the index stands is roadmap Q-5's answer: a setting, `TicketDesk:SearchIndexPath`, for the App Service's `/home` storage, the API's content root's `App_Data` without it.

## Cost

- **Start**: 2026-12-13 23:00
- **End**: 2026-12-14 00:35
- **Elapsed**: 1h 35m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A port whose target rebuilds an index at start (DEV-12) and an original whose seeded data leaves its index empty do not agree on the first state: the parity tests search only for a word a save in the test gave a ticket, and pin the rebuild on the port only, under its deviation.
- Lucene.Net's only line for modern .NET is a prerelease: BR-30's held-back line, in the Pack values, is the one written form that lets the version check pass a prerelease the owner approved.
- A Lucene index has one writer per folder: the integration fixture gives every test host a folder of its own, or test classes that run side by side lock each other out.
