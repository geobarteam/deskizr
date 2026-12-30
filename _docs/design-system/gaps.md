# Gaps: what Deskizr needs and the design system lacks

Version 1.0.1 has no part for these (spec `_specs/DesignSystem/spec.md`, Gaps). The owner decides whether a proposal is sent; Claude never sends one.

| Id | Need | Where | Built | Proposal | State |
|---|---|---|---|---|---|
| GAP-1 | Tag field whose tags keep an order | `src/Host/TicketDesk/Client/Tickets/Pages/NewTicketPage.razor`, `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor`, `src/Host/TicketDesk/Client/Tickets/Pages/ApplicationSettingsPage.razor` | an own component, from slice 10 | a tag field | open |
| GAP-2 | Upload area with a list of files | `src/Host/TicketDesk/Client/Tickets/Pages/NewTicketPage.razor`, `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor` | an own component on MudBlazor's file upload, from slice 11 | an upload part | open |
| GAP-3 | Text editor for formatted text and Markdown | `src/Host/TicketDesk/Client/Tickets/Pages/NewTicketPage.razor`, `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor` | an own component around the two libraries, from slice 12 | none: its guide says the application keeps its own | open |
| GAP-4 | List of labels and values | `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor`, `src/Host/TicketDesk/Client/Tickets/Pages/FirstRunSetupPage.razor` | an own component, from slice 8 | a detail list | open |
| GAP-5 | Table: sort by several columns, start page, pager for one page | `src/Host/TicketDesk/Client/Tickets/Pages/TicketCenterPage.razor`, `src/Host/TicketDesk/Client/Users/Pages/UsersPage.razor` | own column titles and MudBlazor's pagination around DvDataTable, from slice 7 | options on the table | open |
| GAP-6 | Texts of the light and dark menu; Sign in and Sign out through the shell; German and Portuguese | `src/Host/TicketDesk/Client/Layout/AppFrame.razor` | the menu cannot be built in Deskizr and is not shown until slice 21; the others are worked around with Deskizr's own texts | German and Portuguese texts, and replaceable words in the menu; ordered before slice 21 | open |
| GAP-7 | A light part inside a dark page | `src/Host/TicketDesk/Client/Tickets/Pages/TicketPage.razor`, `src/Host/TicketDesk/Client/Tickets/Pages/NewTicketPage.razor` | cannot be built without fixed colours; needed in slice 21 | a light area inside dark pages; ordered before slice 21 | open |
