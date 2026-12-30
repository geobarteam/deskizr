# After the port: product features

Two major changes to Deskizr that come after the TicketDesk port (P-000 to P-030), decided by the owner on 2026-12-18. They are not roadmap items of the port: they change no row, state or cost of `_port/roadmap.md`, and nothing that `node scripts/port.mjs check --close` reads. This file stands apart from the port's artefacts on purpose, and the port's tools do not read it. Each feature is built under the spec-driven workflow once the port is closed, with a spec of its own. The ids F-001 and F-002 are this file's own and are not the inventory's feature ids (`F-<n>`).

Size uses the roadmap's scale (S fits in one session, M takes two or three, L more than three). Here it is a guess, made before any spec.

| Id | Title | Size (guess) | Depends on | Status |
|---|---|---|---|---|
| F-001 | Modern look and feel | L (guess) | Digiverse design system v1 (new repository `geobarteam/digiverse-design-system`, not yet created) | planned |
| F-002 | Multi-tenant self-registration | L (guess) | The port's close; F-001 preferred, not required | planned |

## F-001 Modern look and feel

- **Status**: planned
- **Size**: L (a guess)
- **Depends on**: Digiverse design system v1, in a new repository `geobarteam/digiverse-design-system`, not yet created
- **Goal**: Deskizr feels like a modern web app.
- **Scope**:
  - Move the Blazor WebAssembly client onto the Digiverse design system: design tokens as CSS custom properties, plus a Blazor component library shipped as a NuGet package, replacing the TicketDesk-era look.
- **Out of scope**: behaviour changes. The parity tests keep passing, except for intended visual differences.
- **Open points for its spec**:
  - What design system v1 holds (tokens, components) and when it is available.
  - Which parity tests or selectors change with the new markup, and how an intended visual difference is recorded.

## F-002 Multi-tenant self-registration

- **Status**: planned
- **Size**: L (a guess)
- **Depends on**: the port's close (it starts after it); F-001 preferred, not required
- **Goal**: a new tenant registers for Deskizr inside Deskizr itself, with no separate web app.
- **Scope**:
  - Self-registration of a new tenant inside Deskizr, using the same experience as the Calizr project (repository `salon25-api`), but simpler.
  - No payment for now.
  - Authentication by e-mail, as in Calizr, replacing Deskizr's current sign-in.
  - For now, mail is sent from the Calizr sending domain. This is to be changed later.
- **Open points for its spec**:
  - The tenant isolation model: a database, a schema or a row per tenant.
  - What happens to the existing single-tenant data and to demo mode.
  - How the sign-in change affects the behaviour and tests of P-004 (sign-in, sign-out, authorization) and P-005 (own account).
  - When and to what the sending domain changes.
