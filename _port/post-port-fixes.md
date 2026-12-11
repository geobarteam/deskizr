# Post-port fixes

Defects of the original that the port keeps for parity (BR-1) and that the owner wants repaired once the port is closed, as new work under the spec-driven workflow. Each line names the item that keeps the behaviour and the owner's decision.

| # | Item | What to repair | Decided |
|---|---|---|---|
| 1 | P-005 | The edit-profile page can never save: its form posts no user name, which the profile's model requires, so every Save is refused with "The Username field is required." and nothing changes. Repair: take the user name from the session, so a save works (and the demo-mode refusal of the demo users becomes reachable). | By the owner, 2026-12-11 (P-005 note Q-1); superseded the same day: the owner decided to repair it in the port, DEV-29, P-005 reopened |
