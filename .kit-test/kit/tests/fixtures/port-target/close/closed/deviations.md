# Deviations: TicketDesk

Every Drop, Replace and Redesign, and every deliberate change of observable behaviour (kind Change). Claude proposes each row with a recommendation; only the owner writes the decision and its date. A rejected row stays as history.

| Id | Item | Kind | What the original does | What the port does instead | Why | Recommendation | Decision | Date |
|---|---|---|---|---|---|---|---|---|
| DEV-1 | P-003 | Redesign | checks the state in the controller (`Domain/Ticket.src:210`) | the entity refuses the edit itself | one place for the rule | approve: the observable behaviour stays the same | approved | 2026-12-06 |
| DEV-2 | P-004 | Replace | its own cookie code (`Web/Startup.src`) | the platform's cookie authentication | maintained by the platform | approve: same sign-in, less code | approved | 2026-12-05 |
| DEV-3 | P-005 | Drop | mails open tickets every night (`Jobs/Mailer.src`) | nothing | nobody reads the mail (Q-1) | approve: the owner answered Q-1 | approved | 2026-12-05 |
