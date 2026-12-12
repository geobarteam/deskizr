# Port note: P-007 Tag auto-complete: `/auto-complete/tag-list?term=` and the tag picker's suggestions

## Item

- **Id**: P-007
- **Name**: Tag auto-complete: `/auto-complete/tag-list?term=` and the tag picker's suggestions
- **Class**: Port

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Web.Client/Controllers/AutoCompleteController.cs:20-49` (the route, the roles, the query and its JSON), `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/ticket-tags.js` (the select2 picker that asks it, with `term`, from two characters on)

The original as it runs: the reference run's Reset with demo data and its Start, the endpoint asked in a browser signed in as the demo help desk user on 2026-12-12 with tags added for the purpose (a term in another case, `%`, `_` and `[` in the term, a leading space, an empty term, no term, more than ten matches, a name on two tickets).

## Target paths

API: `src/Host/TicketDesk/Api/Controllers/AutoCompleteController.cs` (`GET /api/auto-complete/tag-list`, the policy `TicketUsers`)

Application: `src/Application/Tickets/Queries/GetTagList/GetTagListQuery.cs`

Contracts: `src/Contracts/Tickets/TicketsContracts.cs` (`GetTagList`, `TagSuggestionDto`, the Refit interface `ITicketsApi`)

Client: `src/Host/TicketDesk/Client/Tickets/TicketsServiceDelegate.cs`, `src/Host/TicketDesk/Client/ClientRegistration.cs` (the Refit client, the delegate, `TagSuggestionDto[]` in the JSON context)

Tests: `src/Test/Integration/Parity/TagAutoCompleteParityTests.cs`, `src/Test/Integration/Tickets/TicketDeskTagListApiTests.cs`, `src/Test/Integration/Tickets/TicketDeskTagListClientTests.cs`

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| A ticket user gets, as JSON `[{"id":…,"text":…}]` with the tag name in both, the distinct tag names that start with the term: whatever its case (the database's collation), with `%`, `_` and `[` taken as themselves, each name once, in the database's order, at most 10 | `TicketDesk/TicketDesk.Web.Client/Controllers/AutoCompleteController.cs:31-48` | `TagAutoCompleteParityTests.The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten` |
| An empty term (`?term=`) matches every name, the first 10; no term matches none | `TicketDesk/TicketDesk.Web.Client/Controllers/AutoCompleteController.cs:37-38` | `TagAutoCompleteParityTests.The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten` (the rows `""` and `null`) |
| Every ticket user's role gets it: internal users, help desk users (above), administrators | `TicketDesk/TicketDesk.Web.Client/Controllers/AutoCompleteController.cs:21` | `TagAutoCompleteParityTests.Every_ticket_user_gets_the_tag_list` |
| A pending user and an anonymous visitor get none | `TicketDesk/TicketDesk.Web.Client/Controllers/AutoCompleteController.cs:21` | none at the parity level: the role list is P-004's policy `TicketUsers`, pinned there; a parity test of it stayed green on the port before this item's code (a missing route refuses too), so it was removed (R-2); in process, `TicketDeskTagListApiTests.A_pending_user_is_refused` |
| The tag picker asks the suggestions with the term the user typed | `TicketDesk/TicketDesk.Web.Client/Scripts/ticketdesk/ticket-tags.js:34-46` | none: the picker comes with the ticket form (P-011, DEV-27's interop); in process, `TicketDeskTagListClientTests.The_suggestions_are_asked_of_the_tag_list_route_with_the_term` |

## Tests

Every test of the item: each parity test, its in-process twin, and the behaviour both pin, with its DEV-n when it carries one (the DEV listed under Deviations). The Seen red line names each of them.

| Parity test | In-process twin | Behaviour |
|---|---|---|
| `TagAutoCompleteParityTests.The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten` | `TicketDeskTagListApiTests.The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten` | The names that start with the term, distinct, ordered, at most 10; empty term all, no term none |
| `TagAutoCompleteParityTests.The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten` | `TicketDeskTagListApiTests.The_answer_names_its_fields_id_and_text` | The JSON's field names, `id` and `text` |
| `TagAutoCompleteParityTests.Every_ticket_user_gets_the_tag_list` | `TicketDeskTagListApiTests.Every_ticket_user_gets_the_tag_list` | Internal users and administrators get it |
| `TagAutoCompleteParityTests.Every_ticket_user_gets_the_tag_list` | `TicketDeskTagListApiTests.A_pending_user_is_refused` | A pending user is refused (403) |
| `TagAutoCompleteParityTests.The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten` | `TicketDeskTagListClientTests.The_suggestions_are_asked_of_the_tag_list_route_with_the_term` | The client asks the API's route with the term (empty kept, none left out) and reads the answer |

## Flows

- **None**: the suggestions show only in the tag picker of the ticket forms (new ticket, edit ticket), which the port does not have before P-011; the picker and its flow come with that item, whose flows walk it. This item's entry point is the JSON endpoint, and its parity tests ask it on both applications from a signed-in browser: they are its end-to-end comparison.

## Deviations

None of the item's own. The parity tests ask the original at `/auto-complete/tag-list` and the port's API at `/api/auto-complete/tag-list`, as DEV-27 (approved, port-wide: each action's logic in an API controller called with JSON under `/api/`) places it; the assertion is the same on both.

## Proof

- **Reference gate**: Verification green: reference gate (against the original; tests: TagAutoCompleteParityTests).
- **Seen red on the port**: `TagAutoCompleteParityTests.The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten` red because the route is missing: response.Status should be 200 but was 404; `TagAutoCompleteParityTests.Every_ticket_user_gets_the_tag_list` red because the route is missing: response.Status should be 200 but was 404; `TicketDeskTagListApiTests.The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTagListApiTests.The_answer_names_its_fields_id_and_text` assertion failed: await response.Content.ReadAsStringAsync() should be "[{"id":"p007-b","text":"p007-b"}]" but was ""; `TicketDeskTagListApiTests.Every_ticket_user_gets_the_tag_list` assertion failed: response.StatusCode should be HttpStatusCode.OK but was HttpStatusCode.NotFound; `TicketDeskTagListApiTests.A_pending_user_is_refused` assertion failed: response.StatusCode should be HttpStatusCode.Forbidden but was HttpStatusCode.NotFound; `TicketDeskTagListClientTests.The_suggestions_are_asked_of_the_tag_list_route_with_the_term` assertion failed: result.Error should be null but was "Not ported yet."
- **Item gate**: Verification green: roadmap item gate (integration tests: TagAutoCompleteParityTests, TicketDeskTagListApiTests, TicketDeskTagListClientTests).
- **Mutation**: mutation: score 83.3% (killed 5, survived 1, no coverage 0, timeout 0)

The run, 2026-12-12, from the item's base `f03154e`. The reference gate was green on its first run (15 of 15). On the port before the code: the twins 17 of 18 red, on assertions (the client's delegate was a stub registered with the client that answered "Not ported yet.", so the client twin failed on its outcome, not on a missing type); the parity tests 13 of 15 red, the route missing. The two green were the rows of a parity theory `An_anonymous_visitor_and_a_pending_user_get_no_tag_list` and the anonymous row of the twin theory `Only_a_ticket_user_gets_the_tag_list`: a missing route refuses too, so they passed with the feature absent and were removed (R-2); the role list is P-004's `TicketUsers` policy, pinned there, and the pending user's 403 stays pinned in process, seen red. The twin theory, left with its two red rows, became `Every_ticket_user_gets_the_tag_list` (no expected-status argument any more). After the code the client twin failed on its harness (the session store needs the browser's `IJSRuntime`): it now runs in a bUnit context, as `TicketDeskHomeClientTests` does, its assertions unchanged. The reference gate ran again after the test change, green (13 of 13); the item gate 30 of 30 (Unit 189, Architecture 20); the mutation check ran again, the same line. Its survivor, the query's argument null guard, is classified accepted in `_port/items/P-007/mutation-P-007.md`, under the owner's ruling on the same class of survivor in P-005.

ASP.NET Core binds an empty query value to null, where the original's MVC 5 kept `""` (which matches every name, while null matches none): the controller reads the term from the query as it stands. EF Core translates `StartsWith` with the wildcards escaped, as EF6 did. The original's order is the one its `GroupBy` gave on SQL Server, the collation's; the port orders by the name explicitly, which is that order.

## Review

- **Verdict**: <PARITY, DIFFERENCES (n) or NOT WALKED>, <YYYY-MM-DD>, <report path>
- **Walk-through**: <n> flows EQUIVALENT, <YYYY-MM-DD> <!-- only for an item with flows; after the owner's manual validation it ends with ", by the owner", and the next port-item run on the item sets it reviewed -->

## Questions

A bare `Q-3` is this note's own question or the roadmap's; a question of another artefact is named with that artefact before its id, `inventory Q-12` or `reference run Q-5`, never put in backticks.

None.

## Cost

- **Start**: 2026-12-12 02:11
- **End**: 2026-12-12 02:55
- **Elapsed**: 0h 44m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

- A parity test of a refusal (anonymous, a role without the right) is green on the port before the item's code when a missing route also refuses: it then passes with the feature removed (R-2). The role list belongs to the item that ports the policy; an item that only adds an endpoint under it pins the refusal in process, where the status tells a refusal (403) from a missing route (404).
- ASP.NET Core's model binding turns an empty query value into null; an original on MVC 5 that kept `""` needs the value read from the query as it stands. The stack guideline could name it.
