---
paths:
  - "src/**"
  - "infrastructure/**"
  - ".github/workflows/**"
  - "**/staticwebapp.config.json"
---
<!-- guideline: architecture -->
# A Blazor WebAssembly client on an Azure Static Web App, its API on an Azure App Service

The architecture of this project: for a port the architecture of the target, for any other project its own. The skills and agents find it by its first line, `<!-- guideline: architecture -->`, not by its name. It loads for the files under `src/`, `infrastructure/` and `.github/workflows/`, and for `staticwebapp.config.json` wherever it lies. The names of hosts, projects and resources are the project's own; this guideline writes them as placeholders in angle brackets.

## How to use it

- **Before writing code**: name the host each new piece belongs to, the client or the API, and stop when a piece would need a secret in the browser: that piece belongs to the API.
- **When judging a diff**: report what breaks a statement below, with the statement.

Each statement below is one a finding can quote. A statement marked ⚠️ is a security rule: it is applied in full, and never weakened for convenience.

## What runs where

- Two deployables.
- The **client**: a standalone Blazor WebAssembly project, published as static files to an Azure Static Web App on the Free plan, reached under the application's own domain.
- The **API**: an ASP.NET Core project on a Linux Azure App Service, reached under its `azurewebsites.net` name, with no domain of its own.
- The API never serves the client and does not reference its project.

**Why.** The Static Web App's Free plan gives hosting, the custom domain and its managed certificate at no cost; the App Service plan is the only paid compute, and one plan may carry several APIs. The price is that the client and the API are different sites: every call is cross-origin, and a session cookie of the API is a third-party cookie. The statements on CORS, the session and the state-changing requests below are what that price asks.

## What may stand in the browser ⚠️

- Everything the client project and the contracts project hold is public: no secret, no connection string, no key, no server-only package.
- `wwwroot/appsettings*.json` holds only public values: the API's address and addresses of public content.

## Code structure

- The client references only the contracts project, never the application or data access projects. The API references the application and the contracts projects.
- In the client: one folder per feature, with `Pages/` (a `.razor` file and its code-behind) and its view models (an interface and a class, registered scoped), and `Shared/` for what features share.
- A page injects its view model and holds no logic of its own.
- The Refit interfaces live in the contracts project, each route equal to the controller's.
- A service delegate per API area wraps its Refit client, catches the client's failure and returns a result type.
- A view model calls a service delegate, never a Refit client or an `HttpClient`.

## Registrations

- One extension method of the client registers every Refit client, service delegate, service and view model. `Program.cs` calls it and registers nothing of these itself.
- Every Refit client and every named `HttpClient` gets its base address from configuration and the cookie handler. No client is created without it.

## Client to API

- The API's address is `Api:BaseAddress`, in `wwwroot/appsettings.json` for local work and `wwwroot/appsettings.<Environment>.json` per deployed environment.
- The environment is fixed at publish: `-p:WasmApplicationEnvironmentName=<Environment>`.
- The cookie handler sets the browser's credentials mode to include and its request mode to CORS on every request (`CookieHandler.cs.txt`).

## CORS ⚠️

- One CORS policy, the API's own, in code (`ApiCrossSiteSetup.cs.txt`).
- The origins come from configuration, `AllowedOrigins`: the client's own domain, the Static Web App's generated host name, the local client.
- An explicit list of methods and an explicit list of headers; credentials allowed.
- Never any origin, never a wildcard, never an origin taken from the request.
- The middleware order is CORS, HTTPS redirection, authentication, authorization.
- The App Service's platform CORS is not set: when set, it answers before the application, and its list, not the application's, decides.

## Session ⚠️

For an application with sign-in. An application without sign-in has no session: this section, the Data Protection keys and the bearer value do not apply to it; CORS, the origin check of the state-changing requests and what may stand in the browser still do.

- The API sets a session cookie that is `HttpOnly`, `Secure` and `SameSite=None`, with sliding expiration.
- The API answers 401 to an unauthenticated API call, never a redirect.
- A browser that blocks third-party cookies drops the cookie, so on sign-in the API also issues a session token: random, stored on the server only as a hash, with an expiry, revocable, and revoked on sign-out.
- The client keeps the session token in browser storage, and the cookie handler sends it as `Authorization: Bearer`.
- A policy scheme of the API authenticates by the bearer handler when the header is present and by the cookie otherwise.
- Never a user id, a customer id or any other value that does not expire and cannot be revoked as the bearer value.
- The client's authentication state comes from the API (`GET /api/auth/me`) and is anonymous when that call fails.
- Browser storage holds the session token and its expiry, and no personal data: no name, no e-mail address.
- A browser without storage (private browsing) rests on the cookie alone; when it also blocks the cookie, its user signs in again on every visit.
- How a user proves who they are (a link by e-mail, a password, an identity provider) is the project's.

The way out when the bearer fallback is not wanted: give the API a subdomain of the client's domain. The cookie is then first-party and the fallback is no longer needed. That is a change of architecture, decided by the owner and written in the project's own rules.

## Data Protection keys ⚠️

- The API persists its Data Protection key ring to a private blob container, under an application name that never changes, so the session cookie survives a deployment and a second instance.
- Without a configured container it starts on the default key ring and logs a warning.

## State-changing requests ⚠️

- Every action that changes state takes a JSON body and no form post, so a browser sends a preflight first.
- The API refuses a `POST`, `PUT`, `PATCH` or `DELETE` whose `Origin` header is present and is not an allowed origin, with 403, before authentication (`ApiCrossSiteSetup.cs.txt`, which also refuses a form post on such a request, with 415).

## Controllers

- `[ApiController]`, and `[Authorize]` on the controller; `[AllowAnonymous]` only on an action that must be public and is named as such.
- An HTTP status that says what happened (200, 400, 401, 403, 404); no business logic; a DTO of the contracts project in and out.
- An action that takes a tenant or an owner id checks that the caller belongs to it and answers 403 otherwise.

## The static host

- `wwwroot/staticwebapp.config.json` (the template of that name; it holds no comment, so this line says where it goes: the client project's `wwwroot/`, with nothing to replace).
- `navigationFallback` rewrites to `/index.html`, excluding the static folders (`/css/*`, `/js/*`, `/_framework/*`, `/_content/*`), `/api/*` and the file types served as they are.
- `Cache-Control: no-cache` for `/service-worker.js` and `/service-worker-assets.js`.
- The headers `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` and `Referrer-Policy: strict-origin-when-cross-origin` on every response.
- The MIME types of `.wasm`, `.json` and `.dll`.
- The file is part of the client project, so every deployment carries it.

## The service worker

- The client project declares the worker: the `ServiceWorkerAssetsManifest` property and the `ServiceWorker` item with its `PublishedContent`. The published worker then replaces the development one, which caches nothing.
- The published worker calls `skipWaiting()` on install and `clients.claim()` on activate, and deletes the caches of earlier versions (`service-worker.published.js`).
- `index.html` registers it with `updateViaCache: 'none'`, reloads the page once when a new worker takes control (not on the first install, and never twice), and asks for an update each time the page becomes visible again (`index-service-worker.html`).
- Without these a phone keeps serving the build before last.
- A browser without service worker support shows the page without the worker.

## What it asks of the deployment

The infrastructure and the pipeline are those of the `azure-deploy` pack: its rule, `.claude/rules/deployment-azure.md`, and its templates under `.claude/templates/azure-deploy/`. This guideline repeats none of them and holds no Bicep and no workflow of its own. This architecture asks of them:

- A Static Web App on the Free plan for the client, with the application's own domain.
- An App Service for the API, without a domain of its own and without platform CORS.
- The allowed origins and the name of the Data Protection container as settings of the API's App Service.
- A private blob container for the Data Protection keys.
- The client published with the environment's name and uploaded as published.
- The API deployed before the client, so a new client never calls an old API.

## Health

- The API answers `/health` (every check), `/health/ready` (the checks of what it depends on) and `/health/live` (no check), each as JSON.
- The App Service's health probe uses one of them.

## Local work

- The client and the API run on two local ports, so the local setup is cross-origin as well.
- The local client's origin stands in the API's development `AllowedOrigins`, and the client's `appsettings.Development.json` names the local API.

## Anti-patterns

| Never | Because |
|---|---|
| A secret, a connection string or a key in the client project, the contracts project or `wwwroot/appsettings*.json` | Everything the browser downloads is public |
| A reference from the client to the application or data access projects | Their code would be shipped to the browser |
| `AllowAnyOrigin`, a wildcard origin, or `SetIsOriginAllowed` answering with the request's origin | With credentials, every site could call the API as the signed-in user |
| The platform CORS of the App Service beside the application's policy | Two lists, and the platform's decides |
| A session cookie without `Secure`, or with a `SameSite` other than `None` | The browser does not send it from the client's site |
| A redirect to a sign-in page from an API call | The client cannot follow it; it expects 401 |
| A user id or another value that cannot be revoked as the bearer value | Whoever learns it is that user for ever |
| A name, an e-mail address or other personal data in browser storage | A script that reads the storage learns it |
| A state-changing action that takes a form post | A form posts without a preflight, from any site |
| An `HttpClient` or a Refit client created without the cookie handler | Its calls carry no session |
| A view model that calls a Refit client or an `HttpClient` | The failure handling of the service delegate is skipped |
| A Bicep file or a workflow written from this guideline | They are the `azure-deploy` pack's |
| The API serving the client's files | One deployable again, and the Free hosting is lost |

## The templates

The templates stand in `.claude/templates/blazor-wasm-azure/`. Each but the JSON file starts with a comment that says where it goes and what to replace; every project value is a placeholder in angle brackets. A template of C# code ends in `.cs.txt`, so that no project compiles it where it lies.

| Destination folder | Templates | What they hold |
|---|---|---|
| `<client-project>/wwwroot/` | `staticwebapp.config.json`, `service-worker.published.js`, `index-service-worker.html` | the static host's configuration, complete, nothing to replace; the published service worker, complete; and, as the last script of `index.html`, the registration of the worker |
| `<client-project>/Shared/Services/` | `CookieHandler.cs.txt`, `ISessionTokenStore.cs.txt` | the client's handler (credentials, request mode and the bearer value), and the interface of the store of the session token (written only with the sign-in) |
| `<api-project>/CrossSite/` | `ApiCrossSiteSetup.cs.txt`, `SessionTokens.cs.txt`, `ISessionTokenValidator.cs.txt`, `SessionTokenAuthenticationHandler.cs.txt` | the API's setup (the CORS policy, the policy scheme with the cookie and the session token handler, the Data Protection keys, the origin check, the health endpoints, and the order of the middleware); the session token's creation and hash, the project's session store and the handler that authenticates by the token (the last three written only with the sign-in) |

The guideline and the templates say the same: a statement that a template implements names the template, and a template implements no rule this guideline does not state.
