---
name: setup-azure-deploy
description: "Write the infrastructure and the deployment of this project's applications for Azure: the Bicep files under infrastructure/, the four GitHub Actions workflows and infrastructure/README.md with the checklist of the first deployment, from the templates of the azure-deploy pack. Use once in a project that will be deployed to Azure, and again when an application is added. It writes files only: it never signs in to Azure, creates a resource, sets a secret or starts a workflow."
argument-hint: "Nothing, or the application that was added"
---

# Set up the deployment to Azure

Writes, for this project, what the rule `.claude/rules/deployment-azure.md` describes: `infrastructure/` (the Bicep files), the four workflows under `.github/workflows/`, and `infrastructure/README.md`. The rule is the source of every statement; this skill applies it to the applications the project has. The templates stand in `.claude/templates/azure-deploy/`. Run it once in a project, and again when an application is added.

**What this skill never does.** It never signs in to Azure, never creates or changes a resource, never sets a secret or a variable, and never starts a workflow: those are the owner's, by the checklist of the first deployment. It writes no secret into any file and asks for none: where a secret is needed it writes the secret's name and where the owner sets it.

**Unattended** (`ZYGGY_JOB` set, so nobody is there to answer): it asks nothing, takes the recommended value for each thing it would have asked, and lists every value it took that way in its final answer. A file that already exists is left as it is and named in the final answer.

## 1. Read

Read first, and change nothing yet:

1. The rule, `.claude/rules/deployment-azure.md`, and the templates under `.claude/templates/azure-deploy/`. When the rule or the templates are missing, stop and say that the `azure-deploy` pack is not installed.
2. The solution and its project files, for the applications:
   - a project on the web SDK (`Microsoft.NET.Sdk.Web`) is an **App Service** application: an API, or a site rendered on the server;
   - a project on the Blazor WebAssembly SDK (`Microsoft.NET.Sdk.BlazorWebAssembly`) is a **Static Web App** client;
   - a **migrations** project by what the solution holds: a project that runs the database's migrations (its name, a migrations library it references, a folder of scripts).
3. What `infrastructure/` and `.github/workflows/` already hold.
4. The remote's main branch (`git ls-remote --symref origin HEAD`). Without a remote it is asked in step 2; in a job it is `main`, and the final answer says so.
5. The .NET version the projects target, for the workflows.

When the project has no application of the three kinds (no web project and no WebAssembly client), say so, name the three kinds this skill serves, and write nothing.

## 2. Show and ask

Show what was found: each application with its kind and its project file, the migrations project, the main branch, and each file that already exists.

Then ask only what cannot be read, each with the recommended answer first:

| Question | Recommended |
|---|---|
| The prefix every resource name starts with | the solution's name in lowercase, without dots, shortened to at most ten letters and digits |
| The environments, each with its region | `dev` and `prd`, in the region the owner names; without one, West Europe |
| Which client calls which API | the API in the same folder or with the same name stem as the client |
| Each client's domain, per environment | none yet: the parameter stays empty and the client answers under its generated host name |
| The command that runs the migrations | `dotnet run --project <the migrations project> --configuration Release` |

Attended, ask these in one round. In a job, ask nothing: take each recommended value, and keep the list for the final answer.

A value the owner gives that is a secret (a password, a key, a connection string) is not taken: say that the skill writes only the secret's name, and that the owner sets its value in the GitHub environment.

## 3. Write the files

From the templates, with every placeholder replaced by the project's value:

- **`infrastructure/main.bicep`**: the prefix; one module call per application (an App Service module call per API or site, a Static Web App module call per client), and the modules the project needs (the plan, the SQL database when there is a migrations project, the storage account, Application Insights). For a client, its origins (its domain once it has one, and its generated host name) go on the API it calls, as that API's allowed origins.
- **`infrastructure/modules/`**: the modules `main.bicep` calls, as the templates have them.
- **`infrastructure/parameters/<env>.bicepparam`**: one parameter file per environment, with the region, the SKUs and the domains. No secret: a secret is read from the environment of the workflow's step, as the template shows.
- **`.github/workflows/build.yml`**, **`deploy-infrastructure.yml`**, **`deploy.yml`**: the four workflows of the rule, with one deployment job per application in `deploy.yml`, in the rule's order (the migrations, every App Service, every Static Web App, the summary), each client's job needing the job of the API it calls, and every job named in the summary.
- **`.github/workflows/deploy-<env>.yml`**: one caller per environment. The first environment's starts when the build on the main branch ends green; every other environment's is started by hand only.

**A file that exists is not overwritten.** Show what differs between the file and what this skill would write, and ask per file: keep it, or replace it. In a job, leave the file and name it in the final answer.

**When an application is added** (a later run): add its module call and its parameter values to `main.bicep` and the parameter files, its deployment job to `deploy.yml` and its line to the summary, and leave everything else as it is.

## 4. Write `infrastructure/README.md`

For the owner and for the next session. It holds names, never a value of a secret:

- **The resources per environment**, with their names as `main.bicep` derives them.
- **The variables and secrets each GitHub environment needs**: the name of each, and where its value comes from (the variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` and `AZURE_SUBSCRIPTION_ID` from the application registration; each secret from where the owner keeps it). Never a value.
- **The DNS records** per client and environment: the CNAME record to the generated host name, or that the domain is still open.
- **The checklist of the first deployment**, per environment, as the rule has it, each step with what is still to do: the application registration and its federated credential; the GitHub environment with its variables and secrets; the infrastructure workflow; the deployment workflow; the DNS records and the domains; the infrastructure workflow once more.

## 5. Prove what was written

As far as the machine allows:

- When the Azure CLI is there (`az version` answers): run `az bicep build --file infrastructure/main.bicep`, which builds the template on this machine and reaches nothing in Azure. An error is repaired in the file this skill wrote, and the build is run again.
- When the Azure CLI is not there, or the session runs in a sandbox that cannot run it: the template is not built. Say so plainly in the final answer, and name `az bicep build --file infrastructure/main.bicep` as the owner's step. Do not claim the template builds.
- Check that no file this skill wrote holds a value of a secret, and that every workflow signs in by OIDC federation (no `creds:`).

## 6. Final answer

- The files written, and the files left as they were, each with its reason.
- The applications found, each with its kind and its resource names.
- The values taken without asking (in a job: every recommended value that was taken).
- What the build of the template said: its result, or that it was not run and why.
- What the owner does next: the checklist of the first deployment in `infrastructure/README.md`, starting with the application registration. Nothing is committed: committing is the owner's.
