// Goes to: infrastructure/modules/storage.bicep. Replace: nothing; main.bicep passes every value.
// The storage account and its containers, each private. Its key and its connection string are no output: the App
// Service module builds the connection string from the account's name.

@description('The storage account\'s name, derived in main.bicep: 3 to 24 lowercase letters and digits')
param storageAccountName string

@description('The Azure region')
param location string

@description('The names of the containers; each is private')
param containerNames array = []

@description('Whether a container of this account may ever be made public. Off: no blob is readable without a credential')
param allowBlobPublicAccess bool = false

resource storageAccount 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: storageAccountName
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
  properties: {
    accessTier: 'Hot'
    supportsHttpsTrafficOnly: true
    minimumTlsVersion: 'TLS1_2'
    allowBlobPublicAccess: allowBlobPublicAccess
  }
}

resource blobServices 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storageAccount
  name: 'default'
}

resource containers 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = [for containerName in containerNames: {
  parent: blobServices
  name: containerName
  properties: {
    publicAccess: 'None'
  }
}]

output storageAccountName string = storageAccount.name
output blobEndpoint string = storageAccount.properties.primaryEndpoints.blob
