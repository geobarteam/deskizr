# Spec: DesignSystem (Deskizr on the Digiverse design system)

## Status

- 2026-12-30: branch `feature/design-system` from `main` at 17fe21c (the finished port, merged by pull request 12; `dev` holds the same files).
- 2026-12-30: investigation done and spec written, in a job without an interview: every question for the owner stood under Open questions. Critic run: 7 blocking findings, corrected. Not approved yet.
- 2026-12-30: the owner, Geoffrey, answered the seven open questions, each as recommended:
  1. **The way of working**: Deskizr moves to the kit's full feature workflow (level 3, started by hand) before slice 1. Done the same day.
  2. **A new version of the design system** is ordered before slice 21: German and Portuguese texts, replaceable words in the light and dark menu, and a light area inside dark pages.
  3. **Name and logo**: "Deskizr" with the Digiverse mark in the top bar.
  4. **The six small differences** LD-2 to LD-6 and LD-8 are approved.
  5. **The port's list**: new rows may be added at the end of the closed port's deviation list.
  6. **Download limit**: the first download may grow by at most 1.5 MB, compressed.
  7. **When users get it**: all at once. Nothing goes to `dev` before every page is converted, except what the owner approves separately.
- 2026-12-30: corrections before the approval was recorded, none of which changes the behavior: the two parity cases of the visitor's account menu, which rule BR-2 already changes, added to the table of cases that break on purpose; five test files added to the rows of slices 1 and 2; how the new rows of the port's list are written; when the link to the pages' own styles is added; how slice 1 measures the download; what may not run at the same time.
- 2026-12-30: **spec approved by the owner**, its Scaffold included.
- 2026-12-30: amended: facts brought up to date after the repairs DEV-53 (dates) and DEV-54 (durations) and the return address check, all three now in this branch. No scope, criterion, slice or order changed. The spec stays approved: the owner gave the go for finishing this work, these corrections included, on 2026-12-30 in the conversation with Central.
- 2026-12-31: **slices 1, 2 and 3 are built** and accepted by Central on independent checks, on 2026-12-30 and 2026-12-31. The owner's own look at them is still to come.
- 2026-12-31: **download measured in slice 1**, as its build job reported it: from 3.50 to 4.06 MB, in this spec's way of counting (Download size), a growth of 0.56 MB, below the owner's limit of 1.5 MB. AC-30 keeps its own starting figure, 3.45 MB.
- 2026-12-31: decided by Central for the owner, who may overrule:
  - The final review compares this feature's changes from `b2f3f14`, not from `17fe21c`. What changed in the API and the application layer between the two are repairs, which reach `main` separately; the rest is the kit's update and this spec's own documents.
  - A visitor who is not signed in sees the search on every screen, as BR-2 has it.
  - GAP-8, GAP-9 and GAP-10 of `_docs/design-system/gaps.md` go on the list for the design system version ordered before slice 21, if they are faults of the design system.

This is F-001 of `_port/roadmap-features.md`.

## Goal

**As a** user of Deskizr, **I want to** work in a modern, calm interface that also works on my phone and in the dark, **so that** Deskizr feels like a product of today and like the other Digiverse applications.

### What the owner gets

- Every page in the Digiverse look: one frame with a navigation on the left, a top bar with search, project switch, language and the user's menu, and the same buttons, fields, tables and messages everywhere.
- Light and dark mode. Deskizr follows the computer's or phone's setting, and the user can choose.
- Pages that work on a phone, with the keyboard alone and with a screen reader, tested on every page.
- One place for the look: a later version of the design system changes Deskizr without redoing its pages.

### What stays as it is

- Every address, field, rule, message, right and list. Whoever could do something still can, and nobody can do more.
- The API, the database, the search, the notifications and the e-mails, their look included.
- English, German and Brazilian Portuguese.
- The two text editors (formatted text and Markdown), so every existing ticket stays readable and editable.

The few places where a user would notice more than the look are listed under Differences to decide.

## Findings

- **Reference feature**: none fits: this feature changes how every page is drawn and nothing behind it. The first converted page with a list (the ticket center) becomes the example for later pages.
- **What exists today**: the client has 26 pages with an address, one layout, an empty layout for the first-run setup, and five shared parts. They are written on Bootstrap 3 with the original's own stylesheet, Font Awesome and Glyphicons icons, and five browser libraries, four of them on jQuery: a formatted text editor (summernote), a Markdown editor (pagedown), a tag picker (select2 with jQuery UI for dragging), a date picker and an upload area (dropzone, without jQuery). Logic is in view models, which the pages only call. (Every `.razor` file of the client read, and `wwwroot/js/`.)
- **The design check today**: 1,171 faults in 18 files, of which 1,125 are in four stylesheets; three of these go, the fourth is rewritten. `inventory.md` beside this spec has the counts per file. (`node scripts/design-system.mjs check`, 2026-12-30.)
- **The design system**: version 1.0.1, public on nuget.org without a token, built on MudBlazor 9.5.0 or newer 9.x. Its parts: application shell, logo, light and dark toggle, user menu, tenant switch, page header, data table, empty state, form section, form actions, validation summary, and a sign-in screen. (Its adoption guide, which is the same in the published package, and its source read.)
- **What it lacks for Deskizr**, each read in its source:
  - its texts are in English, Dutch and French; there is no German and no Portuguese, which fall back to English;
  - the light and dark toggle has fixed English words ("Colour mode", "System", "Light", "Dark"), in every language, that an application cannot replace;
  - the shell does not pass on a replacement for "Sign in" and "Sign out", though the user menu has one;
  - its sign-in screen is for a code sent by e-mail, not for a user name and a password;
  - its data table sorts by one column, does not open on a given page, hides its pager when there is one page, and offers no row colour; Deskizr's ticket list sorts by several columns, has a page in its address and marks tickets that are due;
  - its colours have no way to keep one part of a page light while the page is dark;
  - it has no rich-text editor (its guide says: the application keeps its own), no tag field and no list of attached files.
- **Dates today**: the calendar on the ticket forms writes a date in the order the chosen language reads it, and the API reads it in that language, so the day picked is the day saved, on a new ticket and on Edit (repaired on 2026-12-30, DEV-53; tried in a browser on both applications). Only the original still has the fault: its calendar always writes month/day/year, whatever the language. Typed text that is no date is still dropped without a message.
- **Durations today**: the estimated and the actual duration are read in the visitor's language, on a new ticket and on Edit, by the page's check and by the API, and a thousands separator is refused (repaired on 2026-12-30, DEV-54; tried in a browser on both applications). The original reads them in its server's own number format.
- **MudBlazor's own words** (such as the date picker's and the pager's button names) are English and can be replaced by the application through MudBlazor's localizer. (The package's documentation file.)
- **Tests**: 1,807 cases, as the feature gate of 2026-12-30 ran them after the repairs: 360 comparison ("parity") cases in 30 classes, 278 page cases in 45 classes that render the client in memory, 604 other integration cases, 544 unit cases, 21 architecture cases. After slice 3, as both gates ran them on 2026-12-31: 1,850 cases, of which 1,285 integration (the same 360 parity cases among them), 544 unit and 21 architecture. (`inventory.md` keeps the counts from before the repairs.) Parity tests find elements through one map per application.
- **Download**: see Download size.
- **Risk areas touched**: authentication and identity (sign-in, registration, own account, user administration, first-run setup: their pages, not their rules), personal data (the same pages), e-mail and notifications (their settings pages). The database schema is not touched.
- **Options considered**:
  - *Restyle Bootstrap with the design system's colours*: cheap, but keeps Bootstrap 3 and jQuery, gives no dark mode worth having and shares nothing with other applications. Not chosen.
  - *Convert everything in one step*: one very large change nobody can review. Not chosen.
  - *Page by page behind the new frame*, old and new styles side by side until the last page: chosen; it is what the design system's guide prescribes.

## Constraints

- ⚠️ **Authentication and identity, personal data**: the sign-in, registration, account, user administration and first-run pages change only in how they look. The owner checks on each that the same refusals and messages appear.
- ⚠️ **E-mail and notifications**: only the settings pages change. A stored mail password is never written into a page, as today.
- **What must not change**: no file of the API, the application layer or the migrations. In the contracts project only texts are added. No rule, right, message, address, request or answer changes, apart from what the owner approves under Differences to decide. No security header is loosened: the design system's files are served from Deskizr's own address, and nothing is loaded from another site.
- MudBlazor comes with the design system; Deskizr never names its version. The design system's version stands in one place and changes only on the owner's request.
- Nothing of this feature goes to `dev` before every page is converted, except what the owner approves separately.
- Deskizr has no tenants yet: the design system's tenant colours are not used (feature F-002).
- The original application is never changed, and the parity tests keep running against it.
- The repository is public: no secret and no personal data in a test, a screenshot or this spec.

## Behavior

### Rules

No rule below adds an error message. The one new message is the date's (LD-8): "{0} is not a valid date.", with the field's label, in the three languages.

| # | Rule |
|---|------|
| BR-1 | **One frame.** Every page but the first-run setup stands in the design system's shell. The shell never disappears between two pages. The first-run setup has the theme but no navigation, as today. |
| BR-2 | **The same menu.** Navigation: Home (when the home page is on), Ticket Center, New Ticket, Settings with its six entries, About. Top bar: search, project switch (two projects or more), language. User menu: name, My Account, Log Off. A visitor who is not signed in sees Sign In, and Register when registration is on. Every entry keeps its text and address. Who sees Settings: difference LD-2. |
| BR-3 | **The current page is marked** in the navigation, for the eye and for a screen reader, on the same addresses as today; Home on both of its addresses. |
| BR-4 | **Menus** open and close with the mouse and the keyboard, and close on Escape, on a click outside and after a choice. |
| BR-5 | **Tokens only.** Colours, spacing, corners and fonts come from the design system. No page has a colour of its own. |
| BR-6 | **Field by field.** Every field keeps its label, start value, order, limits and message. A message appears at the same moment: where a field validates while typing today, it still does. A field's message stands under the field and, on forms that have a summary, in the summary too. |
| BR-7 | **One main button per view.** Save, Sign In and the like are filled; other actions are outlined; back and cancel are plain. A delete is red. Deleting a project or a user and resetting the lists ask first, as today; the other actions ask nothing, as today. |
| BR-8 | **Dialogs** (reset lists, delete project, delete user) keep their text, choices and results. Focus moves into the dialog and back to the button that opened it. Escape is the same as Cancel. |
| BR-9 | **Titles.** Each page has one main heading, which receives the focus after a navigation. The browser tab's title stays as it is. |
| BR-10 | **Light only until the end.** Until the last slice Deskizr is light, whatever the system says, and shows no toggle, because an unconverted page is unreadable on a dark background. The tests see a converted page in the dark by storing the mode in the browser before the page loads, which no user is offered. The last slice follows the system's setting and shows the toggle. The user's choice is kept in that browser and applied before the first paint. |
| BR-11 | **Written text stays readable in the dark.** Ticket details and comments may hold colours chosen by their author, so they and the formatted text editor keep a light surface in both modes. |
| BR-12 | **Three languages, no English in between.** Every word the design system or MudBlazor shows or reads out, in a German or Portuguese page, is in that language. The page tells the browser its language. Dates and numbers follow the chosen language as today: `12/24/2026` in English, `24.12.2026` in German, `24/12/2026` in Portuguese. |
| BR-13 | **Not colour alone.** What is shown by colour or an icon today (a due ticket, a locked user) also has a word, shown or read out. |
| BR-14 | ⚠️ **The address after sign-in.** The check of the return address, as repaired on 2026-12-30, is the rule: what it refuses leads to the home page, what it accepts stays on this site. It accepts an address of Deskizr itself: one that starts with a single `/` or with `~/`, where no second `/` and no `\` follows that `/`, and that holds no control character. It refuses every other value: empty, a full address such as `https://example.org`, `//example.org`, `/\example.org`, `~//example.org`, `~/\example.org`, an address with a control character, `javascript:`, a relative path. The value is judged as the page receives it, decoded once from the address bar. The slice that converts the sign-in page keeps this code as it is and tests the refused forms. |
| BR-15 | ⚠️ **Who may open a page.** See the table below. The code that decides this is not changed, and the API refuses the same on its own. A menu entry that is hidden is no protection. |
| BR-16 | ⚠️ **A stored mail password or key** never reaches the browser: not in a field, an attribute, hidden text, a message after a refused save, the page's source or the API's answer. The field is empty, and saving it empty keeps the stored value, as today. |

| Pages | Not signed in | Waiting for approval, no other role | Internal user | Help desk | Administrator |
|---|---|---|---|---|---|
| Home, About, Access denied, Not found, Language, Sign in, Register | shown | shown | shown | shown | shown |
| My account, Change password, Edit profile | to sign-in | shown | shown | shown | shown |
| Ticket center, Ticket, New ticket, Search | to sign-in | access denied | shown | shown | shown |
| Everything under `/admin` | to sign-in | access denied | access denied | access denied | shown |

### Pages

What each part of the client becomes. "MB" is a MudBlazor control under the design system's theme, as the guide prescribes. "Own" is a small component of Deskizr, built only on the design system's tokens, because there is no part for it (listed under Gaps).

| Page or part | Address | Becomes |
|---|---|---|
| Layout: menu bar, bar under it, footer | every page | `DvAppShell` with navigation, top bar content, `DvUserMenu`, footer |
| Brand | every page | `DvLogo`, "Deskizr" with the Digiverse mark; the page texts and the footer, which credits TicketDesk and its authors, stay |
| Quick search | every page | MB text field with a search button in the top bar; on a phone too |
| Project switch, language menu | every page | MB menu in the top bar |
| Setup gate, empty setup layout | first run | kept; the theme stands around both |
| Error view | when a page or the API fails | `DvEmptyState` with the same two texts |
| Validation summary | the seven forms with a summary | `DvValidationSummary` for the form's own messages, and an MB alert for what the API refused, in the same order |
| Account text field | account forms | MB text field that takes each key as it is typed |
| Loading screen and "unhandled error" bar | start, crash | kept, on tokens |
| Home | `/`, `/index` | `DvPageHeader`, outlined MB papers |
| About | `/about` | `DvPageHeader`, text |
| Access denied | `/access-denied` | `DvEmptyState` with the link home |
| Not found | any unknown address | `DvEmptyState` with the same two texts |
| Language | `/language` | nothing to see: it sets the language and goes back, unchanged |
| Sign in, locked out | `/user/sign-in` | form section, MB fields and check box, form actions; MB alert for a lockout, a refusal and the demo accounts. Not `DvSignIn` |
| Register | `/user/register` | form section, MB fields, summary, form actions |
| My account | `/account/manage` | page header, two MB buttons, MB alert for "saved" |
| Change password, edit profile | `/account/change-password`, `/account/edit-profile` | form section, MB fields, summary, form actions |
| Ticket center | `/tickets`, `/tickets/{list}`, `/tickets/{list}/{page}` | MB tabs-like links for the lists, MB selects for the filters, `DvDataTable` for the rows, MB pagination, MB dialog for the reset. See Ticket center |
| Ticket | `/ticket/{number}` | page header with status and watch button, MB papers, own detail list, attached files, history. See Ticket |
| New ticket | `/ticket/new` | form sections, MB fields, selects and date pickers, own tag field, own upload area, own text editor, form actions |
| Search | `/search`, `/search/{term}` | page header, one outlined MB paper per ticket found, `DvEmptyState` when there is none (LD-5) |
| Projects | `/admin/projects` | page header, `DvDataTable`, MB button |
| New project, edit project | `/admin/project/new`, `/admin/project/{number}` | form parts; MB dialog for the delete with the project the tickets move to |
| Users | `/admin/users`, `/admin/users/{page}` | page header, `DvDataTable`, MB pagination, roles as MB chips, the lock as icon and word |
| New user, edit user | `/admin/new`, `/admin/user/{id}` | form parts, MB select for several roles, MB dialog for the delete |
| Application settings | `/admin/application-settings` | form sections, MB check boxes and radio buttons, own tag field for the three ordered lists, MB select for the roles |
| Notification settings, delivery provider | `/admin/push-notification-settings`, `.../configure-provider` | form sections, MB fields and switches, MB alerts |
| Demo data | `/admin/data-management/demo` | page header, MB buttons, the result shown on the page as today |
| Search manager | `/admin/search-manager` | the same |
| First-run setup | `/first-run-setup`, `/first-run-setup/index` | theme without the shell, MB papers, own detail list, form parts |

Not converted: the notification e-mail, which the API draws. It is a mail, not a page.

### Ticket center

- The rows, columns, texts, filters, page sizes (10, 20, 30, 50, 100) and total are as today. A filter that is fixed for a list is shown and disabled.
- A click on a column's title sorts by it, a second click turns the order round, and a click with Shift adds the column to the sort or takes it out. Each sorted column shows its place in the order and its direction. Column titles are buttons, so this works with the keyboard: Enter sorts, Shift and Enter adds.
- `DvDataTable` shows the rows of the page the API answered; sorting and paging stay the API's work. The pager under the table shows whenever the list has rows, with one page too. The page in the address opens that page, and paging does not change the address, as today.
- A click on a row opens the ticket. The ticket's number is a real link.
- A ticket that is due or overdue has the word beside its title (LD-3).
- A list without tickets shows an empty state in the table (LD-5).
- On a phone: number and title, status, assigned to and updated are shown, the columns whose values a phone shows today; the table scrolls sideways inside its own frame, never the whole page. The filters fold behind a button.

### Ticket

- Everything shown today is shown: status, number, title, project, tags, priority, category, type, owner, assigned to, the dates and durations, the subscribers, the files and the history, in the same order of time.
- On a phone the panel beside the details, hidden today, stands below them (LD-4).
- The activity buttons are the ones the API allows, in the same order. A button opens its form under the buttons; Cancel closes it and sends nothing.
- Each of the 15 activities keeps its fields, required comment, message and result.

### Text editor, tags, dates and files

- **Text editor**: the same two libraries. The formatted editor moves to the variant of the same library and version that needs no Bootstrap; its toolbar keeps the same buttons. The Markdown editor keeps its toolbar and its Edit and Preview tabs. What is saved for the same input is the same, character for character.
- **Tag field** (own): free text, suggestions after two characters, a comma or a space ends a tag, each tag can be removed, and the order can be changed by dragging. New: the order can also be changed with the keyboard. What is sent is the same list in the same order.
- **Dates**: MB date picker in which the date can also be typed, in the format of the chosen language, and cleared. The API gets the date as text in the chosen language, which it already reads; in English that is the text of today. A date nobody touched is sent back exactly as it was shown: Edit compares the texts, so another spelling of the same day would be listed as a change. Text that is not a date: difference LD-8.
- **Durations**: MB text field. The text is sent as typed, and read in the chosen language: `2.5` in English, `2,5` in German and Portuguese. A thousands separator is refused, never dropped (DEV-54). The check and the messages are today's: on a new ticket the page's own check with "The field {0} must be a number.", on Edit the API's refusal, "The value '{0}' is invalid.", at the field. A duration nobody touched is sent back exactly as it was shown.
- **Files** (own, on MB file upload): drop or choose; each file shows its name, size, picture for an image, state and a remove button. A file is sent as soon as it is added, as today. A file the API refuses says so. The client sets no limit below what the API accepts today. In demo mode the notice replaces the area.

### Languages

| What | Missing today | How it is solved |
|---|---|---|
| The shell's hidden texts (skip link, navigation name, menu button) and the table's, the form buttons' and the summary's | German and Portuguese | Deskizr passes its own texts, which these parts accept. Texts Deskizr has are reused; new ones are added in the three languages |
| "Sign in" and "Sign out" in the shell | German and Portuguese, and the shell takes no replacement | Log Off is an entry of the user menu, and Sign In and Register are links in the top bar, all with Deskizr's own texts |
| Breadcrumb name | German and Portuguese, no replacement possible | Deskizr shows no breadcrumbs |
| Light and dark menu | every language but English, no replacement possible | A new version of the design system, ordered before slice 21. It is needed only in that last slice |
| MudBlazor's own words | German and Portuguese | Deskizr registers a MudBlazor localizer with its own texts for every key its pages show |

Texts the original shows in English in every language (the first-run setup, "Project:", the demo accounts, a few labels) stay as they are: translating them is not this feature.

### Light and dark, accessibility, phone

- Target: WCAG 2.2, levels A and AA. Every page is scanned automatically in light and dark, wide (1440) and phone (390 pixels). The scan finds only a part of what matters, so each slice's human check covers the keyboard, focus and zoom to 200 percent.
- With "reduce motion" on in the system, nothing moves.
- On a phone the navigation is a drawer that starts closed and closes after a choice. Nothing but a table's own frame scrolls sideways. Search and Settings, which the phone menu has today, stay reachable.

### Download size

- Today a first visit downloads and stores 3.45 MB compressed (measured on the published client of 2026-12-30).
- The design system and MudBlazor add at most about 1.4 MB compressed. That is their full size; publishing leaves out unused code, and how much is not known before slice 1.
- What goes at the end (old stylesheets, icon fonts, four browser libraries) gives back about 0.25 MB. Until then both are loaded.
- So at the end a first visit has grown by about 1.2 MB at most, from 3.45 to about 4.6 MB. The limit the owner set, 1.5 MB, leaves room for the time in between, when old and new are both loaded.

- The app is stored in the browser after the first visit, so this cost comes once and again after an update.
- Slice 1 measures the published client before and after, counted as `inventory.md` counts today's: the Brotli files of a release publish that a first visit stores. Its record gives both figures, and they go into Status with the slice's commit. The kept script comes in slice 20, which measures again. If slice 1 already measures more than the limit, the owner decides before slice 2.

### Differences to decide

Everything else is look only. These are the places where a user can do or learn something else than today. The owner approved all eight on 2026-12-30: the six small ones by name, LD-1 and LD-7 with this spec. The last column is kept for the record.

| # | Today | With this spec | Why | Decision | If rejected |
|---|---|---|---|---|---|
| LD-1 | The TicketDesk look: Bootstrap 3, its logo, colours and icons | The Digiverse look on every page | The purpose of this feature | Approved | No feature |
| LD-2 | On a phone, everybody sees the Settings menu, also a visitor who is not signed in; the pages then refuse them | Settings shows for administrators only, on every screen | A menu that leads to a refusal helps nobody. The refusal itself stays | Approved | On a narrow screen Settings shows for everybody |
| LD-3 | A due or overdue ticket has a coloured row, without a word | The word "Due" or "Overdue" beside the title, in the three languages | Colour alone cannot be read by everyone | Approved | The word is only read out, and an icon is shown |
| LD-4 | On a phone the ticket's panel with dates and subscribers is hidden | It stands below the details | The information is there; hiding it was a matter of space | Approved | The panel is hidden below 768 pixels |
| LD-5 | An empty list or search shows nothing | An empty state says there is nothing here | An empty page looks broken | Approved | The empty state's text is empty: only its icon shows |
| LD-6 | The tag, role and date fields answer the keyboard as their old libraries do | Arrow down opens, Enter chooses, Backspace in an empty field or the tag's button removes, Escape closes. In the tag fields Alt with the left or right arrow moves a tag. The values that can be chosen and what is saved stay the same | The old libraries go | Approved | Not possible: the old libraries would have to stay |
| LD-7 | Light only | Light, dark or as the system says | The purpose of this feature | Approved | Slice 21 is dropped |
| LD-8 | The picked date is the saved date in every language: done under DEV-53, before this feature. Typed text that is no date is dropped without a message | Still to build: text that is no date is refused at its field with a message in the three languages. The picked date stays the saved date | Today nobody is told that the date was dropped | Approved | Text that is no date is dropped without a message |

### Comparison tests with the original

The parity tests check that Deskizr does what TicketDesk did. They find elements through one map for the original and one for Deskizr.

| Kind | Which | What happens |
|---|---|---|
| Never open a page | The database comparison (47 cases) | Untouched, stays green |
| Check behaviour through a page | Nearly all other cases: sign-in and rights, account, registration, lists, sorting, filters, ticket, activities, edit, tags, attachments, projects, users, settings, notifications, search, language | What they assert stays, word for word. Only the way to an element changes: Deskizr's side of the map, and steps that depend on the kind of control (choose from a list, pick a date, add a tag, add a file, open a menu, confirm a dialog) |
| Check looks or page structure | The logo as a style sheet's picture (1 case); the marked menu entry (3 cases and one that none is marked); the lock shown by its icon's name (in the user administration classes); the settings links offered to a visitor (6 of the menu link cases); the visitor's account menu, which goes because Sign In is a link in the top bar (2 cases: it opens and offers Sign In, it closes on a click outside; on Deskizr the first says that the link is there, the second is asserted on the language menu; both under LD-1) | Break on purpose. The original's side stays. Deskizr's side asserts what the page now says, and the test names the approved difference |
| Page tests of Deskizr alone, rendered in memory | 278 cases, of which those that drive a page's markup | Move with their page in the same slice. The few that assert a style class (row colour, disabled look, folded filter bar, lock icon) assert the word or state instead |
| API, unit and architecture tests | All others | Untouched, but for the layout's own unit tests of which menu is open, which the design system now does |

- No parity case is removed or skipped, and no assertion is weakened. A changed test must be green on the original before it is used on Deskizr.
- **How the records show it**: the port is closed and its records are history, so nothing in them is rewritten. New rows are added at the end of the deviation list, with the next free numbers, from DEV-55 on (DEV-53 and DEV-54 are the repairs of the dates and the durations): one row for the whole application (LD-1, with LD-7), and one for each other approved difference. Each names `all` in its Item column: a row that names one item would ask for a change in the closed roadmap, and the port's check would be red. Each row has the owner's decision and date and points to this spec. A test that asserts something else on Deskizr than on the original carries that number, as the port's rule asks.

### Gaps

No part of version 1.0.1 covers these. Each becomes a row in the design system's gap list with a proposal; the owner decides whether to send it.

| Gap | Built in Deskizr | Proposal to the design system |
|---|---|---|
| Tag field with order | own component | a tag field |
| Upload area with a list of files | own component on MB file upload | an upload part |
| Text editor | own component around the two libraries | none; its guide says the application keeps its own |
| List of labels and values | own component | a detail list |
| Sort by several columns, start page, pager for one page | own column titles and MB pagination around `DvDataTable` | options on the table |
| Texts of the light and dark menu; "Sign in" and "Sign out" through the shell; German and Portuguese | cannot be built in Deskizr (menu); worked around (the others) | needed for the last slice |
| A light part inside a dark page | cannot be built without fixed colours | needed for the last slice |

### Edge cases

| Case | Expected behavior |
|------|-------------------|
| A browser that kept the old version | It updates by itself on the next visit, as after every release today. No test: nothing of it changes |
| Private browsing without storage | The mode works for the visit and is not kept |
| The system changes from light to dark while Deskizr is open, and the user made no choice | Deskizr changes with it, without losing what was typed |
| A visitor opens an address that needs sign-in | The frame shows, then sign-in, then the page asked for, as today |
| The API is down | The error view inside the frame, on every page (AC-7: tested on the home page and on one page that needs sign-in) |
| The database is not set up | The first-run setup without navigation; after it, the frame appears without an error |
| A very long title, name or tag | It wraps or is cut with the whole text readable; nothing overlaps |
| Old tickets with coloured text | Readable in both modes |

## Diagrams

### What happens

```mermaid
flowchart TD
    A[Browser opens Deskizr] --> B[Stored mode applied before the first paint]
    B --> L[Language read from its cookie, texts of Deskizr, the parts and MudBlazor in it]
    L --> C{Database ready}
    C -- no --> D[First-run setup, theme without navigation]
    C -- yes --> E[Shell with navigation, top bar and user menu]
    E --> F{May this user open the page}
    F -- not signed in --> G[Sign-in page]
    G --> F
    F -- no right --> H[Access denied]
    F -- yes --> I[Page on design system parts]
    I --> J[Same view models]
    J --> K[Same requests to the unchanged API]
    K -- answer --> I
    K -- failure --> M[Error view inside the shell]
    E --> N[Language menu]
    N -- loads again --> A
    E --> O[Light and dark toggle, last slice only]
    O --> P[Choice kept in the browser]
```

## Acceptance criteria

"Page test" is an in-memory test of the page on the client's real registrations with only the API clients and the browser faked. "Parity test" drives a real browser on the original and on Deskizr. "Design pages test" opens every listed page of Deskizr in a real browser, scans it and photographs it. "Browser test" does the same for one behaviour that has no counterpart in the original. The last two are a new kind of integration test for this project: they run on Deskizr only, start it as the parity tests do, and stand in a folder of their own; slice 1 writes the kind into the project's settings, which today say that the parity tests are the only browser tests.

**Criteria of every page**: AC-5 (width), AC-6, AC-28, AC-33, AC-36 and AC-37 hold for each page from the slice that converts it, and are checked in that slice and every later one. One exception: until slice 21 the dark scan leaves out written text and the formatted editor, which get their light surface there.

| # | Criterion | Check |
|---|-----------|-------|
| AC-1 | The design system is wired once, at one version, and every file not on the list of old files follows its rules | The design check, in the gates after the build: a second provider, a colour in a converted page or a listed file without a fault turns it red |
| AC-2 | A visitor, a user, a staff member and an administrator each see exactly the entries of BR-2 with their addresses, with LD-2; Log Off signs out and goes home; Register shows only when registration is on | Page test per role, registration on and off; parity tests of the menu |
| AC-3 | The current page is marked for a screen reader on `/`, `/index`, `/about`, `/tickets`, a list's address and `/ticket/new`, and nothing is marked on `/access-denied` | Page test and parity test |
| AC-4 | Each menu opens with Enter, closes on Escape, on a click outside and after a choice | Browser test on each menu |
| AC-5 | At 390 pixels the navigation starts closed, opens by its button and closes after a choice, and search is reachable; no page is wider than the screen | Browser test; the width is measured for every converted page in the design pages test |
| AC-6 | In German and in Portuguese no English text of the design system or MudBlazor is shown or read out on a converted page, and the page's language attribute is the chosen language | Page test per language that compares the texts of the parts used with Deskizr's texts; a test that every text key the pages use exists in the three languages; parity tests of the language |
| AC-7 | Home, About, Access denied, Not found and the error view show their texts and links of today, and an API failure shows the error view inside the frame | Page tests; parity tests of the anonymous pages |
| AC-8 | ⚠️ Sign-in behaves as today: right and wrong password, empty fields, lockout, stay signed in, demo accounts named in demo mode only. The address after sign-in follows BR-14 | Page test with every form BR-14 names, each refused one leading home; all cases of the sign-in parity class, their assertions unchanged |
| AC-9 | ⚠️ Registration behaves as today, on and off, with each refusal and its message | Page tests; the two registration parity classes |
| AC-10 | Change password and edit profile behave as today, with each refusal, its message while typing and the "saved" message | Page tests; the account parity class |
| AC-11 | The ticket center sorts by one and by several columns with mouse and keyboard, filters, pages, opens on the page of its address, resets after asking, and sends the same requests as today | Page test on the requests sent, for mouse and keyboard; parity tests of the ticket center |
| AC-12 | A due ticket says "Due", an overdue one "Overdue", any other neither, in the three languages | Page test with the three kinds of ticket |
| AC-13 | An empty list and a search without a result show the empty state; while loading they do not | Page test with an empty answer and with an answer held back |
| AC-14 | A ticket shows everything of today, also at 390 pixels; markup in a user's name, a tag, a title or a file name is shown as text; watch and unwatch work | Page test with a script element in each of the four; browser test at 390; the ticket view parity class |
| AC-15 | Search finds and shows what it does today, and a click on a result opens the ticket | Page test and the search parity tests |
| AC-16 | A new ticket filled in the same way in English sends the same request as today; in each language 24 December and 6 May, picked or typed, are stored as those days; text that is no date is refused at its field; each other refusal shows its message at its field | Page test that compares the request, per language; an integration test from the page's request to the stored date, per language; parity tests that compare the stored dates and durations, in all three languages |
| AC-17 | The tag field adds by comma, space and suggestion, removes, and changes the order by dragging and by keyboard; the list sent has that order | Page test; browser test for dragging; parity tests of the tags |
| AC-18 | A file is added by choosing and by dropping, sent at once, shown with name, size and state, and removed; a refused file says so; in demo mode there is no upload area; a file of 5 MB is accepted | Page test; parity tests of the attachments; browser test with 5 MB |
| AC-19 | For the same typing, both editors save the same text as before the change; an untouched editor counts as empty | Parity tests that compare the stored details, and page test |
| AC-20 | Each of the 15 activities offers its fields, refuses without its required comment and stores the same result, for each role that has it; a role without it does not see its button; Edit treats dates as AC-16 says | Page tests; the workflow, edit and attachment upload parity classes |
| AC-21 | Projects can be listed, added, changed and deleted, with the tickets moved to the chosen project, and each refusal shows its message; Cancel and Escape delete nothing | Page tests; the project settings and project selection parity classes |
| AC-22 | Users can be listed page by page, added, changed, locked and deleted; the pending role leaves when another is chosen; a demo account is refused; a locked user is told by a word, shown or read out. ⚠️ Every page of the client answers each of the five kinds of visitor as BR-15 says | Page tests; the two user administration parity classes and the sign-in class; a page test over every address and every kind of visitor, the refused cases included |
| AC-23 | Application settings are saved as today: the three lists in their order, the pending role that cannot be removed, the editor choice | Page test on the request; the settings parity tests |
| AC-24 | ⚠️ Notification settings and a delivery provider are saved as today. A stored password or key follows BR-16 when the provider's page opens, after a refused save, after a good save and on the settings page; saving the empty field keeps it | Page test that searches the whole rendered page in each of the four states; the existing API test that the answer never holds it; the notification settings parity classes |
| AC-25 | Demo data and search index actions work and show their result; creating demo data is not offered outside demo mode | Page tests; the demo data and search manager parity classes |
| AC-26 | The first-run setup creates the administrator, shows each refusal and then its completion, has no navigation, and leads into the application without an error; once the database is ready it names no server | Page tests; its parity test |
| AC-27 | Without a choice Deskizr follows the system and follows its change; a choice is kept after a reload and is there before the first paint; the toggle's words are in the three languages | Browser test: stored dark, reload, the page's first painted background is dark; the system's setting switched while a form is half filled; page test per language |
| AC-28 | Every page passes the scan for WCAG 2.2 A and AA in light and in dark, at 1440 and at 390 pixels, a ticket with coloured text included; written text and the formatted editor have a light surface in the dark | Design pages test: any violation is red, with its page and element; the surface's colour is read in the dark |
| AC-29 | Bootstrap, jQuery UI, select2, the date picker, dropzone, Font Awesome, Glyphicons and the original's stylesheet are gone from the client; the list of old files is empty and removed; jQuery is loaded only with the formatted text editor | A test that reads the published files and the requests a page makes |
| AC-30 | At the end a first visit downloads at most 1.5 MB more, compressed, than the 3.45 MB of today | A script that measures the published, compressed client, its two figures recorded in Status |
| AC-31 | No file of the API, the application layer or the migrations changed, and in the contracts only texts were added | A comparison with the branch's base, listing changed files; all API tests green and unchanged |
| AC-32 | Every parity case of today still exists and is green on the original and on Deskizr; one that asserts something else on Deskizr carries the number of an approved difference | The feature gate and the reference gate; a count of the cases before and after; in each slice's record, every assertion of a parity class that differs from the branch's base, with the difference it names |
| AC-33 | On every page, everything the mouse can do can be done with the keyboard, and the focus is visible | Browser test per page that walks the focus over every control; the human check |
| AC-34 | Until the last slice Deskizr is light with a system set to dark, and shows no toggle | Browser test with a dark system. Slice 21 replaces it with AC-27 |
| AC-35 | In each dialog the focus moves in, stays in, and returns to the button that opened it; Escape and Cancel send nothing | Browser test per dialog; page test that nothing is sent |
| AC-36 | Each page has one main heading, which has the focus after a navigation; the browser tab's title is that of today | Design pages test for the heading; browser test for the focus; page tests for the title |
| AC-37 | A view has at most one filled main button, and only a delete is red | Design pages test that counts them on each page and in each dialog |
| AC-38 | A title of 500 characters without a space, a name and a tag of the longest length allowed do not widen the page at 390 pixels, and their whole text can be read | Browser test on the ticket, the lists and the search |
| AC-39 | Without storage in the browser the pages work and the mode holds for the visit | Browser test with storage refused |

## Slices

- Every slice is one slice without a stub: the pages, the API and the demo data already exist, so the owner judges each page on real data. A stub would show less.
- Every slice's gate runs the build, the design check, all unit and page tests, and the parity classes of its pages on Deskizr; the parity classes it touched also run on the original.
- **One at a time on a computer**: the parity tests, the design pages test, the browser tests, the feature gate, the reference gate and the human check use fixed addresses and one database each for Deskizr and the original, and a reset drops that database under whoever uses it. Only one of them runs at a time, in whatever job or folder. The build, the design check, the unit, architecture and page tests, and the API tests (each on databases of its own) may run beside them.
- The browser tests and the design pages test join the parity tests' shared collection, so Deskizr is started once for all of them and never twice.
- **Human check of every slice**, besides its own steps: `node _tools/port.mjs reset`, `node _tools/port.mjs start --demo`, open the pages at 1440 and 390 pixels wide, use only the keyboard once, and switch to German and Portuguese once. The dark look is judged on the photographs the design pages test makes, until the last slice.
- A view model whose public members change keeps its unit tests in step in the same slice, so the one mutation check at the end finds no surprise.
- Between slices some pages have the new look and some the old, inside the new frame. This is why the branch is released as a whole.

| # | Slice | Criteria | Outer test | Human check | State |
|---|-------|----------|------------|-------------|-------|
| 1 | A user sees Deskizr in the new frame: theme, top bar with logo, the old menu still inside | AC-1, AC-34 | The frame rendered around an old page, and without the bar while the setup is needed; in a browser with a dark system the page is light | Open Deskizr: new font, colours and top bar, the old menu under it, every old page still works | built, accepted by Central |
| 2 | ⚠️ A user moves through Deskizr with the new navigation and user menu, and signs out | AC-2, AC-3, AC-4, AC-5 | The frame rendered for each of the five kinds of visitor shows exactly their entries; Log Off signs out and goes home; in a browser the menu opens and closes by keyboard and the drawer works at 390 pixels | Sign in as each demo user, use every entry, sign out, also on a phone | built, accepted by Central |
| 3 | A user searches, changes project and language from the top bar, and the old menu is gone | AC-4, AC-5, AC-6 | The top bar rendered in each language with one and with two projects; choosing sends the request of today; no English word of a part in German or Portuguese | Change project and language, search from the top bar, also on a phone | built, accepted by Central |
| 4 | A visitor reads the public pages in the new look: home, about, access denied, not found, error | AC-7 | Each page rendered with its texts; with the API failing, the error view inside the frame | Open the five pages; stop the API and open the home page | todo |
| 5 | ⚠️ A user signs in and registers on the new forms | AC-8, AC-9 | The sign-in page on the real view model: every case of AC-8 and every address of BR-14; registration on and off | Sign in right and wrong, lock an account, open a ticket's address signed out | todo |
| 6 | ⚠️ A user manages the own account | AC-10 | Change password and profile: saved, and each refusal with its message | Change a password with a wrong old one, then right | todo |
| 7 | A user works with the ticket lists | AC-11, AC-12, AC-13 (lists), AC-35, AC-38 | The page with sorted, due and overdue tickets: sort, add a sort column by keyboard, filter, page and reset each send the request of today | Sort by two columns, filter, change the page size, reset; look at an overdue ticket and at an empty list | todo |
| 8 | A user reads a ticket | AC-14, AC-38 | A ticket with files, history and tags shows all of it, with markup in a name, a tag, the title and a file name shown as text; watch and unwatch | Open tickets with coloured text and with files, also on a phone | todo |
| 9 | A user searches | AC-13 (search), AC-15, AC-38 | Results shown, a click opens the ticket, no result shows the empty state | Search for a word with and without results | todo |
| 10 | A user fills in a new ticket: lists, dates, tags | AC-16, AC-17 | The form filled in in each language sends the request of today, tags in their order; empty, it shows each message | Create a ticket with dates and three tags in a chosen order | todo |
| 11 | A user adds and removes files, on a new ticket and on an existing one | AC-18 | A file added, sent, shown and removed; a refused one says so; demo mode shows the notice | Add a picture and a document, remove one, save | todo |
| 12 | A user writes text in both editors without Bootstrap | AC-19 | The details and a comment written in each editor are read back as before; untouched, they are empty | Write formatted text and Markdown, look at the preview, save | todo |
| 13 | A user works on a ticket: every activity, edit included | AC-20 | Each activity opened, refused without its comment, then sent with the request of today | Take over, comment, ask for information, resolve, reopen, edit | todo |
| 14 | An administrator manages projects | AC-21, AC-35 | List, add, change, delete with a project to move the tickets to; Escape deletes nothing | Add, change and delete a project | todo |
| 15 | ⚠️ An administrator manages users | AC-22, AC-35 | List, add, change roles, lock, delete; a demo account refused; every address opened by each of the five kinds of visitor | Add a user, give roles, lock, delete | todo |
| 16 | An administrator changes the application settings | AC-23 | The three lists reordered and saved in that order; the pending role cannot be removed | Reorder the priorities, save, see them on a new ticket | todo |
| 17 | ⚠️ An administrator sets up notifications | AC-24 | Settings and provider saved; the stored password nowhere in the page in the four states of AC-24; the empty field keeps it | Out of demo mode: open a provider with a stored password, save without touching it | todo |
| 18 | An administrator runs the demo data and search index actions | AC-25 | Each action called once and its result shown; no create outside demo mode | Remove and rebuild the search index | todo |
| 19 | ⚠️ The first administrator sets Deskizr up | AC-26 | An empty database: refused with a short password, then created, completion shown, then the home page in the frame; no server named once ready | On an empty database, run the setup | todo |
| 20 | A user downloads only the new look: the old libraries and stylesheets are gone | AC-29, AC-30, AC-31, AC-32 | The published client holds none of the old files, and no page asks for one; every page still passes its scan | Walk through all pages once more, light, on a computer and on a phone | todo |
| 21 | A user chooses light or dark | AC-27, AC-39, and AC-28 for the written text | Stored dark is painted first; the system's change is followed while a form is half filled and nothing typed is lost; the toggle in the three languages | Walk through all pages in dark, on a computer and on a phone | todo |

Slices 10 to 13 are the largest. Until slice 13 the ticket pages hold old and new controls side by side: slice 8 converts what is read, slice 10 the fields of a new ticket, slice 11 the files on both pages, slice 12 the editors on both, slice 13 the activity forms.

**If the new version of the design system**, ordered before slice 21, **does not come**: slices 1 to 20 are complete without it, and Deskizr ships light only. Slice 21, with AC-27, AC-39, LD-7 and the dark part of AC-28 on Deskizr's own setting, then becomes a spec of its own.

## Scaffold

Per slice: the files to create, modify or delete, and the DI registrations and wiring. Client paths are under `src/Host/TicketDesk/Client/`, tests under `src/Test/Integration/`, texts under `src/Contracts/Localization/`. In every slice, beside its rows:

- a page that has a Razor `code` block gets it moved to its code-behind;
- converted files leave `_docs/design-system/legacy.txt`, and `_docs/design-system/pages.json` gets the address of each converted page in place of its reason for being skipped;
- `Parity/ParitySelectors.cs` (Deskizr's side only) and, for steps that depend on a control, `Parity/ParitySteps.cs`;
- new texts in the three files of `DesignSystem/Strings`;
- `DesignSystem/KeyboardBrowserTests.cs` (created in slice 4) gets the page's walk of the focus and its dialogs;
- the page's style, only where a part does not give it, in a `.razor.css` file beside the page, on tokens; the link to the client's bundled styles stands in `wwwroot/index.html` since slice 3, which added the first such files.

### Slice 1: theme and frame

| File | Change | What changes and why |
|------|--------|----------------------|
| `Directory.Packages.props` (root) | modify | the design system's components at 1.0.1, and the accessibility scanner for Playwright (its newest stable version) for the tests |
| `Deskizr.Host.TicketDesk.Client.csproj` | modify | the reference to the components package |
| `wwwroot/index.html` | modify | the design system's five head lines in its order, after the old stylesheets; the loading screen on tokens |
| `wwwroot/css/app.css` | modify | the loading screen, the error bar and validation marks on tokens |
| `_Imports.razor` | modify | the three usings |
| `ClientRegistration.cs` | modify | see wiring |
| `App.razor` | modify | the frame around the setup gate and the router, so the one theme provider never moves |
| `Layout/AppFrame.razor`, `Layout/AppFrame.razor.cs` | create | the theme provider around the shell with the logo and the footer; without the shell while the setup is needed |
| `Layout/MainLayout.razor` | modify | the brand and the footer move to the frame; the old menu stays until slice 3 |
| `Layout/MainLayout.razor.cs` | create | its code |
| `Shared/SetupGate.razor` | modify | markup only |
| `Shared/SetupGate.razor.cs` | create | its code; tells the frame whether the setup is needed |
| `DesignSystem/Strings.resx`, `DesignSystem/Strings.de-DE.resx`, `DesignSystem/Strings.pt-BR.resx`, `DesignSystem/Strings.Designer.cs` | create | the new texts, first the shell's hidden ones |
| `_docs/design-system/adoption-guide.md`, `_docs/design-system/CHANGELOG.md` (root) | create | copied by the design script |
| `_docs/design-system/legacy.txt`, `_docs/design-system/gaps.md`, `_docs/design-system/pages.json` (root) | create | the old files still to convert, the gaps, the pages list |
| `.claude/spec-driven.json`, `CLAUDE.md` (root) | modify | the design check after the build in the gates; the Test levels gain the design and browser tests of Deskizr; the value Design pages test names the integration test project |
| `_port/deviations.md` (root) | modify | the approved differences added at the end, each for `all` |
| `DesignSystem/DesignPagesTests.cs` | create | from the kit's template: every listed page scanned and photographed |
| `DesignSystem/FrameBrowserTests.cs` | create | light with a dark system; from slice 2 the menus by keyboard and the drawer |
| `DesignSystemContext.cs` | create | what page tests share: the providers and the asynchronous clean-up MudBlazor needs |
| `Deskizr.Test.Integration.csproj` | modify | the scanner |
| `Home/TicketDeskFrameTests.cs` | create | the frame around a page and without the shell |
| `Home/TicketDeskLayoutTests.cs`, `Home/TicketDeskHomePageTests.cs`, `Home/TicketDeskNotFoundTests.cs`, `Parity/AnonymousPagesParityTests.cs` | modify | the brand and the footer in their new place; LD-1 named for the logo |

- **DI registrations and wiring**: in the client's one registration method the design system's registration, with the product name "Deskizr" and light as the start mode. The shell is told not to show the mode toggle. The adoption is made with the kit's skill `apply-design`.

### Slice 2: ⚠️ navigation and user menu

| File | Change | What changes and why |
|------|--------|----------------------|
| `Layout/AppFrame.razor`, `Layout/AppFrame.razor.cs` | modify | the navigation entries, the user menu with Log Off, the links of a visitor |
| `Layout/MainLayout.razor`, `Layout/MainLayout.razor.cs` | modify | the old menu keeps only search, project and language |
| `Shared/ILayoutViewModel.cs`, `Shared/LayoutViewModel.cs` | modify | gives the navigation entries for the current user |
| `Parity/ParitySteps.cs` | create | one way per application to open a menu; later slices add how to choose, pick, add and confirm |
| `Home/TicketDeskFrameTests.cs`, `Home/TicketDeskLayoutTests.cs`, `DesignSystem/FrameBrowserTests.cs`, `Users/TicketDeskSignInPageTests.cs`, `Users/TicketDeskRegisterPageTests.cs`, `Parity/AnonymousPagesParityTests.cs`, `Parity/SignInParityTests.cs`, `Parity/RegisterParityTests.cs` | modify | the entries per kind of visitor; LD-1 and LD-2 named where they apply |
| `src/Test/Unit/Home/LayoutViewModelTests.cs` (root) | modify | the entries per role |

- **DI registrations and wiring**: none.

### Slice 3: the top bar

| File | Change | What changes and why |
|------|--------|----------------------|
| `Shared/ProjectSwitch.razor`, `Shared/ProjectSwitch.razor.cs` | create | the project menu |
| `Shared/LanguageMenu.razor`, `Shared/LanguageMenu.razor.cs` | create | the language menu |
| `Shared/QuickSearch.razor` | modify | a text field and a button; the same address and term |
| `Shared/QuickSearch.razor.cs` | create | its code |
| `Layout/AppFrame.razor`, `Layout/AppFrame.razor.cs` | modify | the three in the top bar |
| `Layout/MainLayout.razor`, `Layout/MainLayout.razor.cs` | modify | only the page, its error boundary, the check of the right and the project menu's loading |
| `Shared/ILayoutViewModel.cs`, `Shared/LayoutViewModel.cs` | modify | no longer keeps which menu is open |
| `Shared/DeskizrMudLocalizer.cs` | create | MudBlazor's words from Deskizr's texts |
| `Shared/IBrowserDocument.cs`, `Shared/BrowserDocument.cs`, `wwwroot/js/document.js`, `Program.cs` | modify | the page's language attribute, set once the language is known |
| `wwwroot/js/layout.js` | delete | the design system closes its own menus |
| `Home/TicketDeskFrameTests.cs`, `Home/TicketDeskLayoutTests.cs`, `Home/TicketDeskLanguagePageTests.cs`, `Tickets/TicketDeskProjectMenuTests.cs`, `DesignSystem/FrameBrowserTests.cs`, `Parity/ProjectSelectionParityTests.cs`, `Parity/LanguageParityTests.cs`, `Parity/SearchParityTests.cs` | modify | the new elements |
| `DesignSystem/TextTests.cs` | create | every key in the three languages, every key of MudBlazor the pages use |
| `src/Test/Unit/Home/LayoutViewModelTests.cs` (root) | modify | the open menus leave |

- **DI registrations and wiring**: the MudBlazor localizer, in the client's one registration method.

### Slice 4: the public pages

| File | Change | What changes and why |
|------|--------|----------------------|
| `Home/Pages/HomePage.razor`, `Home/Pages/AboutPage.razor`, `Home/Pages/AccessDeniedPage.razor`, `Pages/NotFound.razor`, `Shared/ErrorView.razor` | modify | on the parts of the Pages table |
| `DesignSystem/KeyboardBrowserTests.cs` | create | the walk of the focus over each converted page |
| `Home/TicketDeskHomePageTests.cs`, `Home/TicketDeskNotFoundTests.cs`, `Parity/AboutParityTests.cs`, `Parity/AnonymousPagesParityTests.cs` | modify | the new elements |

- **DI registrations and wiring**: none.

### Slice 5: ⚠️ sign-in and registration

| File | Change | What changes and why |
|------|--------|----------------------|
| `Users/Pages/SignInPage.razor`, `Users/Pages/RegisterPage.razor` | modify | on the form parts, same view models |
| `Users/AccountValidationSummary.razor` | modify | the summary part and the API's refusals |
| `Users/AccountValidationSummary.razor.cs` | create | its code |
| `Users/TicketDeskSignInPageTests.cs`, `Users/TicketDeskRegisterPageTests.cs`, `Parity/SignInParityTests.cs`, `Parity/RegisterParityTests.cs`, `Parity/RegisterOffParityTests.cs` | modify | the new elements |

- **DI registrations and wiring**: none.

### Slice 6: ⚠️ own account

| File | Change | What changes and why |
|------|--------|----------------------|
| `Users/Pages/ManagePage.razor`, `Users/Pages/ChangePasswordPage.razor`, `Users/Pages/EditProfilePage.razor` | modify | on the form parts |
| `Users/TicketDeskAccountPageTests.cs`, `Parity/AccountParityTests.cs` | modify | the new elements |

- **DI registrations and wiring**: none.

### Slice 7: the ticket lists

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/TicketCenterPage.razor`, `Tickets/Pages/TicketCenterPage.razor.cs` | modify | the table, its sort titles, filters, pager and dialog; dates in the chosen language |
| `Tickets/ITicketCenterViewModel.cs`, `Tickets/TicketCenterViewModel.cs` | modify | due and overdue as a value in place of a style class; the dialog's and the folded bar's state move to the page |
| `Shared/PagerBar.razor`, `Shared/PagerBar.razor.cs` | create | the pager for lists the API pages; also for the users |
| `Tickets/TicketDeskTicketCenterPageTests.cs`, `Parity/TicketCenterParityTests.cs` | modify | the new elements; LD-3 and LD-5 named |

- **DI registrations and wiring**: none.

### Slice 8: reading a ticket

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/TicketPage.razor` | modify | the ticket, its files and its history on the parts; the activity form stays old until slice 13 |
| `Tickets/Pages/TicketPage.razor.cs` | create | its code |
| `Shared/Design/DetailList.razor`, `Shared/Design/DetailList.razor.cs` | create | labels and values; also for the first-run setup |
| `Shared/Design/WrittenText.razor`, `Shared/Design/WrittenText.razor.cs` | create | the place written text is shown in, light in both modes from slice 21 |
| `Tickets/TicketDeskTicketPageTests.cs`, `Parity/TicketViewParityTests.cs`, `Parity/AttachmentParityTests.cs` | modify | the new elements; LD-4 named |

- **DI registrations and wiring**: none.

### Slice 9: search

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/SearchPage.razor` | modify | results on papers, the empty state |
| `Tickets/TicketDeskSearchPageTests.cs`, `Parity/SearchParityTests.cs` | modify | the new elements; LD-5 named |

- **DI registrations and wiring**: none.

### Slice 10: a new ticket's fields

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/NewTicketPage.razor` | modify | form sections, fields, selects, date pickers, tag field |
| `Tickets/Pages/NewTicketPage.razor.cs` | create | its code |
| `Shared/Design/TagInput.razor`, `Shared/Design/TagInput.razor.cs`, `Shared/Design/TagInput.razor.css` | create | the tag field with order |
| `Tickets/INewTicketViewModel.cs`, `Tickets/NewTicketViewModel.cs` | modify | dates and tags as bound values, sent as the texts of today in the chosen language's format |
| `Tickets/ITicketEditor.cs`, `Tickets/TicketEditor.cs`, `Tickets/TicketEditorValues.cs` | modify | the new form no longer reads tags and dates from the script; the edit form does until slice 13 |
| `Tickets/TicketDeskNewTicketPageTests.cs`, `Tickets/TicketDeskTicketEditorTests.cs`, `Parity/NewTicketParityTests.cs`, `Parity/CalendarParity.cs`, `Parity/TagAutoCompleteParityTests.cs` | modify | the new elements; LD-6 and LD-8 named; the calendar's steps for the new date picker of the new ticket. `Parity/DurationParity.cs` names no element and stays as it is |
| `Tickets/TicketDeskTicketDatesTests.cs` | create | the dates of the two days, per language, from the request to the stored ticket |

- **DI registrations and wiring**: none.

### Slice 11: files

| File | Change | What changes and why |
|------|--------|----------------------|
| `Shared/Design/FileDrop.razor`, `Shared/Design/FileDrop.razor.cs`, `Shared/Design/FileDrop.razor.css` | create | the upload area and its list |
| `Tickets/IAttachmentUploader.cs`, `Tickets/AttachmentUploader.cs` | modify | sends, deletes and remembers files for the component, without a script |
| `Tickets/AttachmentUploads.cs` | delete | the script called it |
| `Tickets/Pages/NewTicketPage.razor`, `Tickets/Pages/TicketPage.razor`, `Tickets/TicketViewModel.cs`, `Tickets/NewTicketViewModel.cs` | modify | the component in place of the old area |
| `wwwroot/js/ticket-file-uploader.js`, `wwwroot/lib/dropzone/` | delete | replaced |
| `Tickets/TicketDeskAttachmentPageTests.cs`, `Tickets/TicketDeskAttachmentUploaderTests.cs`, `Parity/AttachmentParity.cs`, `Parity/AttachmentUploadParityTests.cs` | modify | the new elements |
| `src/Test/Unit/Tickets/AttachmentUploaderTests.cs` (root) | modify | the uploader without a script |

- **DI registrations and wiring**: the uploader's registration stays.

### Slice 12: the text editors

| File | Change | What changes and why |
|------|--------|----------------------|
| `Shared/Design/TextEditor.razor`, `Shared/Design/TextEditor.razor.cs`, `Shared/Design/TextEditor.razor.css` | create | the frame of both editors, with the Edit and Preview tabs |
| `wwwroot/js/ticket-editor.js` | modify | the editors without Bootstrap |
| `wwwroot/lib/summernote/` | modify | the variant of the same version that needs no Bootstrap |
| `Tickets/Pages/NewTicketPage.razor`, `Tickets/Pages/TicketPage.razor` | modify | the component in place of the old markup |
| `Tickets/ICommentEditor.cs`, `Tickets/CommentEditor.cs`, `Tickets/ITicketEditor.cs`, `Tickets/TicketEditor.cs` | modify | start and read by element, for the component |
| `Tickets/TicketDeskCommentEditorTests.cs`, `Tickets/TicketDeskTicketEditorTests.cs`, `Parity/NewTicketParityTests.cs`, `Parity/TicketWorkflowParityTests.cs` | modify | the new elements |

- **DI registrations and wiring**: the editors' registrations stay.

### Slice 13: working on a ticket

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/TicketPage.razor` | modify | the activity buttons |
| `Tickets/ActivityForm.razor`, `Tickets/ActivityForm.razor.cs` | create | the form of every activity |
| `Tickets/EditTicketFields.razor`, `Tickets/EditTicketFields.razor.cs` | create | the fields of Edit |
| `Tickets/ITicketViewModel.cs`, `Tickets/TicketViewModel.cs`, `Tickets/TicketEditInput.cs` | modify | dates and tags as bound values; a date or a duration nobody touched goes back as the text the API gave |
| `Tickets/ITicketEditor.cs`, `Tickets/TicketEditor.cs`, `Tickets/TicketEditorValues.cs`, `wwwroot/js/ticket-editor.js` | modify | tags and dates leave the script |
| `wwwroot/lib/bootstrap-datepicker/` | delete | no page uses it any more |
| `Tickets/TicketDeskTicketActivityPageTests.cs`, `Tickets/TicketDeskTicketEditPageTests.cs`, `Tickets/TicketDeskTicketDatesTests.cs`, `Parity/TicketWorkflowParityTests.cs`, `Parity/TicketEditParityTests.cs`, `Parity/CalendarParity.cs`, `Parity/NotificationParityTests.cs`, `Parity/NotificationQueueParityTests.cs`, `Parity/NotificationDeliveryParityTests.cs` | modify | the new elements; the calendar's steps for the new date picker of Edit. `Parity/DurationParity.cs` names no element and stays as it is |

- **DI registrations and wiring**: none.

### Slice 14: projects

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/ProjectsPage.razor`, `Tickets/Pages/NewProjectPage.razor`, `Tickets/Pages/EditProjectPage.razor`, `Tickets/Pages/EditProjectPage.razor.cs` | modify | the table, the form parts, the delete opened as a dialog |
| `Tickets/DeleteProjectDialog.razor`, `Tickets/DeleteProjectDialog.razor.cs` | create | the dialog with the project to move to |
| `Tickets/IEditProjectViewModel.cs`, `Tickets/EditProjectViewModel.cs` | modify | the dialog's open state moves to the page |
| `Tickets/TicketDeskProjectSettingsPageTests.cs`, `Parity/ProjectSettingsParityTests.cs` | modify | the new elements |

- **DI registrations and wiring**: none.

### Slice 15: ⚠️ users

| File | Change | What changes and why |
|------|--------|----------------------|
| `Users/Pages/UsersPage.razor`, `Users/Pages/NewUserPage.razor`, `Users/Pages/EditUserPage.razor`, `Users/Pages/EditUserPage.razor.cs` | modify | the table, the form parts, the roles, the dialog |
| `Users/IEditUserViewModel.cs`, `Users/EditUserViewModel.cs` | modify | the roles as a bound value with the rule of the pending role; the dialog's state moves to the page |
| `Users/IUserRolesEditor.cs`, `Users/UserRolesEditor.cs`, `wwwroot/js/admin-edit-user.js` | delete | the roles need no script |
| `Users/AccountInputText.cs` | delete | its last page is converted |
| `ClientRegistration.cs` | modify | see wiring |
| `Users/TicketDeskPageRightsTests.cs` | create | every address by each kind of visitor (BR-15) |
| `Users/TicketDeskUserAdministrationPageTests.cs`, `Parity/UserAdministrationPages.cs`, `Parity/UserAdministrationParityTests.cs`, `Parity/UserAdministrationOutOfDemoParityTests.cs` | modify | the new elements; LD-1 named for the lock |
| `src/Test/Unit/Users/UserRolesEditorTests.cs` (root) | delete | the script is gone; the rule is tested on the view model |
| `src/Test/Unit/Users/EditUserRolesTests.cs` (root) | create | the rule of the pending role |

- **DI registrations and wiring**: the roles editor's registration is removed.

### Slice 16: application settings

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/ApplicationSettingsPage.razor`, `Tickets/Pages/ApplicationSettingsPage.razor.cs` | modify | form sections, the tag field, the roles |
| `Tickets/IApplicationSettingsViewModel.cs`, `Tickets/ApplicationSettingsViewModel.cs` | modify | the lists as bound values, the pending role fixed |
| `Tickets/IApplicationSettingsEditor.cs`, `Tickets/ApplicationSettingsEditor.cs`, `Tickets/ApplicationSettingsLists.cs`, `wwwroot/js/application-settings.js` | delete | no script is needed |
| `wwwroot/js/ticket-editor.js` | modify | the loading of the tag picker's library goes |
| `wwwroot/lib/select2/`, `wwwroot/lib/jquery-ui/` | delete | no page uses them any more |
| `ClientRegistration.cs` | modify | see wiring |
| `Tickets/TicketDeskApplicationSettingsPageTests.cs`, `Parity/ApplicationSettingsParityTests.cs` | modify | the new elements; LD-6 named |
| `src/Test/Unit/Tickets/ApplicationSettingsEditorTests.cs` (root) | delete | the script is gone; order and pending role are tested on the page |

- **DI registrations and wiring**: the settings editor's registration is removed.

### Slice 17: ⚠️ notifications

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/NotificationSettingsPage.razor`, `Tickets/Pages/NotificationSettingsPage.razor.cs`, `Tickets/Pages/ConfigureDeliveryProviderPage.razor` | modify | form sections and fields |
| `Tickets/TicketDeskPushNotificationSettingsPageTests.cs`, `Parity/NotificationSettingsParityTests.cs`, `Parity/NotificationSettingsDemoParityTests.cs` | modify | the new elements; the stored password searched for in the whole page |

- **DI registrations and wiring**: none.

### Slice 18: demo data and search index

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/DataManagementPage.razor`, `Tickets/Pages/SearchManagerPage.razor` | modify | page header and buttons |
| `Tickets/TicketDeskDataManagementPageTests.cs`, `Tickets/TicketDeskSearchManagerPageTests.cs`, `Parity/DemoDataParityTests.cs`, `Parity/SearchManagerParityTests.cs` | modify | the new elements |

- **DI registrations and wiring**: none.

### Slice 19: ⚠️ first-run setup

| File | Change | What changes and why |
|------|--------|----------------------|
| `Tickets/Pages/FirstRunSetupPage.razor` | modify | papers, the detail list, the form parts |
| `Tickets/TicketDeskFirstRunSetupPageTests.cs`, `Parity/FirstRunSetupParityTests.cs` | modify | the new elements; the way from the setup into the frame |

- **DI registrations and wiring**: none.

### Slice 20: the old libraries gone

| File | Change | What changes and why |
|------|--------|----------------------|
| `wwwroot/index.html` | modify | the old stylesheets' links go |
| `wwwroot/Content/bootstrap.css`, `wwwroot/Content/Site.css`, `wwwroot/Content/font-awesome.css`, `wwwroot/Content/Images/`, `wwwroot/fonts/`, `wwwroot/lib/bootstrap/` | delete | no page uses them |
| `wwwroot/manifest.webmanifest` | modify | the name and colours of the installed application |
| `_docs/design-system/legacy.txt` (root) | delete | the list is empty |
| `DesignSystem/OldLibrariesTests.cs` | create | the published files and the requests of each page |
| `_tools/client-size.mjs` (root) | create | measures the published client |

- **DI registrations and wiring**: none.

### Slice 21: light and dark

| File | Change | What changes and why |
|------|--------|----------------------|
| `Directory.Packages.props` (root), `_docs/design-system/adoption-guide.md` (root), `_docs/design-system/CHANGELOG.md` (root) | modify | the design system's new version, by the upgrade step of `apply-design` |
| `_docs/design-system/gaps.md` (root) | modify | the gaps the new version closes |
| `Layout/AppFrame.razor` | modify | the mode toggle shown |
| `ClientRegistration.cs` | modify | see wiring |
| `Shared/Design/WrittenText.razor`, `Shared/Design/TextEditor.razor` | modify | light in both modes |
| `DesignSystem/ModeBrowserTests.cs` | create | first paint, the system's change, no storage |
| `DesignSystem/FrameBrowserTests.cs`, `DesignSystem/DesignPagesTests.cs` | modify | AC-34 leaves; the surface of written text read in the dark |

- **DI registrations and wiring**: the start mode follows the system.

## Risks

| Risk | What is done about it |
|---|---|
| Old and new styles disturb each other between slices | The design system's styles load last; a page that breaks is converted, not patched; nothing is released before the end |
| The parity tests take the most work: nearly all of them click through pages | The steps that depend on a control are written once per application, from slice 2 on |
| A comparison test is bent until it is green | A changed test must first be green on the original; the case count is checked; the reviewer reads every changed assertion |
| A page test passes but the real control behaves differently | Every page is also driven in a real browser |
| The first visit becomes slower | Measured in slice 1, before the other slices are paid for |
| The new design system version comes late | Only slice 21 waits. Without it Deskizr ships light only |
| A new version of MudBlazor inside the design system changes a control | The version moves only on the owner's request, with photographs before and after |
| The formatted editor's variant saves other markup | Slice 12 compares what is stored with today's, before anything else is built on it |

## Out of scope

- Sign-in by Entra External ID, or by a code sent by e-mail.
- Tenants, their colours and logos, and self-registration (F-002).
- Azure hosting and deployment.
- Any change of behaviour not listed under Differences to decide, and new features.
- The look of the notification e-mails.
- Translating texts that are English in every language today.
- Changes in the design system's repository: they are work of that repository, where the new version is ordered.
- Replacing the two text editors.

## How it is accepted

1. The owner approves this spec, with the answers to the open questions. Done on 2026-12-30.
2. The owner checks each slice with its human check and accepts it before the next one starts.
3. After the last slice: all tests green on Deskizr, the parity tests green on the original too, the mutation check once over the whole branch, an independent review against the acceptance criteria, and one security review, because slices are marked ⚠️.
4. The owner walks through Deskizr in light and dark, on a computer and on a phone. Then the branch goes to `dev`, not before, and from there to `main` by pull request. What the owner approves separately may go earlier.

## Open questions

None. The owner answered all seven on 2026-12-30; the answers stand in Status and in the parts they touch.
