// Goes to: infrastructure/main.bicep. Replace: <prefix> (the short name every resource starts with), <app> (each
// application's short name) and the settings of each application; add one module call per further application and
// remove the kinds of resource the project does not have.
// Deployed by .github/workflows/deploy-infrastructure.yml:
//   az deployment group create --resource-group <prefix>-<env>-rg --template-file infrastructure/main.bicep --parameters infrastructure/parameters/<env>.bicepparam

targetScope = 'resourceGroup'

// ---- Parameters: what differs per environment. A value that is no secret stands in parameters/<env>.bicepparam.

@description('The environment\'s name, as in the resource group, the GitHub environment and the parameter file')
param environmentName string

@description('The Azure region')
param location string = resourceGroup().location

@description('The region of the Static Web Apps, which only some regions offer')
param staticWebAppLocation string = 'westeurope'

@description('The App Service plan\'s SKU')
param appServicePlanSku string = 'B1'

@description('The database SKU')
param databaseSku string = 'Basic'

@description('The SQL administrator\'s login')
param sqlAdministratorLogin string

@description('The SQL administrator\'s password: a secret of the GitHub environment, passed by the workflow, never written in a file')
@secure()
param sqlAdministratorPassword string

@description('The client\'s own domain, or empty until its CNAME record exists')
param clientDomain string = ''

@description('The origins that may call the API, beside the client\'s domain and its generated host name (the local client, for one)')
param extraAllowedOrigins array = []

// ---- Names: every one derived here from the prefix and the environment, and typed nowhere else.

var prefix = '<prefix>'
var envPrefix = '${prefix}-${environmentName}'

var planName = '${envPrefix}-plan'
var apiName = '${envPrefix}-<app>-api'
var clientName = '${envPrefix}-<app>-swa'
var sqlServerName = '${envPrefix}-sql'
var databaseName = '${envPrefix}-db'
var storageAccountName = '${prefix}${environmentName}storage'
var applicationInsightsName = 'appi-${envPrefix}'
var workspaceName = '${envPrefix}-logs'

var dataProtectionContainerName = 'dataprotection-keys'

// ---- Resources: one module per kind, once per application where the kind is per application.

module applicationInsights 'modules/application-insights.bicep' = {
  name: 'application-insights'
  params: {
    applicationInsightsName: applicationInsightsName
    workspaceName: workspaceName
    location: location
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage'
  params: {
    storageAccountName: storageAccountName
    location: location
    containerNames: [
      dataProtectionContainerName
    ]
  }
}

module sql 'modules/sql-database.bicep' = {
  name: 'sql'
  params: {
    serverName: sqlServerName
    databaseName: databaseName
    location: location
    administratorLogin: sqlAdministratorLogin
    administratorPassword: sqlAdministratorPassword
    databaseSku: databaseSku
  }
}

module plan 'modules/app-service-plan.bicep' = {
  name: 'app-service-plan'
  params: {
    planName: planName
    location: location
    sku: appServicePlanSku
  }
}

// One call per Static Web App (a Blazor WebAssembly client).
module client 'modules/static-web-app.bicep' = {
  name: 'client'
  params: {
    staticWebAppName: clientName
    location: staticWebAppLocation
    customDomain: clientDomain
  }
}

// The origins the API allows: the client's own domain once it has one, its generated host name, and the extra ones.
var clientOrigins = concat(
  empty(clientDomain) ? [] : ['https://${clientDomain}'],
  ['https://${client.outputs.defaultHostName}'],
  extraAllowedOrigins
)

// One call per App Service (an API, or a site rendered on the server).
module api 'modules/app-service.bicep' = {
  name: 'api'
  params: {
    appName: apiName
    location: location
    planId: plan.outputs.planId
    alwaysOn: plan.outputs.alwaysOnAllowed
    healthCheckPath: '/health/live'
    applicationInsightsName: applicationInsights.outputs.applicationInsightsName
    storageAccountName: storage.outputs.storageAccountName
    allowedOrigins: clientOrigins
    appSettings: [
      {
        name: 'ASPNETCORE_ENVIRONMENT'
        value: 'Production'
      }
      {
        name: 'DataProtection__ContainerName'
        value: dataProtectionContainerName
      }
    ]
    connectionStrings: {
      DefaultConnection: {
        value: 'Server=tcp:${sql.outputs.serverFqdn},1433;Initial Catalog=${sql.outputs.databaseName};User ID=${sqlAdministratorLogin};Password=${sqlAdministratorPassword};Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'
        type: 'SQLAzure'
      }
    }
  }
}

// ---- Outputs: the names and addresses a workflow or the owner reads. No output holds a secret.

output apiName string = api.outputs.appName
output apiUrl string = 'https://${api.outputs.defaultHostName}'
output clientName string = client.outputs.staticWebAppName
output clientDefaultHostName string = client.outputs.defaultHostName
output sqlServerFqdn string = sql.outputs.serverFqdn
output storageAccountName string = storage.outputs.storageAccountName
