// Goes to: infrastructure/modules/static-web-app.bicep. Replace: nothing; main.bicep passes every value, once per client.
// One Static Web App on the Free plan: a Blazor WebAssembly client, uploaded as published by the deploy workflow.
// Its deployment token is no output: the workflow reads it from Azure at deployment time.

@description('The Static Web App\'s name, derived in main.bicep')
param staticWebAppName string

@description('A region that offers Static Web Apps (westeurope, centralus, eastus2, westus2, eastasia); the content is served globally')
param location string

@description('The application\'s own domain, or empty until its CNAME record to the generated host name exists')
param customDomain string = ''

resource staticWebApp 'Microsoft.Web/staticSites@2023-12-01' = {
  name: staticWebAppName
  location: location
  sku: {
    name: 'Free'
    tier: 'Free'
  }
  properties: {
    // The workflow uploads the published files; the platform builds nothing and is linked to no repository.
    allowConfigFileUpdates: true
    stagingEnvironmentPolicy: 'Disabled'
  }
}

// Validated by the CNAME record, so the record must exist before the domain is filled in; the certificate is the platform's.
resource domain 'Microsoft.Web/staticSites/customDomains@2023-12-01' = if (!empty(customDomain)) {
  parent: staticWebApp
  name: empty(customDomain) ? 'none' : customDomain
  properties: {
    validationMethod: 'cname-delegation'
  }
}

output staticWebAppName string = staticWebApp.name
output defaultHostName string = staticWebApp.properties.defaultHostname
