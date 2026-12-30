# Port note: P-017 Search index management

## Item

- **Id**: P-017
- **Name**: Search index management: remove the index, rebuild it from all tickets
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/SearchManagerController.cs`
`TicketDesk/TicketDesk.Web.Client/Views/SearchManager/Index.cshtml`
`TicketDesk/TicketDesk.Localization/Views/SearchManager/Index.resx`
`TicketDesk/TicketDesk.Search.Lucene/LuceneIndexProvider.cs:45-92`
`TicketDesk/TicketDesk.Search.Lucene/LuceneSearchLocatorProvider.cs`

## Target paths

`src/Contracts/Tickets/` (TicketsContracts.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Domain/` (SearchDomain.cs until it was split one type per file, 2026-12-17)
`src/Application/Tickets/Handlers/RemoveSearchIndex/RemoveSearchIndexHandler.cs`
`src/Application/Tickets/Infrastructure/` (SearchInfrastructure.cs until it was split one type per file, 2026-12-17)
`src/Host/TicketDesk/Api/Controllers/SearchManagerController.cs`
`src/Host/TicketDesk/Client/ClientRegistration.cs`
`src/Host/TicketDesk/Client/Tickets/SearchManagerViewModel.cs`
`src/Host/TicketDesk/Client/Tickets/Pages/SearchManagerPage.razor`
`src/Host/TicketDesk/Client/Tickets/Pages/SearchManagerPage.razor.cs`
`src/Test/Integration/Parity/SearchManagerParityTests.cs`
`src/Test/Integration/Parity/ParitySelectors.cs`
`src/Test/Integration/Tickets/TicketDeskSearchManagerApiTests.cs`
`src/Test/Integration/Tickets/TicketDeskSearchManagerPageTests.cs`
`src/Test/Unit/Tickets/SearchManagerViewModelTests.cs`

## Behaviour

| Behaviour | Source | Parity test |
|---|---|---|
| `/admin/search-manager`, from the administrator menu's "Search Management": title "Search Manager", header "Manage Search", the actions "Remove Search Index" and "Populate Search Index", no outcome | `TicketDesk/TicketDesk.Web.Client/Views/SearchManager/Index.cshtml` | `SearchManagerParityTests.The_search_manager_shows_its_header_and_its_two_actions` |
| Remove deletes the index and shows "Removed"; a search then fails (the original's searcher finds no index files: a server error), until the index is populated or a ticket saved | `TicketDesk/TicketDesk.Search.Lucene/LuceneIndexProvider.cs:75-92` | `SearchManagerParityTests.Remove_empties_the_index_and_populate_rebuilds_it_from_every_ticket` |
| Populate rebuilds the index from every ticket and shows "Populated" alone; a search finds the tickets again | `TicketDesk/TicketDesk.Web.Client/Controllers/SearchManagerController.cs` | `SearchManagerParityTests.Remove_empties_the_index_and_populate_rebuilds_it_from_every_ticket` |
| Administrators only: another user is refused both actions (the page's refusal is P-004's, pinned there with `admin/search-manager`) | `TicketDesk/TicketDesk.Web.Client/Controllers/SearchManagerController.cs` | `TicketDeskSearchManagerApiTests.A_user_who_is_no_administrator_is_refused` (API only: the original's actions are pages, P-004 pins their refusal) |

## Tests

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `SearchManagerParityTests.The_search_manager_shows_its_header_and_its_two_actions` | `TicketDeskSearchManagerPageTests.The_page_shows_its_header_and_its_two_actions_and_no_outcome` | The page, its header and its two actions |
| `SearchManagerParityTests.Remove_empties_the_index_and_populate_rebuilds_it_from_every_ticket` | `TicketDeskSearchManagerApiTests.Remove_deletes_the_index_and_populate_rebuilds_it_from_every_ticket` | Remove, the failing search after it, populate; the actions are POSTs, DEV-7 |
| `SearchManagerParityTests.Remove_empties_the_index_and_populate_rebuilds_it_from_every_ticket` | `TicketDeskSearchManagerApiTests.A_user_who_is_no_administrator_is_refused` | Administrators only |
| `SearchManagerParityTests.Remove_empties_the_index_and_populate_rebuilds_it_from_every_ticket` | `TicketDeskSearchManagerClientTests.Each_action_is_posted_to_its_route` | Each action posted to its route, DEV-7 |
| `SearchManagerParityTests.Remove_empties_the_index_and_populate_rebuilds_it_from_every_ticket` | `SearchManagerViewModelTests.A_failed_action_fails_the_page_and_shows_no_outcome` | A failed action shows the error page and no outcome |

The page tests `TicketDeskSearchManagerPageTests.Remove_asks_the_api_and_shows_removed` and `TicketDeskSearchManagerPageTests.Populate_asks_the_api_and_shows_only_populated` pin the outcome lines on the page; they were red before the page existed, on the missing buttons.

## Flows

| # | Flow | Outcome |
|---|---|---|
| W-1 | Signed in as `admin@example.com`, open the administrator menu (the gears) and choose "Search Management" | The "Search Manager" page: "Manage Search", the actions "Remove Search Index" and "Populate Search Index", no outcome line |
| W-2 | On the search manager, choose "Remove Search Index"; then search `K1` in the quick search box | "Removed" under the first action; the search then shows the error page and no result (the error page's content is DEV-3's) |
| W-3 | On the search manager, choose "Populate Search Index"; then search `K1` | "Populated" under the second action, and no "Removed"; the search shows "Test Ticket K1" |
| W-4 | Signed in as `staff@example.com`, open `/admin/search-manager` | The access denied page (no administrator menu either) |

## Deviations

DEV-7, DEV-51 (approved by the owner on 2026-12-25; no code change: the parity tests run on a start of the original of their own, `SearchManagerParityGroup`)

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: SearchManagerParityTests).
- **Seen red on the port**: `SearchManagerParityTests.The_search_manager_shows_its_header_and_its_two_actions` red because the page is missing: Expect(page).ToHaveTitleAsync(expected) failed, Expected pattern: /Search Manager/, Received string: "TicketDesk"; `SearchManagerParityTests.Remove_empties_the_index_and_populate_rebuilds_it_from_every_ticket` red because the page is missing: Locator.ClickAsync: Timeout 30000ms exceeded, waiting for Locator(".body-content .contentContainer > div > button").GetByText("Remove Search Index"); `TicketDeskSearchManagerPageTests.The_page_shows_its_header_and_its_two_actions_and_no_outcome` assertion failed: No elements were found that matches the selector '.contentContainer h2'; `TicketDeskSearchManagerApiTests.Remove_deletes_the_index_and_populate_rebuilds_it_from_every_ticket` assertion failed: removed.StatusCode should be HttpStatusCode.NoContent but was HttpStatusCode.NotFound; `TicketDeskSearchManagerApiTests.A_user_who_is_no_administrator_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.Forbidden but was HttpStatusCode.NotFound; `TicketDeskSearchManagerClientTests.Each_action_is_posted_to_its_route` assertion failed: (await search.RemoveIndexAsync(CancellationToken.None)).Error should be null but was "missing"; `SearchManagerViewModelTests.A_failed_action_fails_the_page_and_shows_no_outcome` assertion failed: Task should throw System.InvalidOperationException but did not
- **Item gate**: Verification green: roadmap item gate (integration tests: SearchManagerParityTests, TicketDeskSearchManagerApiTests, TicketDeskSearchManagerPageTests, TicketDeskSearchManagerClientTests).
- **Mutation**: mutation: score 100% (killed 20, survived 0, no coverage 0, timeout 0)

## Review

- **Verdict**: PARITY, 2026-12-14, artifacts/P-017-parity-report.md
- **Walk-through**: 4 flows EQUIVALENT, 2026-12-14

## Questions

- Q-1: After "Remove Search Index" the original's search fails with a server error until the index is populated or a ticket is saved; the port follows the source (its search fails and shows the error page). Recommended: keep it as ported, since BR-1 makes the original's code the truth and no user is meant to search an index an administrator just removed. Alternative: the owner proposes a Change deviation in which a search after removal shows no result in place of the error page.

## Cost

- **Start**: 2026-12-14 04:32
- **End**: 2026-12-14 05:16
- **Elapsed**: 0h 44m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- The original's admin views (such as `Views/SearchManager/Index.cshtml`) are not wrapped in `<main>`, unlike its other views: a parity selector for them starts at the layout's `.body-content`.
