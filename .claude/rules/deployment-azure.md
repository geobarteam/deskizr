---
paths:
  - "infrastructure/**"
  - ".github/workflows/**"
---
# Deploying to Azure by Bicep and GitHub Actions

How an application of this project reaches Azure: its resources as Bicep in `infrastructure/`, its build and deployment as GitHub Actions in `.github/workflows/`. It loads for the files under those two folders. It serves three kinds of application: an ASP.NET Core application on an App Service (an API, or a site rendered on the server), a Blazor WebAssembly client on a Static Web App, and a database with a project that migrates it.

Each statement below is one a finding can quote. Before writing or changing a file under `infrastructure/` or `.github/workflows/`: read the statement that covers it, and start from the template (The templates, below). The skill `setup-azure-deploy` writes these files for the project's applications from the templates: run it once in a project, and again when an application is added. When judging a diff: report what breaks a statement, with the statement. The names of applications, resources and environments are the project's own; this rule writes them as placeholders: `<prefix>` (the short name every resource starts with), `<env>` (an environment), `<app>` (an application's short name).

## Environments

- Each environment (`dev`, `prd`, or the project's own names) is one Azure resource group, `<prefix>-<env>-rg`, one GitHub environment of the same name, and one parameter file, `infrastructure/parameters/<env>.bicepparam`.
- Nothing is shared between environments unless the project's own rules name it.
- Production may stand in another subscription: the subscription is a variable of the GitHub environment, not a value of a workflow.

## Names

- Every resource name is derived in `main.bicep` from the prefix and the environment, never typed twice:

| Resource | Name |
|---|---|
| App Service plan | `<prefix>-<env>-plan` |
| App Service | `<prefix>-<env>-<app>-api`, or `-web` for a site rendered on the server |
| Static Web App | `<prefix>-<env>-<app>-swa` |
| SQL server and database | `<prefix>-<env>-sql` and `<prefix>-<env>-db` |
| Storage account | `<prefix><env>storage` |
| Application Insights | `appi-<prefix>-<env>` |

- A workflow reads a name from the deployment's outputs or derives it the same way, from the prefix and the environment it was given. It holds no name of its own.

## Infrastructure as Bicep

- `infrastructure/main.bicep`, at resource group scope, calls one module per kind of resource, once per application where the kind is per application.
- **The App Service plan**: Linux, one per environment, its SKU a parameter, carrying every App Service of the environment.
- **An App Service**: HTTPS only, FTPS off, TLS 1.2 or later, always on where the plan allows it, a health check path, its settings and connection strings as parameters. No platform CORS: an application that another site calls sets its own CORS policy in code, from the allowed origins it gets as a setting.
- **A Static Web App**: on the Free plan, its custom domain a parameter that is empty until the DNS record exists.
- **The SQL server and database**: TLS 1.2 or later, the database SKU a parameter.
- **The storage account**: HTTPS only, TLS 1.2 or later, no public blob access unless a parameter says so, its containers private.
- **Application Insights** on a Log Analytics workspace.
- A resource made by hand is a fault: what the template does not describe does not exist for the next environment. A resource the project needs is added to the template, as a module, and deployed by the infrastructure workflow.

## Parameters and secrets ⚠️

- A parameter file holds what differs per environment and is no secret: the region, the SKUs, the domains, the allowed origins.
- A secret is a `@secure()` parameter of the template, filled by the workflow from a secret of the GitHub environment.
- A secret is never written in a parameter file, in a workflow, in a template's default, or in the output of a step, and it is never an output of a deployment.
- The parameter file reads a secret from the environment of the workflow's step (`readEnvironmentVariable`), which the step fills from the GitHub environment's secret: the value is on no command line. Without the variable the file does not build, so an empty secret is never deployed.
- A connection string the template can build itself (storage, Application Insights) is built there and set on the App Service, so nobody copies it from the portal. The SQL connection string is built in `main.bicep` from the server's name and the secure password, and set on the App Service the same way.

## Signing in to Azure ⚠️

- A workflow signs in by OIDC federation: `permissions: id-token: write`, and `azure/login` with the client id, the tenant id and the subscription id as variables of the GitHub environment (`AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`).
- No client secret and no credentials document is stored: not as a secret of the repository, not as a secret of an environment, not in a file. A workflow that signs in with `creds:` breaks this rule.
- One application registration per repository, with one federated credential per GitHub environment, and the role Contributor on that environment's resource group only: not on the subscription, and not on another environment's group.

The one-time setup, by the owner, signed in to Azure with the right to register an application and to give a role. Per repository, once:

1. Register the application and its service principal: `az ad app create --display-name <prefix>-github`, then `az ad sp create --id <application-id>`.

Per environment, once:

2. Create the resource group: `az group create --name <prefix>-<env>-rg --location <region>`. The role is given on the group, so the group comes first.
3. Give the role on that group only: `az role assignment create --assignee <application-id> --role Contributor --scope /subscriptions/<subscription-id>/resourceGroups/<prefix>-<env>-rg`.
4. Add the federated credential of the GitHub environment: `az ad app federated-credential create --id <application-id> --parameters credential.json`, where the file holds the name `<env>`, the issuer `https://token.actions.githubusercontent.com`, the subject `repo:<owner>/<repository>:environment:<env>` and the audience `api://AzureADTokenExchange`.
5. In the repository's settings on GitHub, create the environment `<env>` with the variables `AZURE_CLIENT_ID` (the application's id), `AZURE_TENANT_ID` and `AZURE_SUBSCRIPTION_ID`, and the secrets the workflows name. For production, add the reviewers who must approve a deployment.

None of the three ids is a secret: with the federated credential they are of use only to a workflow of this repository that runs under that environment.

## The workflows

Four files:

- **`build.yml`**: on every push to the main branch and on every pull request: restore, build and test. Nothing is deployed from a red build.
- **`deploy-infrastructure.yml`**: started by hand, with the environment as input. It creates the resource group when it is missing and deploys `main.bicep` with that environment's parameter file.
- **`deploy.yml`**: a reusable workflow that takes the environment and deploys every application to it.
- **A caller per environment**, `deploy-<env>.yml`: the first environment's starts when the build on the main branch ends green; production's is started by hand only.

## The order of a deployment

Every job that deploys runs under the GitHub environment, in this order:

1. The database migrations.
2. Every App Service, each by `dotnet publish` and the deployment of its output.
3. Every Static Web App, each by `dotnet publish` with `-p:WasmApplicationEnvironmentName=<Environment>` after the `wasm-tools` workload is installed. Its published `wwwroot` is uploaded as it is; the platform's own build is skipped.
4. A summary with each job's result.

- A client is never deployed before the API it calls: its job needs the job of that API.
- A failed migration stops everything after it.

## The Static Web App's token ⚠️

- The deployment token is read at deployment time from Azure, after the sign-in.
- It is masked in the log before any other use.
- It is never stored: not as a secret of the repository or of an environment, not in a file, and it is no output of the infrastructure's deployment.

## Domains

- A Static Web App's own domain: first the CNAME record to its generated host name; then the domain in the environment's parameter file and one more run of the infrastructure workflow. The certificate is the platform's.
- An apex domain cannot hold a CNAME record: it needs the platform's TXT validation and an alias record to the Static Web App, and the validation method of the module's domain resource is then the TXT one.
- An App Service keeps its Azure name unless the project's own rules give it a domain. Those steps are done by hand: the CNAME record to the App Service's Azure name and the TXT record `asuid.<host>` with the App Service's verification id; `az webapp config hostname add`; then a managed certificate, created and bound to the host name.

## The first deployment of an environment

In this order:

- [ ] The application registration (once per repository), the environment's resource group, the role on it and the federated credential (Signing in to Azure, steps 1 to 4).
- [ ] The GitHub environment with its variables and secrets (step 5).
- [ ] The infrastructure workflow, for this environment.
- [ ] The deployment workflow, for this environment.
- [ ] The DNS records, then the domains in the environment's parameter file.
- [ ] The infrastructure workflow once more.

## Cost

The default SKUs are the cheapest that carry a small application, so the cheap default is a decision and not an accident. By order of size, per environment and per month; the Azure pricing page has the amount for the region:

| Resource | Default | Order of size |
|---|---|---|
| App Service plan | B1, Linux | the largest part: some ten to fifteen euros, however many App Services it carries |
| SQL database | Basic | about five euros |
| Static Web App | Free | nothing, its domain and certificate included |
| Storage account | Standard, locally redundant | cents |
| Application Insights | 30 days kept | nothing below the free monthly volume |

What to raise first, and why:

1. The plan, to a Standard SKU, for deployment slots (a deployment without downtime) or for scale out; to a larger size when the App Services it carries start slowly together.
2. The database, to a Standard SKU, when the Basic one's limits on size or load are reached.
3. The Static Web App's plan, to Standard, only for what the Free plan lacks: more than two custom domains, a service level agreement, private endpoints.

## The templates

The templates stand in `.claude/templates/azure-deploy/`. Each starts with a comment that says where the file goes and what to replace; every project value is a placeholder in angle brackets.

| Template | Goes to |
|---|---|
| `infrastructure/main.bicep` | `infrastructure/main.bicep`: the parameters, the derived names, one module call per resource, the outputs a workflow reads |
| `infrastructure/modules/app-service-plan.bicep`, `app-service.bicep`, `static-web-app.bicep`, `sql-database.bicep`, `storage.bicep`, `application-insights.bicep` | `infrastructure/modules/`, under the same names: one module per kind of resource |
| `infrastructure/parameters/environment.bicepparam` | `infrastructure/parameters/<env>.bicepparam`, one copy per environment |
| `workflows/build.yml`, `workflows/deploy-infrastructure.yml`, `workflows/deploy.yml` | `.github/workflows/`, under the same names |
| `workflows/deploy-environment.yml` | `.github/workflows/deploy-<env>.yml`, one copy per environment: the caller of `deploy.yml` |

After the files are in place: `az bicep build --file infrastructure/main.bicep` must end without an error before the infrastructure workflow is run.
