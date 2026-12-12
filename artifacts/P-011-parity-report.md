# P-011 parity report (2026-12-12)

Verdict: DIFFERENCES (2). Both are visible effects of the Q-1 library upgrades (summernote 0.9.1, select2 4.2.0) that carry no approved deviation; every flow's functional behaviour (fields, lists, validation, saved state, navigation) is equivalent.

## Gates
- Reference gate (`--reference NewTicketParityTests`): green, 6 of 6. Last line: `Verification green: reference gate (against the original; tests: NewTicketParityTests).`
- Item gate (`--slice` NewTicketParityTests, TicketDeskNewTicketApiTests, TicketDeskNewTicketPageTests, TicketDeskNewTicketClientTests, TicketDeskTicketEditorTests, NewTicketsTests): green, Unit 255, Architecture 20, Integration 41. Last line: `Verification green: roadmap item gate (...)`.
- Not re-done in this review: a line-by-line code listing of the original (step 2) and the weak-test audit. The six parity tests pass on both code bases and carry no DEV id; the note's Tests table names a twin for each behaviour.

## Walk-through setup
Browser: Playwright Chromium; `navigator.language` confirmed `en-US` (languages `en-US,en`), no change needed. Original started by `reset.mjs --demo` and `start.mjs` (http://localhost:44771/), port by `port.mjs reset` and `start --demo` (https://localhost:7070/). All five addresses were free before the start. Both stopped afterwards, browser closed. Demo password 123456. The Markdown setting of W-7 was written on both disposable databases (`TicketDeskReference`, `Deskizr`).

## Flows (original first, then port)
- **W-1 equivalent.** staff, New Ticket: same fields, lists and chosen values (Project `-- select --`, Default, NullSoft; Type, Category, Priority lists; Owner HelpDesk User chosen; Assigned To unassigned chosen; the demo-mode notice; Create, Back to List); Back to List opens the Ticket Center on both. Only the rich editor's toolbar content differs (Difference 1).
- **W-2 equivalent.** Empty Create: The Project/Title/Type/Category field is required. and This field is required. (Details) on both; 500+ character title, `abc`, `x1`: the max length 500 message and both "must be a number" messages, page stays, identical text.
- **W-3 equivalent.** Ticket #38 created on behalf of Regular User: Active, Default, tags printer and fire, High Priority Hardware Problem, Assigned Admin User, Owned Regular User, text, Created By HelpDesk User, Estimated Duration 2.00, Subscribers Regular User and Admin User, activity "created the ticket on behalf of Regular User": identical text on both.
- **W-4 equivalent.** user, NullSoft chosen: no Priority/Owner/Assigned To, NullSoft selected; created ticket: Owned Regular User, Assigned Unassigned, Subscribers Regular User, activity "Regular User created the ticket": identical on both.
- **W-5 equivalent apart from Difference 2.** `te` offers te/test, `mo` offers mo/moretest, chosen tags and `new,` become choices (test, moretest, new) on both; 2-character minimum on both; the message after one character differs by one letter.
- **W-6 equivalent.** Click Due Date opens a calendar (December 2026, Today, Clear); choosing 24 writes 12/24/2026 and closes it; Clear empties the field and closes it, on both.
- **W-7 equivalent.** Markdown editor with button bar and Edit/Preview; Preview shows "Some bold text" with bold rendered, Edit shows the typed text again; the created ticket #40 shows bold rendered (signed in as staff on the port, user on the original, so only the owner differs by sign-in).

## Differences
1. **Rich text editor toolbar and defaults (W-1, W-3).** The port's summernote 0.9.1 dialogs offer text and background colour pickers and an Insert Video URL (YouTube, Vimeo, ...) that the original's 0.6.7 does not, and the editor's default font reads Calibri 16 where the original shows Arial 11. A user can do something on the port that is not possible on the original. No DEV covers it (the note's Q-1 answer approves the upgrade; BR-30 asks that a user-visible change be proposed as a deviation and decided by the owner).
2. **Tag picker message (W-5).** After one typed character the original says `Please enter 1 or more character`, the port says `Please enter 1 or more characters` (select2 4.2.0's text). Same remedy: a deviation, or the text kept.

## Notes
- Original: the Tags editor field is an `input`; port: a `select multiple`. Markup only, not a difference.
- Verdict is not PARITY because of the two differences above; no flow failed to be walked.
