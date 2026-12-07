// Goes to: infrastructure/modules/app-service.bicep. Replace: nothing; main.bicep passes every value, once per App Service.
// One App Service: an API, or a site rendered on the server. It has no CORS block: an application that is called from
// another origin sets its own CORS policy in code, from the AllowedOrigins setting, and the platform's is left unset.

@description('The App Service\'s name, derived in main.bicep')
param appName string

@description('The Azure region')
param location string

@description('The id of the App Service plan that carries it')
param planId string

@description('Whether the plan allows always on (not on the Free SKU)')
param alwaysOn bool = true

@description('The runtime, as Azure names it')
param linuxFxVersion string = 'DOTNETCORE|10.0'

@description('The path the platform probes; an instance that does not answer it is taken out')
param healthCheckPath string = '/health/live'

@description('The settings that are no secret, as { name, value } objects')
param appSettings array = []

@description('The origins that may call the application from a browser, set as the AllowedOrigins setting that the CORS policy of the application reads; empty for an application no other site calls')
param allowedOrigins array = []

@description('The connection strings, as { <name>: { value, type } }; secure, because a connection string may hold a password')
@secure()
param connectionStrings object = {}

@description('The Application Insights resource whose connection string the template sets itself, or empty for none')
param applicationInsightsName string = ''

@description('The storage account whose connection string the template builds itself, or empty when the application uses none')
param storageAccountName string = ''

@description('The name under which the application reads the storage connection string')
param storageConnectionStringName string = 'BlobStorage'

resource storageAccount 'Microsoft.Storage/storageAccounts@2023-05-01' existing = if (!empty(storageAccountName)) {
  name: storageAccountName
}

resource applicationInsights 'Microsoft.Insights/components@2020-02-02' existing = if (!empty(applicationInsightsName)) {
  name: applicationInsightsName
}

var insightsSettings = empty(applicationInsightsName) ? [] : [
  {
    name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
    value: applicationInsights!.properties.ConnectionString
  }
]

// Built here from the account's key, so nobody copies it from the portal and it is no parameter and no output.
var storageConnectionStrings = empty(storageAccountName) ? {} : {
  '${storageConnectionStringName}': {
    value: 'DefaultEndpointsProtocol=https;AccountName=${storageAccountName};EndpointSuffix=${environment().suffixes.storage};AccountKey=${storageAccount!.listKeys().keys[0].value}'
    type: 'Custom'
  }
}

var originSettings = [for (origin, index) in allowedOrigins: {
  name: 'AllowedOrigins__${index}'
  value: origin
}]

resource appService 'Microsoft.Web/sites@2023-12-01' = {
  name: appName
  location: location
  properties: {
    serverFarmId: planId
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: linuxFxVersion
      alwaysOn: alwaysOn
      ftpsState: 'Disabled'
      minTlsVersion: '1.2'
      http20Enabled: true
      healthCheckPath: healthCheckPath
      appSettings: concat(appSettings, insightsSettings, originSettings)
    }
  }
}

resource appConnectionStrings 'Microsoft.Web/sites/config@2023-12-01' = {
  parent: appService
  name: 'connectionstrings'
  properties: union(connectionStrings, storageConnectionStrings)
}

output appName string = appService.name
output defaultHostName string = appService.properties.defaultHostName
