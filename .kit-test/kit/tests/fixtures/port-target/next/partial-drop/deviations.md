# Deviations: TicketDesk (DEV-1, a Drop of one part of P-001, and DEV-2 approved)

| Id | Item | Kind | What the original does | What the port does instead | Why | Recommendation | Decision | Date |
|---|---|---|---|---|---|---|---|---|
| DEV-1 | P-001 | Drop | faxes the mail when the mail server is down (`Jobs/Mailer.src`) | nothing: the mail alone | nobody has a fax (Q-1) | approve: the owner answered Q-1 | approved | 2026-12-05 |
| DEV-2 | P-001 | Replace | its own timer loop (`Jobs/Mailer.src`) | the platform's scheduler | maintained by the platform | approve: the same nightly run, less code | approved | 2026-12-05 |
