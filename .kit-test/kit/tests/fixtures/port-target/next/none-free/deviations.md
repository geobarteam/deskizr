# Deviations: TicketDesk (DEV-1 open)

| Id | Item | Kind | What the original does | What the port does instead | Why | Recommendation | Decision | Date |
|---|---|---|---|---|---|---|---|---|
| DEV-1 | P-003 | Redesign | checks the state in the controller (`Domain/Ticket.src:210`) | the entity refuses the edit itself | one place for the rule | approve: the observable behaviour stays the same | open | |
