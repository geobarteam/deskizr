// Goes to: infrastructure/modules/application-insights.bicep. Replace: nothing; main.bicep passes every value.
// Application Insights on a Log Analytics workspace: the traces, metrics, logs and exceptions of every application.

@description('The Application Insights name, derived in main.bicep')
param applicationInsightsName string

@description('The Log Analytics workspace\'s name, derived in main.bicep')
param workspaceName string

@description('The Azure region')
param location string

@description('How many days the data is kept; 30 is the least and costs nothing extra')
param retentionInDays int = 30

resource workspace 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: workspaceName
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: retentionInDays
  }
}

resource applicationInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: applicationInsightsName
  location: location
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: workspace.id
    IngestionMode: 'LogAnalytics'
  }
}

// The connection string is no output: the App Service module reads it from the resource by this name.
output applicationInsightsName string = applicationInsights.name
