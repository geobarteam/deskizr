# Port note: P-028 Azure support

## Item

- **Id**: P-028
- **Name**: Azure support: Azure Search, Azure Blob storage and queue, the two WebJobs, the publish scripts
- **Class**: Drop

## Source paths

Here and in Target paths a code span that looks like a path (it holds a / or ends in a file extension, such as Web.config, with its lines if any) is checked as one: it exists, and so do its lines; any other code span is not read as a path.

`TicketDesk/TicketDesk.Search.Azure/`
`TicketDesk/TicketDesk.IO/AzureConnectionHelper.cs`
`TicketDesk/TicketDesk.IO/QueueStorage/AzureQueueProvider.cs`
`TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs`
`TicketDesk/TicketDesk.PushNotifications.Job/Program.cs`
`TicketDesk/TicketDesk.PushNotifications.Job/Functions.cs`
`TicketDesk/TicketDesk.SearchMonitor.Job/Program.cs`
`TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs`
`TicketDesk/PublishScripts/`
`TicketDesk/TicketDesk.Web.Client/Properties/webjobs-list.json`

## Target paths

None: the item is dropped and nothing of it is carried over. The port's own hosting on Azure (the Static Web App and the App Service) is the `azure-deploy` pack's `setup-azure-deploy`, not this item, and has not been written yet.

## Behaviour

Each observable behaviour of the source, with the parity test that pins it.

| Behaviour | Source | Parity test |
|---|---|---|
| Search goes to Azure Search when its service name and key, or its connection string, are set; otherwise to the local Lucene index | `TicketDesk/TicketDesk.Search.Azure/AzureSearchConector.cs:55-67` | none: dropped under DEV-24, approved by the owner 2026-12-10; the local index is P-016's |
| Attachments go to Azure Blob storage, and the search work to an Azure queue, when the `AzureStorage` connection string is set; otherwise to the local file store and the in-process queue | `TicketDesk/TicketDesk.IO/AzureConnectionHelper.cs:65`, `TicketDesk/TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs:32`, `TicketDesk/TicketDesk.IO/QueueStorage/AzureQueueProvider.cs:30` | none: dropped under DEV-24; the local file store is P-015's |
| On an Azure web site (`WEBSITE_SITE_NAME` set) the web application leaves notification delivery to the push notification WebJob, which runs the same delivery timer in a WebJob host; the search monitor WebJob indexes from the queue | `TicketDesk/TicketDesk.Web.Client/App_Start/Startup.PushNotifications.cs:62`, `TicketDesk/TicketDesk.PushNotifications.Job/Program.cs:22-23`, `TicketDesk/TicketDesk.SearchMonitor.Job/Program.cs:31` | none: dropped under DEV-24; delivery is the hosted service of P-022 (DEV-17) |
| PowerShell scripts and a publish profile publish the application to an Azure web site with its WebJobs | `TicketDesk/PublishScripts/Publish-WebApplicationWebsite.ps1` | none: dropped under DEV-24 |

## Flows

- **None**: the item is dropped (DEV-24): none of it runs without Azure settings, as in the reference run, and nothing of it is carried over, so there is nothing a user can walk on the port.

## Deviations

DEV-24 (Drop, approved by the owner 2026-12-10): the local Lucene index and the local file store only, as the original behaves without Azure settings; notifications delivered by the hosted service of P-022; no publish scripts; the port's own hosting on Azure is written by the `azure-deploy` pack. Reason: none of it runs in the reference run, the clients (RedDog.Search, BlobFileSystem.Azure) have no successor, and one WebJob's project is malformed at the commit (inventory Q-6). Storing attachments in Azure Blob storage can come later as a new feature (roadmap Q-5).

## Proof

- **Reference gate**: none: a dropped item has no parity test (port-item § 1: an approved Drop is set `dropped`, not ported)
- **Seen red on the port**: none: nothing ported
- **Item gate**: none: no test added
- **Mutation**: none: no production file changed

Leftovers checked by reading the port (2026-12-17): no package, setting or code under `src/` reads an Azure Search, Azure Storage or queue setting; the port has no WebJob, no publish script, no publish profile and no `infrastructure/` folder yet. What stays names Azure only as the original shows it to a user, carried over by other items: the home page's greeting on an Azure host (P-001, from `WEBSITE_SITE_NAME`), the first-run setup page's Azure Info panel (P-024), whose Azure Search and Azure Storage rows stay empty, as the original's do without those settings, and the home page's change list "Deployable to Azure" (roadmap Q-9). None of them links to or calls a dropped feature.

## Review

- **Verdict**: none: a dropped item gets no parity review (nothing ported)

## Questions

None of its own; roadmap Q-9 comes in part from this item's leftover check.

## Cost

- **Start**: 2026-12-17 16:25
- **End**: 2026-12-17 16:30
- **Elapsed**: 0h 05m
- **Agent cost**: pending
- **Owner time**: pending

## Lessons for the pack

None.
