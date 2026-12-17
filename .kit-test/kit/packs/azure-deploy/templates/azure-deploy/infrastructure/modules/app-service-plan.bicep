// Goes to: infrastructure/modules/app-service-plan.bicep. Replace: nothing; main.bicep passes every value.
// The App Service plan: Linux, one per environment, carrying every App Service of that environment.

@description('The plan\'s name, derived in main.bicep')
param planName string

@description('The Azure region')
param location string

@description('The SKU: B1 is the cheapest that allows always on; S1 and up add deployment slots and scale out')
@allowed(['F1', 'B1', 'B2', 'B3', 'S1', 'S2', 'S3', 'P0v3', 'P1v3', 'P2v3'])
param sku string = 'B1'

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: planName
  location: location
  kind: 'linux'
  sku: {
    name: sku
  }
  properties: {
    reserved: true // Linux
  }
}

output planId string = plan.id
output alwaysOnAllowed bool = sku != 'F1'
