// Goes to: infrastructure/modules/sql-database.bicep. Replace: nothing; main.bicep passes every value.
// The SQL server and its database. The connection string is no output: main.bicep builds it from the server's name
// and the secure password and sets it on the App Services.

@description('The SQL server\'s name, derived in main.bicep')
param serverName string

@description('The database\'s name, derived in main.bicep')
param databaseName string

@description('The Azure region')
param location string

@description('The administrator\'s login')
param administratorLogin string

@description('The administrator\'s password, from a secret of the GitHub environment')
@secure()
param administratorPassword string

@description('The database SKU: Basic is the cheapest; S0 and up for more than a few users')
param databaseSku string = 'Basic'

resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: serverName
  location: location
  properties: {
    administratorLogin: administratorLogin
    administratorLoginPassword: administratorPassword
    version: '12.0'
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

// The App Services and the deploy workflow's migrations reach the server from Azure and from GitHub's runners.
// 0.0.0.0 is Azure's own rule for "Azure services"; it opens the server to no other address.
resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource database 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: databaseName
  location: location
  sku: {
    name: databaseSku
  }
}

output serverFqdn string = sqlServer.properties.fullyQualifiedDomainName
output databaseName string = database.name
