// Goes to: infrastructure/parameters/<env>.bicepparam, one copy per environment. Replace: <env>, <region>, <login>,
// and the domain and origins of this environment.
// This file holds what differs per environment and is no secret. A secret is read from the environment of the
// workflow's step, which fills it from a secret of the GitHub environment; its value is never written here.

using '../main.bicep'

param environmentName = '<env>'
param location = '<region>'
param staticWebAppLocation = 'westeurope'

param appServicePlanSku = 'B1'
param databaseSku = 'Basic'
param sqlAdministratorLogin = '<login>'

// Read from the environment of the workflow's step, which fills it from the GitHub environment's secret; without the
// variable the file does not build, so an empty password is never deployed.
param sqlAdministratorPassword = readEnvironmentVariable('SQL_ADMINISTRATOR_PASSWORD')

// Empty until the CNAME record to the Static Web App's generated host name exists; then the domain, and one more run
// of the infrastructure workflow.
param clientDomain = ''

// The local client, in a first environment only.
param extraAllowedOrigins = []
