# Inventory for the move to the design system

What the kit's design check and a reading of the client found on 2026-12-30, before any change. It supports `spec.md` beside it and is not kept up to date.

## The design check

`node scripts/design-system.mjs check`, 1,171 faults in 18 files. The check is in no gate yet and is expected to be red until slice 1 of the spec.

| File of the client | Faults | Of rule |
|---|---|---|
| `Deskizr.Host.TicketDesk.Client.csproj` | 2 | D-1 no reference to the design system, D-4 no theme provider |
| `Program.cs` | 1 | D-4 no registration |
| `wwwroot/index.html` | 5 | D-4 the five head lines |
| `_Imports.razor` | 3 | D-4 the three usings |
| `Home/Pages/HomePage.razor` | 1 | D-6 |
| `Layout/MainLayout.razor` | 6 | D-6 five, D-7 code in the markup file |
| `Shared/SetupGate.razor` | 1 | D-7 |
| `Tickets/Pages/NewTicketPage.razor` | 1 | D-7 |
| `Tickets/Pages/NotificationSettingsPage.razor` | 1 | D-7 |
| `Tickets/Pages/SearchPage.razor` | 7 | D-6 |
| `Tickets/Pages/TicketCenterPage.razor` | 1 | D-6 |
| `Tickets/Pages/TicketPage.razor` | 15 | D-6 fourteen, D-7 |
| `Users/AccountValidationSummary.razor` | 1 | D-7 |
| `Users/Pages/EditUserPage.razor` | 1 | D-6 |
| `wwwroot/Content/bootstrap.css` | 1,027 | D-6 |
| `wwwroot/Content/Site.css` | 66 | D-6 |
| `wwwroot/Content/font-awesome.css` | 19 | D-6 |
| `wwwroot/css/app.css` | 13 | D-6 |

D-6 is a fixed colour or size, D-7 is code inside a markup file. The check does not see Bootstrap's class names, so a page without a fault here still has to be converted.

## Pages by what they hold

Counted in the markup. "Form" is a form element or component, "table" an HTML table, "dialog" an own pop-up.

| Page | Forms | Tables | Dialog | Browser library |
|---|---|---|---|---|
| Home, About, Access denied, Not found, Language | 0 | 0 | no | none |
| Sign in, Register, Change password, Edit profile, New user | 1 each | 0 | no | none |
| My account | 0 | 0 | no | none |
| Users | 0 | 1 | no | none |
| Edit user | 1 | 0 | delete | select2 |
| Ticket center | 1 (filters) | 1 | reset lists | none |
| Ticket | 1 (15 activities) | 0 | no | summernote or pagedown, select2, date picker, dropzone |
| New ticket | 1 | 0 | no | the same |
| Search | 0 | 0 | no | none |
| Projects | 0 | 1 | no | none |
| New project | 1 | 0 | no | none |
| Edit project | 2 | 0 | delete | none |
| Application settings | 1 | 0 | no | select2, jQuery UI |
| Notification settings, Delivery provider | 1 each | 0 | no | none |
| Demo data, Search manager | 0 | 0 | no | none |
| First-run setup | 1 | 0 | no | none |

## Texts

641 text keys in English; German has all of them, Brazilian Portuguese lacks 2. The design system has 27 texts of its own in the components package, in English, Dutch and French, and four fixed English words in the light and dark menu.

## Tests that use a page

Cases counted in the source (a case is a fact or a row of data).

| Kind | Classes | Cases |
|---|---|---|
| Parity tests | 30 | 314 |
| Page and client tests in memory | 45 | 266 |
| Other integration tests | 39 | 571 |
| Unit tests | 42 | 484 |
| Architecture tests | 2 | 21 |

Ten parity classes choose from a list (the steps that change with the control); ten name an element directly beside the shared map: anonymous pages, application settings, new ticket, notification settings (two classes), project settings, ticket center, ticket edit, user administration (two classes).

## Sizes

Compressed with Brotli, as the static host serves them.

| What | Compressed |
|---|---|
| Today's published client, what a first visit stores (103 files, 11.53 MB before compression) | 3.45 MB |
| of which the .NET framework and Deskizr's own code | 3,160 KB |
| of which browser libraries | 210 KB |
| of which icon fonts | 102 KB |
| of which stylesheets and images of the original | 37 KB |
| MudBlazor 9.5.0, whole library, not trimmed | 1,314 KB |
| MudBlazor 9.5.0, style sheet and script | 54 KB |
| Design system 1.0.1, both packages, not trimmed | 62 KB |
| Going at the end: Bootstrap's script, date picker, dropzone, jQuery UI, select2 | about 105 KB |
| Going at the end: icon fonts, stylesheets and images of the original | about 140 KB |

The published client was built from this branch into a folder that is not committed. The design system was not added to Deskizr for these figures: its sizes are those of the packages in this computer's NuGet cache.
