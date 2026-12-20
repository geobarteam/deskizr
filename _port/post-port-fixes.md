# Post-port fixes

Defects of the original that the port keeps for parity (BR-1) and that the owner wants repaired once the port is closed, as new work under the spec-driven workflow. Each line names the item that keeps the behaviour and the owner's decision.

| # | Item | What to repair | Decided |
|---|---|---|---|
| 1 | P-005 | The edit-profile page can never save: its form posts no user name, which the profile's model requires, so every Save is refused with "The Username field is required." and nothing changes. Repair: take the user name from the session, so a save works (and the demo-mode refusal of the demo users becomes reachable). | By the owner, 2026-12-11 (P-005 note Q-1); superseded the same day: the owner decided to repair it in the port, DEV-29, P-005 reopened |
| 2 | to name from the review | Security review of 2026-12-20 (job 01MA9BB5GXC4J6QQVV7F6PSDMR), finding 5: item, file and recommendation as the review's report gives them (the report is not in this repository; this job had only the finding's number) | By the owner, 2026-12-20: after the port |
| 3 | to name from the review | Security review of 2026-12-20, finding 6: item, file and recommendation as in the review's report | By the owner, 2026-12-20: after the port |
| 4 | to name from the review | Security review of 2026-12-20, finding 7: item, file and recommendation as in the review's report | By the owner, 2026-12-20: after the port |
| 5 | to name from the review | Security review of 2026-12-20, finding 9: item, file and recommendation as in the review's report | By the owner, 2026-12-20: after the port |
| 6 | to name from the review | Security review of 2026-12-20, finding 10: item, file and recommendation as in the review's report | By the owner, 2026-12-20: after the port |
| 7 | to name from the review | Security review of 2026-12-20, finding 11: item, file and recommendation as in the review's report | By the owner, 2026-12-20: after the port |
| 8 | to name from the review | Security review of 2026-12-20, finding 14: item, file and recommendation as in the review's report | By the owner, 2026-12-20: after the port |
| 9 | P-024 | Security review of 2026-12-20, finding 15: the first-run setup stays switched on after the setup (`TicketDesk:SetupEnabled` on in `src/Host/TicketDesk/Api/appsettings.json`); file and recommendation as in the review's report. Operating note until then: switch the first-run setup off (`TicketDesk:SetupEnabled` false in the App Service's settings) once the setup is done | By the owner, 2026-12-20: after the port; the operating note applies now |
| 10 | to name from the review | Security review of 2026-12-20, finding 16: item, file and recommendation as in the review's report | By the owner, 2026-12-20: after the port |
